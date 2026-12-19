using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Frostwing
{
    // This test executable has its own entry point and randomly-named pipe.
    // It never opens the companion's live endpoint or requires a Codex session.
    internal static class HookCheck
    {
        const string ChildPipe="FROSTWING_CHECK_ISOLATED_PIPE";
        const string Secret="private-text-whose-bytes-must-never-leave-the-helper";
        const string Begin="{\"session_id\":\"thr_123\",\"transcript_path\":\"/workspace/.codex/rollout.jsonl\","+
            "\"cwd\":\"/workspace\",\"model\":\"gpt-test\",\"permission_mode\":\"default\",\"hook_event_name\":\"";
        const string Tool=",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"Get-Content .\\\\app\\\\Walk.cs\"}";
        const string Sample=Begin+"SubagentStart\",\"agent_id\":\"agent_2\",\"agent_type\":\"explorer\",\"turn_id\":\"turn_1\"}";
        static readonly string name="Frostwing.test."+Guid.NewGuid().ToString("N");
        static readonly object gate=new object();
        static readonly List<HookEvent> received=new List<HookEvent>();
        static readonly AutoResetEvent signal=new AutoResetEvent(false);
        static int assertions;
        static void Require(bool ok,string note)
        {
            assertions++;
            if(!ok)throw new InvalidOperationException("Hook check failed: "+note);
        }
        static byte[] Frame(string json) {
            var data=Encoding.UTF8.GetBytes(json);
            using(var stream=new MemoryStream(data))return HookMain.ReadInput(stream);
        }
        static HookEvent Event(string json,WorkKind expected) {
            byte[] data=Frame(json);
            Require(data!=null && data.Length==HookWire.Size,"frame missing or wrong length");
            HookEvent e=HookWire.Decode(data,data.Length);
            Require(e!=null && e.Kind==expected && e.Session.Length==24,"classification "+expected);
            return e;
        }
        static void Receive(HookEvent evt) {lock(gate)received.Add(evt);signal.Set();}
        static int Count {get{lock(gate)return received.Count;}}
        static HookEvent WaitFor(int total) {
            var watch=Stopwatch.StartNew();
            while(Count<total && watch.ElapsedMilliseconds<3000)signal.WaitOne(60);
            Require(Count>=total,"message delivery, expected "+total+" got "+Count);
            lock(gate)return received[total-1];
        }
        static void Mapping() {
            HookEvent start=Event(Sample,WorkKind.Think);
            HookEvent end=Event(Begin+"SubagentStop\",\"turn_id\":\"turn_2\",\"agent_id\":\"agent_2\","+
                "\"last_assistant_message\":\""+Secret+"\",\"stop_hook_active\":false}",WorkKind.Done);
            Require(start.Agent.Length==24 && start.Agent==end.Agent && start.Session==end.Session &&
                    start.Type=="SubagentStart" && end.Type=="SubagentStop" && start.Turn!=end.Turn,
                    "stable subagent, parent session and distinct turns");
            HookEvent prompt=Event(Begin+"UserPromptSubmit\",\"turn_id\":\"turn_1\",\"prompt\":\""+Secret+"\"}",WorkKind.Start);
            Require(prompt.Session==start.Session && prompt.Turn==start.Turn && prompt.Agent=="","root identity");
            Event(Begin+"SessionEnd\",\"reason\":\"other\"}",WorkKind.Idle);
            Event(Begin+"Stop\",\"stop_hook_active\":false,\"last_assistant_message\":\"xin\"}",WorkKind.Done);
            Event(Begin+"PermissionRequest\""+Tool+"}",WorkKind.Approve);
            Event(Begin+"Interrupt\",\"turn_id\":\"turn_1\"}",WorkKind.Interrupted);
            Event(Begin+"PreToolUse\""+Tool+"}",WorkKind.Read);
            Event(Begin+"PreToolUse\",\"tool_name\":\"apply_patch\",\"tool_input\":{\"command\":\""+Secret+"\"}}",WorkKind.Write);
            Event(Begin+"PreToolUse\",\"tool_name\":\"mcp__fs__read_file\",\"tool_input\":{\"path\":\""+Secret+"\"}}",WorkKind.Read);
            Event(Begin+"PreToolUse\",\"tool_name\":\"mcp__fs__write_file\",\"tool_input\":{\"text\":\"x\"}}",WorkKind.Write);
            Event(Begin+"PreToolUse\",\"tool_name\":\"random\"}",WorkKind.Think);
            foreach(string s in new[]{"npm test","git status && python -m pytest","./build.ps1 -QA","dotnet test","npx vitest run","go test ./..."})
                Event(Begin+"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\""+s+"\"}}",WorkKind.Test);
            foreach(string s in new[]{"git status --short","Get-Content tests.txt","rg test app","Get-ChildItem .","cat npm.test"})
                Event(Begin+"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\""+s+"\"}}",WorkKind.Read);
            foreach(string s in new[]{"Set-Content demo a","Add-Content test.cs b","echo hi | Out-File demo","git add app"})
                Event(Begin+"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\""+s+"\"}}",WorkKind.Write);
            foreach(string result in new[]{"{\"exit_code\":1}","{\"metadata\":{\"exit_code\":-1}}","{\"isError\":true}",
                "{\"success\":false}","\"Exit code: 1\\nWall time: 1s\\nOutput: demo\"","\"Process exited with code 123\\n\""})
                Event(Begin+"PostToolUse\""+Tool+",\"tool_response\":"+result+"}",WorkKind.Trouble);
            foreach(string result in new[]{"{\"isError\":false}","{\"metadata\":{\"exit_code\":0}}","{\"success\":true}",
                "\"Exit code: 0\\nOutput: some failed checks\"","{\"stdout\":\"Exit code: 9\"}","{\"body\":[{\"exit_code\":2}]}","null"})
                Event(Begin+"PostToolUse\""+Tool+",\"tool_response\":"+result+"}",WorkKind.Think);
            HookEvent child=Event(Begin+"PreToolUse\""+Tool+",\"agent_id\":\"agent_2\"}",WorkKind.Read);
            Require(child.Agent==start.Agent,"subagent tool association");
            HookEvent unicode=Event("\ufeff{\"prompt\":\"寒霜 🌙\\\"\\\\\\n\", \"hook_event_name\":\"UserPromptSubmit\", \"session_id\":\"s\"}",WorkKind.Start);
            Require(unicode.Session!=start.Session,"alternative session");
            int sampleNumber=0;
            foreach(string input in new[]{"","x","null","[]","{}","{\"session_id\":\"x\"}",
                  "{\"hook_event_name\":\"Stop\"}",Begin+"SubagentStart\"}",Begin+"SubagentStop\"}",
                  Begin+"Stop\",\"session_id\":\"other\"}",Begin+"Unsupported\"}",Begin+"Stop\"}{}",
                  Begin+"Stop\",\"agent_id\":true}",Begin+"Stop\",\"agent_id\":\""+new string('x',513)+"\"}",
                  Begin+"Stop\",\"last_assistant_message\":\""+new string('s',HookMain.MaxInput)+"\"}",
                  Begin+"Stop\",\"other\":"+new string('[',90)+"0"+new string(']',90)+"}"})
                Require(Frame(input)==null,"ignore malformed, missing, overlong or unsupported input #"+(++sampleNumber));
            byte[] a=Frame(Begin+"UserPromptSubmit\",\"prompt\":\"hello\"}");
            byte[] b=Frame(Begin+"UserPromptSubmit\",\"prompt\":\""+Secret+"\",\"arbitrary\":{\"test\":1}}");
            Require(BitConverter.ToString(a)==BitConverter.ToString(b),"no prompt or extra data on the wire");
            byte[] c=Frame(Sample);
            Require(HookWire.Decode(c,c.Length-1)==null,"wire length");
            c[2]=(byte)WorkKind.Approve;
            Require(HookWire.Decode(c,c.Length)==null,"invalid type and kind");
            c[1]=254;
            Require(HookWire.Decode(c,c.Length)==null,"unknown event code");
        }
        static void SendRaw(byte[] data) {
            using(var pipe=new NamedPipeClientStream(".",name,PipeDirection.Out,PipeOptions.None,
                  TokenImpersonationLevel.Anonymous)) {
                pipe.Connect(500);
                pipe.Write(data,0,data.Length);
            }
        }
        static long Call(string shell,string executable,bool stalled,string jsonInput=Sample,bool deliver=true) {
            string args="";
            string program=executable;
            if(shell!="") {
                program=shell;
                if(shell=="cmd.exe")args="/d /s /c \"\""+executable+"\"\"";
                else {
                    bool quote=executable.IndexOfAny(new[]{' ', '$', '&', '(', ')', '\'', ';', '`'})>=0;
                    string line=quote?"& '"+executable.Replace("'","''")+"'":executable;
                    args="-NoLogo -NoProfile -NonInteractive -Command \""+line+"\"";
                }
            }
            var info=new ProcessStartInfo(program,args){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            info.EnvironmentVariables[ChildPipe]=name;
            int expected=Count+1;
            Stopwatch watch=Stopwatch.StartNew();
            using(var child=Process.Start(info)) {
                if(!stalled) {
                    byte[] json=Encoding.UTF8.GetBytes(jsonInput);
                    child.StandardInput.BaseStream.Write(json,0,json.Length);
                    child.StandardInput.Close();
                }
                Require(child.WaitForExit(3500),"hook helper exceeded its deadline");
                var elapsed=watch.ElapsedMilliseconds;
                string output=child.StandardOutput.ReadToEnd().Trim();
                string err=child.StandardError.ReadToEnd();
                Require(output=="{}" && err=="" && child.ExitCode==0,"neutral exit and output via "+shell);
                if(!stalled && deliver)Require(WaitFor(expected).Type=="SubagentStart","stdin via "+shell);
                else Require(Count==expected-1,"unexpected message from empty or invalid input");
                return elapsed;
            }
        }
        static void Transport(bool shells,bool stress) {
            var valid=Frame(Sample);
            int before=Count;
            var sw=Stopwatch.StartNew();
            Require(!HookWire.Send(name,valid),"helper must not start a disabled pet");
            Console.WriteLine("No listener, direct send: {0} ms.",sw.ElapsedMilliseconds);
            using(var server=new HookServer(name,Receive)) {
                server.Start();server.Start();
                // One connected but silent process must not block healthy clients.
                using(var stalled=new NamedPipeClientStream(".",name,PipeDirection.Out)) {
                    stalled.Connect(500);
                    SendRaw(new byte[2]);
                    byte[] huge=new byte[1024];
                    Buffer.BlockCopy(valid,0,huge,0,valid.Length);
                    try { SendRaw(huge); } catch(IOException) { } // Early receive-side rejection.
                    using(var interrupted=new NamedPipeClientStream(".",name,PipeDirection.Out))interrupted.Connect(500);
                    Require(HookWire.Send(name,valid),"send with silent peer");
                    WaitFor(before+1);
                    Thread.Sleep(440);
                }
                Require(Count==before+1,"bad packet or disconnected client delivered");
                string exe=Assembly.GetExecutingAssembly().Location;
                long first=Call("",exe,false), second=Call("",exe,false);
                long bounded=Call("",exe,true);
                Console.WriteLine("Isolated helper: first {0} ms, second {1} ms, stalled stdin {2} ms.",first,second,bounded);
                Require(bounded<1800,"stalled parent wait");
                Call("",exe,false,"{\"unknown\":\""+Secret+"\"}",false);
                Call("",exe,false,Begin+"Stop\",\"message\":\""+new string('x',HookMain.MaxInput)+"\"}",false);
                if(shells) {
                    foreach(string shell in new[]{"powershell.exe","pwsh.exe","cmd.exe"})
                        Console.WriteLine("stdin via {0} in {1} ms.",shell,Call(shell,exe,false));
                }
                int mark=Count,missed=0;
                int N=stress?24:8,Repeat=stress?100:35;
                var workers=new Thread[N];
                var go=new ManualResetEvent(false);
                sw.Restart();
                for(int client=0;client<N;client++) {
                    int index=client;
                    workers[client]=new Thread(delegate() {
                        go.WaitOne();
                        for(int i=0;i<Repeat;i++) {
                            byte[] message=Frame(Sample.Replace("agent_2","agent"+index+"_"+i));
                            if(!HookWire.Send(name,message))Interlocked.Increment(ref missed);
                        }
                    });
                    workers[client].Start();
                }
                go.Set();
                foreach(Thread worker in workers)Require(worker.Join(8000),"concurrent client deadline");
                go.Dispose();
                int total=N*Repeat;
                WaitFor(mark+total-missed);
                Console.WriteLine("{0} simultaneous callers, {1}/{2} unique submissions in {3} ms.",
                    N,Count-mark,total,sw.ElapsedMilliseconds);
                Require(Count==mark+total && missed==0,"concurrent delivery");
                var unique=new HashSet<string>();
                lock(gate)for(int i=mark;i<received.Count;i++)unique.Add(received[i].Agent);
                Require(unique.Count==total,"duplicate, stolen or lost identities");
            }
            int last=Count;
            using(var again=new HookServer(name,Receive)) {
                again.Start();
                Require(HookWire.Send(name,valid),"reopen");
                WaitFor(last+1);
            }
            Require(!HookWire.Send(name,valid),"closed endpoint");
        }
        static int Main(string[] args)
        {
            string testPipe=Environment.GetEnvironmentVariable(ChildPipe);
            if(!string.IsNullOrEmpty(testPipe) && testPipe.StartsWith("Frostwing.test.",StringComparison.Ordinal))
                return HookMain.Run(testPipe);
            try {
                Mapping();
                Transport(Array.IndexOf(args,"--shells")>=0,Array.IndexOf(args,"--stress")>=0);
                Console.WriteLine("Hook verification passed, {0} checks.",assertions);
                return 0;
            } catch(Exception e) { Console.Error.WriteLine(e);return 1; }
        }
    }
}
