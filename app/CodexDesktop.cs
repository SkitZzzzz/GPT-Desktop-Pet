using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Frostwing
{
    // Locate the desktop app on this desktop, without inspecting window
    // titles, browsing history, command lines or the contents of a chat.
    internal static class CodexDesktop
    {
        internal const string Family="OpenAI.Codex_2p2nqsd0c76g0";
        internal const string AppId=Family+"!App";
        const uint QueryLimited=0x1000, Owner=4;
        const int ExStyle=-20,Style=-16,ToolWindow=0x80,NoActivate=0x08000000;
        const int Restore=9;
        delegate bool Visit(IntPtr window,IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint relation);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int command);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int GetClassName(IntPtr h,StringBuilder name,int count);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackageFamilyName(IntPtr process,ref uint length,StringBuilder family);

        // A cold launch, or a return from the tray, goes through the same
        // fixed Windows app identity as the Start menu. Never run codex.exe
        // from PATH: that is often the command-line client.
        [ComImport,Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
        class ApplicationActivationManager {}
        [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IApplicationActivationManager {
            [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string app,
                [MarshalAs(UnmanagedType.LPWStr)]string args,uint options,out uint pid);
        }
        internal static bool OpenRegistered(){
            IApplicationActivationManager manager=null;
            try{
                manager=(IApplicationActivationManager)new ApplicationActivationManager();
                uint pid;
                return manager.ActivateApplication(AppId,null,2 /* AO_NOERRORUI */,out pid)>=0;
            }catch(COMException){return false;}
            catch(InvalidCastException){return false;}
            finally{if(manager!=null)Marshal.ReleaseComObject(manager);}
        }
        static uint Pid(IntPtr h){
            uint pid=0;
            if(h!=IntPtr.Zero)GetWindowThreadProcessId(h,out pid);
            return pid;
        }
        static string Package(uint pid){
            IntPtr handle=OpenProcess(QueryLimited,false,pid);
            if(handle==IntPtr.Zero)return null;
            try{
                var name=new StringBuilder(256);uint count=(uint)name.Capacity;
                int status=GetPackageFamilyName(handle,ref count,name);
                if(status==0)return name.ToString();
                return status==15700 /* APPMODEL_ERROR_NO_PACKAGE */ ? "" : null;
            }finally{CloseHandle(handle);}
        }
        static string ClassOf(IntPtr h){
            var name=new StringBuilder(100);
            GetClassName(h,name,name.Capacity);
            return name.ToString();
        }
        internal static int Rank(string process,string family,string windowClass,
            bool owned,int extended,bool sizable,bool foreground){
            if(owned || (extended&(ToolWindow|NoActivate))!=0)return 0;
            bool codex=String.Equals(process,"Codex",StringComparison.OrdinalIgnoreCase);
            bool host=String.Equals(process,"ChatGPT",StringComparison.OrdinalIgnoreCase);
            if(!codex && !host)return 0;
            bool packaged=String.Equals(family,Family,StringComparison.OrdinalIgnoreCase);
            // A classic unpackaged Codex desktop build may also own an
            // Electron frame. A console or an unrelated ChatGPT app cannot.
            if(!packaged && !(codex && family=="" && windowClass.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)))
                return 0;
            return (packaged?20:10)+(sizable?4:0)+(foreground?2:0);
        }
        internal struct Target {
            internal IntPtr Window;
            internal uint ProcessId;
            internal int Score;
            internal bool Exists {get{return Window!=IntPtr.Zero && Pid(Window)==ProcessId;}}
            internal bool Current {get{return Exists && !IsIconic(Window) &&
                (GetForegroundWindow()==Window || (!IsWindowEnabled(Window) && Pid(GetForegroundWindow())==ProcessId));}}
            internal bool BringForward(){
                if(!Exists)return false;
                if(Current)return true;
                if(IsIconic(Window))ShowWindowAsync(Window,Restore);
                IntPtr h=Window;
                if(!IsWindowEnabled(Window)){
                    IntPtr popup=GetLastActivePopup(Window);
                    if(IsWindowVisible(popup) && Pid(popup)==ProcessId)h=popup;
                }
                return SetForegroundWindow(h) || Current;
            }
        }
        internal static Target Find(){
            var names=new Dictionary<uint,string>();
            foreach(string name in new[]{"Codex","ChatGPT"}){
                foreach(var proc in Process.GetProcessesByName(name))using(proc)names[(uint)proc.Id]=name;
            }
            Target best=new Target();
            if(names.Count==0)return best;
            IntPtr fg=GetForegroundWindow();
            var packages=new Dictionary<uint,string>();
            // EnumWindows visits the active desktop in stacking order. Keep
            // the first main frame if there are several equally good matches.
            EnumWindows(delegate(IntPtr h,IntPtr unused){
                if(!IsWindowVisible(h))return true;
                uint pid=Pid(h);string process,family;
                if(!names.TryGetValue(pid,out process))return true;
                if(!packages.TryGetValue(pid,out family))packages[pid]=family=Package(pid);
                int score=Rank(process,family,ClassOf(h),GetWindow(h,Owner)!=IntPtr.Zero,
                    GetWindowLong(h,ExStyle),(GetWindowLong(h,Style)&0x40000)!=0,h==fg);
                if(score>best.Score)best=new Target{Window=h,ProcessId=pid,Score=score};
                return true;
            },IntPtr.Zero);
            return best;
        }
        internal static bool IsForeground(){
            IntPtr h=GetForegroundWindow();
            uint pid=Pid(h);
            if(pid==0)return false;
            using(var proc=Process.GetProcessById((int)pid)){
                string name=proc.ProcessName;
                if(!String.Equals(name,"ChatGPT",StringComparison.OrdinalIgnoreCase) &&
                   !String.Equals(name,"Codex",StringComparison.OrdinalIgnoreCase))return false;
                return Rank(name,Package(pid),ClassOf(h),false,0,false,true)>0;
            }
        }
    }
}
