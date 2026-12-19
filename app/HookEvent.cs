using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace Frostwing
{
    // No prompt, tool arguments, paths or model text belong to this contract.
    internal sealed class HookEvent
    {
        internal string Type="", Session="", Turn="", Agent="";
        internal WorkKind Kind;

        internal HookEvent() {}
        internal HookEvent(string type,string session,string turn,string agent,WorkKind kind)
        {
            Type=type; Session=session; Turn=turn; Agent=agent; Kind=kind;
        }

        // The order is part of wire version 1.
        internal static readonly string[] Names={
            "UserPromptSubmit","PreToolUse","PostToolUse","PermissionRequest",
            "SubagentStart","SubagentStop","Stop","Interrupt","SessionEnd"
        };

        internal static bool Valid(string type,WorkKind kind)
        {
            switch(type) {
                case "UserPromptSubmit": return kind==WorkKind.Start;
                case "PreToolUse": return kind==WorkKind.Think || kind==WorkKind.Read ||
                    kind==WorkKind.Write || kind==WorkKind.Test;
                case "PostToolUse": return kind==WorkKind.Think || kind==WorkKind.Trouble;
                case "PermissionRequest": return kind==WorkKind.Approve;
                case "SubagentStart": return kind==WorkKind.Think;
                case "SubagentStop":
                case "Stop": return kind==WorkKind.Done;
                case "Interrupt": return kind==WorkKind.Interrupted;
                case "SessionEnd": return kind==WorkKind.Idle;
                default: return false;
            }
        }
    }

    // A single message consists of a version byte, two enum values and
    // three 96-bit fingerprints. All-zero optional fields mean "absent".
    internal static class HookWire
    {
        internal const int DigestSize=12, Size=3+3*DigestSize;
        internal static string PipeName {
            get {
                using(var process=Process.GetCurrentProcess())
                using(var self=WindowsIdentity.GetCurrent())
                    return "Frostwing.Work.v1."+self.User.Value+"."+process.SessionId;
            }
        }

        internal static byte[] Packet(string type,WorkKind kind,byte[] session,byte[] turn,byte[] agent)
        {
            if(!HookEvent.Valid(type,kind) || session==null) return null;
            if((type=="SubagentStart" || type=="SubagentStop") && agent==null) return null;
            byte[] result=new byte[Size];
            result[0]=1;
            result[1]=(byte)Array.IndexOf(HookEvent.Names,type);
            result[2]=(byte)kind;
            Buffer.BlockCopy(session,0,result,3,DigestSize);
            if(turn!=null) Buffer.BlockCopy(turn,0,result,3+DigestSize,DigestSize);
            if(agent!=null) Buffer.BlockCopy(agent,0,result,3+2*DigestSize,DigestSize);
            return result;
        }
        static string Key(byte[] frame,int start)
        {
            for(int i=0;i<DigestSize;i++)
                if(frame[start+i]!=0) return BitConverter.ToString(frame,start,DigestSize).Replace("-","");
            return "";
        }
        internal static HookEvent Decode(byte[] frame,int count)
        {
            if(count!=Size || frame==null || frame.Length<Size || frame[0]!=1 ||
               frame[1]>=HookEvent.Names.Length) return null;
            string type=HookEvent.Names[frame[1]];
            WorkKind kind=(WorkKind)frame[2];
            if(!HookEvent.Valid(type,kind)) return null;
            string session=Key(frame,3), turn=Key(frame,3+DigestSize), agent=Key(frame,3+2*DigestSize);
            if(session.Length==0 || ((type=="SubagentStart" || type=="SubagentStop") && agent.Length==0)) return null;
            return new HookEvent(type,session,turn,agent,kind);
        }

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern bool WaitNamedPipe(string name,uint milliseconds);

        internal static bool Send(string pipeName,byte[] frame)
        {
            if(frame==null || frame.Length!=Size) return false;
            try {
                // WaitNamedPipe returns immediately if the companion is off. A
                // busy endpoint gets a little time to rearm between connections.
                if(!WaitNamedPipe(@"\\.\pipe\"+pipeName,120))return false;
                // "." always means this computer. The server need not impersonate its caller.
                using(var pipe=new NamedPipeClientStream(".",pipeName,PipeDirection.Out,
                      PipeOptions.None,TokenImpersonationLevel.Anonymous)) {
                    pipe.Connect(330);
                    pipe.Write(frame,0,Size);
                    // Keep the handle open until the server consumes this one
                    // message. HookMain bounds the lifetime even if it stalls.
                    try { pipe.WaitForPipeDrain(); }
                    catch(IOException) { } // The reader may already have disconnected.
                    return true;
                }
            }
            catch(Exception) { return false; } // Companion may be off, restarting or unavailable.
        }
    }
}
