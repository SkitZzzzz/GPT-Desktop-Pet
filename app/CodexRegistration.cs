using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Frostwing
{
    // Manual setup only. No edits to config.toml, project files or trust policy.
    // Codex still requires its own review of these user-scoped definitions.
    internal sealed class CodexRegistration
    {
        internal const string Resource="Frostwing.Hook.exe";
        internal readonly string FilePath,HelperDir;
        readonly byte[] helper;
        readonly string hash;
        readonly JavaScriptSerializer json=new JavaScriptSerializer { MaxJsonLength=2*1024*1024,RecursionLimit=60 };
        internal string HelperPath { get {return Path.Combine(HelperDir,"Frostwing.Hook-"+hash.Substring(0,16)+".exe");} }
        internal bool Registered {get;private set;}
        internal bool Any {get;private set;}
        internal bool Readable {get;private set;}
        internal string Issue {get;private set;}
        internal string BackupPath {get;private set;}

        internal static CodexRegistration ForUser(){
            string home=Environment.GetEnvironmentVariable("CODEX_HOME");
            if(String.IsNullOrWhiteSpace(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if(!Path.IsPathRooted(home)||String.IsNullOrEmpty(local))throw new IOException("找不到本机的 Codex 设置目录。");
            byte[] bytes;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource)){
                if(stream==null)throw new FileNotFoundException("缺少内置联动组件。");
                using(var data=new MemoryStream()){stream.CopyTo(data);bytes=data.ToArray();}
            }
            return new CodexRegistration(home,Path.Combine(local,"FrostwingDesk","Codex"),bytes);
        }
        internal CodexRegistration(string home,string dir,byte[] data){
            if(data==null||data.Length==0)throw new ArgumentException("Missing helper");
            helper=data;hash=Digest(data);FilePath=Path.Combine(Path.GetFullPath(home),"hooks.json");
            HelperDir=Path.GetFullPath(dir);Refresh();
        }
        static string Digest(byte[] b){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
        static readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
        static void CheckRegular(string file){
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("配置或联动组件使用了链接，请在 Codex 里手动管理。");
        }
        static byte[] Read(string file){
            if(!File.Exists(file))return null;
            CheckRegular(file);
            if(new FileInfo(file).Length>2*1024*1024)throw new IOException("文件过大，保持原样。");
            return File.ReadAllBytes(file);
        }
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode,SetLastError=true)]
        static extern uint GetShortPathName(string path,StringBuilder buffer,uint count);
        static bool Bare(string value){
            foreach(char c in value)
                if(!Char.IsLetterOrDigit(c) && @":\._-~".IndexOf(c)<0)return false;
            return true;
        }
        static string Command(string exe){
            if(Bare(exe))return exe;
            var path=new StringBuilder(4000);
            uint n=GetShortPathName(exe,path,(uint)path.Capacity);
            if(n>0&&n<path.Capacity && Bare(path.ToString()))return path.ToString();
            // Native Windows Codex uses PowerShell. Quote as a literal rather
            // than interpolating user directory names in an expression.
            return "& '"+exe.Replace("'","''")+"'";
        }
        static Dictionary<string,object> Map(object v){
            var result=v as Dictionary<string,object>;
            if(result==null)throw new FormatException("Invalid hooks object.");
            return result;
        }
        static IList Sequence(object v){
            var a=v as IList;
            if(a==null)throw new FormatException("Invalid hooks list.");
            return a;
        }
        Dictionary<string,object> ReadRoot(byte[] bytes){
            if(bytes==null)return new Dictionary<string,object>();
            string s=utf8.GetString(bytes).TrimStart('\uFEFF');
            if(String.IsNullOrWhiteSpace(s))throw new FormatException();
            return Map(json.DeserializeObject(s));
        }
        static Dictionary<string,object> Hooks(Dictionary<string,object> root){
            object h;
            if(!root.TryGetValue("hooks",out h)){
                if(root.Count!=0 && !root.ContainsKey("description") && !root.ContainsKey("$schema"))
                    throw new FormatException("Unknown hooks schema.");
                h=new Dictionary<string,object>();root.Add("hooks",h);
            }
            return Map(h);
        }
        static bool IsOurs(object raw,string command,bool exact){
            var item=raw as Dictionary<string,object>; object type,value;
            if(item==null || !item.TryGetValue("type",out type) || !"command".Equals(type)
                || !item.TryGetValue("command",out value))return false;
            string candidate=value as string;
            if(String.Equals(candidate,command,StringComparison.OrdinalIgnoreCase))return true;
            // A different build has a new immutable path. Only match the exact
            // same folder, prefix, 16 hex digits and extension. Never remove
            // someone else's command line with extra arguments or a wrapper.
            if(exact || candidate==null || candidate.Length!=command.Length)return false;
            const string tag="Frostwing.Hook-";
            int pos=command.LastIndexOf(tag,StringComparison.OrdinalIgnoreCase);
            if(pos<0)return false;
            pos+=tag.Length;
            if(!candidate.StartsWith(command.Substring(0,pos),StringComparison.OrdinalIgnoreCase)
                || !candidate.EndsWith(command.Substring(pos+16),StringComparison.OrdinalIgnoreCase))return false;
            for(int i=0;i<16;i++)if(!Uri.IsHexDigit(candidate[pos+i]))return false;
            return true;
        }
        static Dictionary<string,object> OurGroup(string command,string name){
            var item=new Dictionary<string,object>{{"type","command"},{"command",command},{"timeout",3}};
            if(name!="SessionEnd")item.Add("async",true);
            return new Dictionary<string,object>{{"hooks",new object[]{item}}};
        }
        static int Scan(Dictionary<string,object> table,string command,bool edit,bool add,bool exact=false){
            int count=0;
            foreach(string name in HookEvent.Names){
                var groups=new List<object>();
                bool found=false;
                object entries;
                if(table.TryGetValue(name,out entries)){
                    foreach(object raw in Sequence(entries)){
                        var group=Map(raw);
                        object h;
                        if(!group.TryGetValue("hooks",out h))throw new FormatException("Missing hook array");
                        var handlers=new List<object>();
                        bool removed=false;
                        foreach(object handler in Sequence(h)){
                            if(!IsOurs(handler,command,exact)){handlers.Add(handler);continue;}
                            removed=true;found=true;
                        }
                        if(!removed || !edit)groups.Add(group);
                        else if(handlers.Count>0){group["hooks"]=handlers.ToArray();groups.Add(group);}
                    }
                }
                if(found)count++;
                if(!edit)continue;
                if(add)groups.Add(OurGroup(command,name));
                if(groups.Count>0)table[name]=groups.ToArray();
                else if(found)table.Remove(name);
            }
            return count;
        }
        internal void Refresh(){
            Any=Registered=Readable=false;Issue="";
            try{
                var bytes=Read(FilePath);
                if(bytes!=null){
                    var root=ReadRoot(bytes);
                    int count=Scan(Hooks(root),Command(HelperPath),false,false);
                    Any=count>0;
                    if(count==HookEvent.Names.Length && Scan(Hooks(root),Command(HelperPath),false,false,true)==count) {
                        byte[] f=Read(HelperPath);
                        Registered=f!=null && Digest(f)==hash;
                    }
                }
                Readable=true;
            }catch(Exception){Issue="无法安全读取 hooks.json，未修改你的配置。";}
        }
        static void NewFile(string path,byte[] b){
            using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                fs.Write(b,0,b.Length);fs.Flush(true);
            }
        }
        void InstallHelper(){
            Directory.CreateDirectory(HelperDir);
            CheckRegular(HelperDir);
            byte[] old=Read(HelperPath);
            if(old!=null){
                if(Digest(old)!=hash)throw new IOException("已有同名文件与内置组件不符，请先检查文件。");
                return;
            }
            NewFile(HelperPath,helper);
        }

        // Keep a previous user configuration next to the original, without
        // reformatting unrelated files or touching existing trust records.
        static string Pretty(string raw){
            var s=new StringBuilder();int indent=0;bool quoted=false,escaped=false;
            for(int i=0;i<raw.Length;i++){
                char ch=raw[i];
                if(quoted){
                    s.Append(ch);
                    if(escaped){escaped=false;continue;}
                    if(ch=='\\')escaped=true;
                    else if(ch=='"')quoted=false;
                } else if(ch=='"'){s.Append(ch);quoted=true;}
                else if(ch=='{'||ch=='['){
                    s.Append(ch);indent++;
                    if(i+1<raw.Length && (raw[i+1]==']'||raw[i+1]=='}')){s.Append(raw[++i]);indent--;continue;}
                    s.AppendLine().Append(' ',2*indent);
                }else if(ch=='}'||ch==']'){indent--;s.AppendLine().Append(' ',2*indent).Append(ch);}
                else if(ch==',')s.Append(ch).AppendLine().Append(' ',2*indent);
                else if(ch==':')s.Append(": ");
                else s.Append(ch);
            }
            return s.AppendLine().ToString();
        }
        internal bool Change(bool connect){
            string tmp=null;
            try{
                Refresh();
                if(!Readable)return false;
                if(connect && Registered || !connect && !Any)return true;
                byte[] previous=Read(FilePath);
                var root=ReadRoot(previous);
                var entries=Hooks(root);
                if(connect)InstallHelper();
                string command=Command(HelperPath);
                Scan(entries,command,true,connect);
                var formatted=utf8.GetBytes(Pretty(json.Serialize(root)));
                var check=ReadRoot(formatted);
                if(Scan(Hooks(check),command,false,false,connect)!=(connect?HookEvent.Names.Length:0))
                    throw new IOException("联动设置校验失败。");
                string folder=Path.GetDirectoryName(FilePath);
                Directory.CreateDirectory(folder);
                tmp=FilePath+".frostwing-"+Guid.NewGuid().ToString("N")+".tmp";
                NewFile(tmp,formatted);
                if(previous==null)File.Move(tmp,FilePath);
                else {
                    var before=Read(FilePath);
                    if(before==null || Digest(before)!=Digest(previous))
                        throw new IOException("Codex 配置刚刚发生变化，请稍后重试。");
                    BackupPath=FilePath+".frostwing-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".bak";
                    File.Replace(tmp,FilePath,BackupPath);
                }
                Refresh();
                return connect?Registered:!Any;
            }
            catch(Exception ex){
                Issue=ex is IOException && ex.Message.StartsWith("已有同名文件")?ex.Message:
                    "无法写入联动设置，请检查 hooks.json 的格式和写入权限。";
                return false;
            } finally {
                try{if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
