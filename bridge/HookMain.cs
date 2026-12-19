using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml;

namespace Frostwing
{
    // The helper is a separate, headless program. JSON enters here only.
    // Nothing in its input is interpreted as code, a URL or a filename.
    internal static class HookMain
    {
        internal const int MaxInput=1024*1024;
        const int DeadlineMs=650;

        static int Main() { return Run(null); }

        internal static int Run(string isolatedPipe)
        {
            try {
                if(Console.IsInputRedirected) {
                    // A broken parent pipe or a stalled listener must never hold up
                    // Codex. Background workers cannot keep the helper process alive.
                    var worker=new Thread(delegate() {
                        try {
                            byte[] packet=ReadInput(Console.OpenStandardInput());
                            if(packet!=null) HookWire.Send(isolatedPipe ?? HookWire.PipeName,packet);
                        }
                        catch(Exception) { } // Never echo the payload or a parser exception.
                    });
                    worker.IsBackground=true;
                    worker.Start();
                    worker.Join(DeadlineMs);
                }
            } catch(Exception) { }
            // No context, modification, approval, denial, or continuation request.
            // Use the same neutral JSON for Stop, SubagentStop and Interrupt too.
            try { Console.WriteLine("{}"); } catch(Exception) { }
            return 0;
        }

        internal static byte[] ReadInput(Stream input)
        {
            using(var bytes=new MemoryStream()) {
                byte[] chunk=new byte[8192];
                bool large=false;
                int n;
                while((n=input.Read(chunk,0,chunk.Length))!=0) {
                    large=large || bytes.Length+n>MaxInput;
                    // Drain a large tool response without retaining it or closing
                    // Codex's pipe while it is still writing.
                    if(!large) bytes.Write(chunk,0,n);
                }
                if(large || bytes.Length==0) return null;
                return Parse(bytes.GetBuffer(),(int)bytes.Length);
            }
        }

        internal static byte[] Parse(byte[] bytes,int length)
        {
            if(length<=0 || length>MaxInput || bytes==null || length>bytes.Length) return null;
            try {
                int start=length>=3 && bytes[0]==239 && bytes[1]==187 && bytes[2]==191 ? 3 : 0;
                if(!SingleObject(bytes,start,length))return null;
                var quotas=new XmlDictionaryReaderQuotas {
                    MaxDepth=48,MaxStringContentLength=MaxInput,MaxArrayLength=MaxInput,
                    MaxBytesPerRead=MaxInput,MaxNameTableCharCount=65536
                };
                using(var r=JsonReaderWriterFactory.CreateJsonReader(bytes,start,length-start,
                            new UTF8Encoding(false,true),quotas,null)) {
                    return Project(r);
                }
            } catch(Exception) { return null; }
        }

        // The framework JSON reader accepts a trailing second object. A
        // handler invocation must contain exactly one complete JSON value.
        static bool SingleObject(byte[] data,int start,int count)
        {
            bool quoted=false;
            int depth=0;
            for(int i=start;i<count;i++) {
                byte c=data[i];
                if(quoted) {
                    if(c=='\\')i++;
                    else if(c=='"')quoted=false;
                    else if(c<32)return false;
                    continue;
                }
                if(c==' ' || c=='\n' || c=='\r' || c=='\t')continue;
                if(depth==0 && c!='{')return false;
                if(c=='"')quoted=true;
                else if(c=='{' || c=='[') {
                    if(++depth>48)return false;
                } else if(c=='}' || c==']') {
                    if(--depth==0) {
                        if(c!='}')return false;
                        for(i++;i<count;i++)if(data[i]!=' ' && data[i]!='\n' && data[i]!='\r' && data[i]!='\t')return false;
                        return true;
                    }
                }
            }
            return false;
        }

        // Read a small allowlist. Skip prompts, transcript paths, model replies,
        // tool output bodies and unrelated fields without deserializing them.
        static byte[] Project(XmlDictionaryReader r)
        {
            if(r.MoveToContent()!=XmlNodeType.Element || r.GetAttribute("type")!="object")return null;
            string type=null,session=null,turn=null,agent=null,tool=null,command=null;
            bool error=false;
            int seen=0;
            r.ReadStartElement();
            while(r.MoveToContent()==XmlNodeType.Element) {
                int bit;
                switch(r.LocalName) {
                    case "hook_event_name":bit=1;type=Text(r,64);break;
                    case "session_id":bit=2;session=Text(r,512);break;
                    case "turn_id":bit=4;turn=Text(r,512);break;
                    case "agent_id":bit=8;agent=Text(r,512);break;
                    case "tool_name":bit=16;tool=Text(r,256);break;
                    case "tool_input":
                        bit=32;
                        if(type!=null && type!="PreToolUse") r.Skip();
                        else command=Command(r);
                        break;
                    case "tool_response":
                        bit=64;
                        if(type!=null && type!="PostToolUse")r.Skip();
                        else error=Failed(r,false);
                        break;
                    default: r.Skip();continue;
                }
                if((seen&bit)!=0)return null;
                seen|=bit;
            }
            r.ReadEndElement();
            if(r.MoveToContent()!=XmlNodeType.None || string.IsNullOrWhiteSpace(session))return null;
            WorkKind kind;
            switch(type) {
                case "UserPromptSubmit":kind=WorkKind.Start;break;
                case "PreToolUse":kind=Classify(tool,command);break;
                case "PostToolUse":kind=error?WorkKind.Trouble:WorkKind.Think;break;
                case "PermissionRequest":kind=WorkKind.Approve;break;
                case "SubagentStart":kind=WorkKind.Think;break;
                case "SubagentStop":
                case "Stop":kind=WorkKind.Done;break;
                case "Interrupt":kind=WorkKind.Interrupted;break;
                case "SessionEnd":kind=WorkKind.Idle;break;
                default:return null;
            }
            using(var sha=SHA256.Create()) {
                return HookWire.Packet(type,kind,Key(sha,session),Key(sha,turn),Key(sha,agent));
            }
        }
        static byte[] Key(HashAlgorithm sha,string id)
        {
            if(string.IsNullOrWhiteSpace(id)) return null;
            return sha.ComputeHash(Encoding.UTF8.GetBytes("Frostwing/v1/"+id));
        }
        static string Text(XmlDictionaryReader r,int max)
        {
            if(r.GetAttribute("type")=="null") {r.Skip();return null;}
            if(r.GetAttribute("type")!="string") throw new FormatException();
            string s=r.ReadElementContentAsString();
            if(s.Length>max)throw new FormatException();
            return s;
        }
        static string Command(XmlDictionaryReader r)
        {
            if(r.GetAttribute("type")!="object"){r.Skip();return null;}
            string command=null;
            r.ReadStartElement();
            while(r.MoveToContent()==XmlNodeType.Element) {
                if((r.LocalName=="command" || r.LocalName=="cmd") && r.GetAttribute("type")=="string") {
                    string value=r.ReadElementContentAsString();
                    command=value.Length>4096?value.Substring(0,4096):value;
                } else r.Skip();
            }
            r.ReadEndElement();
            return command;
        }

        static bool Failed(XmlDictionaryReader r,bool nested)
        {
            string shape=r.GetAttribute("type");
            if(shape=="string")return ExitHeader(r.ReadElementContentAsString());
            if(shape!="object"){r.Skip();return false;}
            bool failed=false;
            r.ReadStartElement();
            while(r.MoveToContent()==XmlNodeType.Element) {
                string name=r.LocalName, type=r.GetAttribute("type");
                if(!nested && name=="metadata")failed|=Failed(r,true);
                else if((name=="exit_code" || name=="exitCode") && (type=="number" || type=="string")) {
                    int code;
                    if(int.TryParse(r.ReadElementContentAsString(),out code) && code!=0)failed=true;
                } else if((name=="isError" || name=="is_error" || name=="success") && type=="boolean")
                    failed|=r.ReadElementContentAsBoolean()!=(name=="success");
                else if(name=="status" && type=="string") {
                    string status=r.ReadElementContentAsString();
                    failed|=status=="error" || status=="failed";
                } else r.Skip();
            }
            r.ReadEndElement();
            return failed;
        }
        static bool ExitHeader(string text)
        {
            // Some shell adapters supply a plain execution header. Do not
            // interpret arbitrary output mentioning "failed" as an error.
            string head=text.Substring(0,Math.Min(512,text.Length));
            foreach(var line in head.Split('\n')) {
                string s=line.Trim();
                if(s.Length==0 || s.StartsWith("Chunk ID:",StringComparison.OrdinalIgnoreCase) ||
                   s.StartsWith("Wall time:",StringComparison.OrdinalIgnoreCase))continue;
                foreach(string prefix in new[]{"Exit code:","Process exited with code "}) {
                    if(!s.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
                    int code;
                    return int.TryParse(s.Substring(prefix.Length).Trim(),out code) && code!=0;
                }
                break;
            }
            return false;
        }

        // These are visual hints only. Unknown tools stay neutral.
        static WorkKind Classify(string tool,string command)
        {
            if(string.IsNullOrEmpty(tool))return WorkKind.Think;
            string name=tool.ToLowerInvariant();
            int split=name.LastIndexOf("__",StringComparison.Ordinal);
            if(split>=0)name=name.Substring(split+2);
            switch(name) {
                case "bash":case "powershell":case "shell":case "exec_command":case "shell_command":
                    return Shell(command);
                case "apply_patch":case "edit":case "write":case "multi_edit":
                    return WorkKind.Write;
                case "read":case "view_image":case "glob":case "grep":case "websearch":
                    return WorkKind.Read;
            }
            if(Begins(name,"run_test","test_","validate_","check_"))return WorkKind.Test;
            if(Begins(name,"write_","patch_","create_","edit_","replace_","update_file","save_"))return WorkKind.Write;
            if(Begins(name,"read_","list_","find_","get_","search_","open_","view_"))return WorkKind.Read;
            return WorkKind.Think;
        }
        static bool Begins(string s,params string[] prefixes)
        {
            foreach(string prefix in prefixes)
                if(s.StartsWith(prefix,StringComparison.Ordinal))return true;
            return false;
        }
        static WorkKind Shell(string source)
        {
            if(string.IsNullOrWhiteSpace(source))return WorkKind.Think;
            string text=source.ToLowerInvariant();
            bool read=false,write=false;
            foreach(string clause in text.Split('\r','\n',';','|','&')) {
                var p=clause.Split(new[]{' ','\t','\'' ,'"','(',')'},StringSplitOptions.RemoveEmptyEntries);
                if(p.Length==0)continue;
                string command=p[0];
                command=command.Substring(1+Math.Max(command.LastIndexOf('\\'),command.LastIndexOf('/')));
                if(command.EndsWith(".exe",StringComparison.Ordinal))command=command.Substring(0,command.Length-4);
                string arg=p.Length>1?p[1]:"";
                switch(command) {
                    case "test.ps1":case "invoke-pester":case "pytest":case "py.test":
                    case "jest":case "vitest":case "ctest":case "vstest.console":
                    case "mocha":case "playwright":case "tox":case "nunit3-console":
                        return WorkKind.Test;
                    case "pipenv":case "npm":case "pnpm":case "npx":case "yarn":
                    case "cargo":case "dotnet":case "go":case "make":case "bun":case "mvn":
                    case "gradle":case "gradlew":case "gradlew.bat":
                    case "python":case "python3":case "pythonw":case "py":case "uv":
                    case "node":case "build.ps1":case "rebuild.ps1":
                        for(int i=1;i<p.Length && i<=5;i++)
                            if(Begins(p[i],"test:","test_","pytest","vitest","unittest","--test","test.") ||
                                p[i]=="test" || p[i]=="tests" || p[i]=="-qa" || p[i]=="jest" || p[i]=="lint" ||
                                p[i]=="playwright" || p[i]=="ctest")
                                return WorkKind.Test;
                        break;
                    case "git":
                        if(Begins(arg,"status","show","diff","log","grep","ls-","rev-","blame"))read=true;
                        if(Begins(arg,"apply","add","commit","merge","switch","restore"))write=true;
                        break;
                    case "set-content":case "add-content":case "out-file":case "copy-item":
                    case "new-item":case "move-item":case "apply_patch":case "tee":case "touch":
                    case "mkdir":case "cp":case "mv":
                        write=true;break;
                    case "select-string":case "type":case "cat":case "head":case "tail":
                    case "rg":case "grep":case "find":case "ls":case "dir":case "tree":
                    case "sed":case "less":case "gc":case "gci":case "test-path":
                        read=true;break;
                    default:
                        if(Begins(command,"get-","[io.file]::read","[system.io.file]::read"))read=true;
                        if(Begins(command,"[io.file]::write","[system.io.file]::write"))write=true;
                        break;
                }
            }
            return write?WorkKind.Write:read?WorkKind.Read:WorkKind.Think;
        }
    }
}
