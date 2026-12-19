using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Threading;

namespace Frostwing
{
    // The user's hook file, local delivery and live activity are separate states.
    // Never show "receiving" just because an entry exists in hooks.json.
    internal sealed class WorkLink : IDisposable
    {
        internal readonly WorkDirector Work;
        readonly Dispatcher ui;
        readonly Action<HookEvent> deliver;
        internal readonly CodexRegistration Registration;
        readonly object gate=new object();
        readonly Queue<HookEvent> mailbox=new Queue<HookEvent>();
        HookServer inbox;
        bool posted,closed;
        int packets, turns, tools, helpers;
        string receipt="";
        string problem="";
        internal bool QuietFull=true, Balloon, Enabled=true;
        internal bool Registered {get{return Registration!=null && Registration.Registered;}}
        internal bool HasEntries {get{return Registration!=null && Registration.Any;}}
        internal bool Available {get{return Registration!=null && Registration.Readable;}}
        internal bool Listening {get{return inbox!=null;}}
        internal bool Heard {get{return Listening && packets>0;}}
        internal string Receipt {get{return Heard?receipt:"";}}
        internal string Issue {get{return problem;}}
        internal WorkLink(WorkDirector work,Dispatcher dispatcher,Action<HookEvent> handler,CodexRegistration reg){
            Work=work;ui=dispatcher;deliver=handler;Registration=reg;
        }
        internal void Load(string[] s){
            if(s==null)return;
            if(s.Length>8)Enabled=s[8]!="0";
            if(s.Length>9)Work.ShowHelpers=s[9]!="0";
            if(s.Length>10)Work.ShowBanner=s[10]!="0";
            if(s.Length>11)Work.Celebrate=s[11]!="0";
            if(s.Length>12)QuietFull=s[12]!="0";
            if(s.Length>13)Balloon=s[13]=="1";
        }
        internal string[] Store(string[] original){
            var a=new List<string>(original);
            foreach(bool b in new[]{Enabled,Work.ShowHelpers,Work.ShowBanner,Work.Celebrate,QuietFull,Balloon})
                a.Add(b?"1":"0");
            return a.ToArray();
        }

        // Only one queued dispatcher operation. Bound the burst size so that
        // even a faulty local sender cannot starve the display or mouse.
        void Enqueue(HookServer pipe,HookEvent packet){
            lock(gate){
                if(closed || pipe!=inbox || ui.HasShutdownStarted)return;
                if(mailbox.Count>=256)mailbox.Dequeue();
                mailbox.Enqueue(packet);
                if(posted)return;
                posted=true;
            }
            ui.BeginInvoke(DispatcherPriority.Background,new Action(delegate{Flush(pipe);}));
        }
        void Flush(HookServer pipe){
            for(int i=0;i<40;i++){
                HookEvent next;
                lock(gate){
                    if(closed || pipe!=inbox)return;
                    if(mailbox.Count==0){posted=false;return;}
                    next=mailbox.Dequeue();
                }
                if(!Enabled || !Registered)continue;
                // The demo never enters this path. Retain only counters and the
                // time and name of the latest event, for this listener's life.
                packets++;
                if(next.Type=="UserPromptSubmit")turns++;
                if(next.Type=="PreToolUse")tools++;
                if(next.Type=="SubagentStart")helpers++;
                receipt=String.Format(CultureInfo.InvariantCulture,
                    "本次接收 {0} 条    ·    任务 {1}    工具 {2}    小龙 {3}\n最近  {4:HH:mm:ss}    {5}",
                    packets,turns,tools,helpers,DateTime.Now,next.Type);
                deliver(next);
            }
            if(!ui.HasShutdownStarted)ui.BeginInvoke(DispatcherPriority.Background,new Action(delegate{Flush(pipe);}));
        }
        void EndListener(){
            HookServer old;
            lock(gate){old=inbox;inbox=null;mailbox.Clear();posted=false;}
            packets=turns=tools=helpers=0;receipt="";
            if(old!=null)old.Dispose();
        }
        internal void Refresh(double now,bool read=true){
            if(closed)return;
            if(Registration!=null && read)Registration.Refresh();
            problem=Registration==null?"找不到内置联动组件，桌宠仍可单独使用。":Registration.Issue;
            if(!Registered || !Enabled){
                if(inbox!=null){
                    EndListener();
                    if(!Work.Previewing)Work.Reset(now);
                }
                return;
            }
            if(inbox!=null)return;
            try{
                HookServer pipe=null;
                pipe=new HookServer(delegate(HookEvent e){Enqueue(pipe,e);});
                lock(gate)inbox=pipe;
                pipe.Start();
            }catch(Exception){
                EndListener();
                problem="无法启动本机通信，请稍后再试。";
            }
        }
        internal bool Register(bool add,double now){
            if(Registration==null || closed)return false;
            if(!Registration.Change(add)){problem=Registration.Issue;return false;}
            if(add)Enabled=true;
            Refresh(now,false);
            return problem.Length==0;
        }
        internal string Status {
            get{
                if(problem.Length>0)return "联动不可用";
                if(!Registered)return HasEntries?"需要更新":"未登记";
                if(!Enabled)return "已暂停";
                if(Heard)return "已收到事件";
                return "等待首个事件";
            }
        }
        internal string Explanation {
            get{
                if(problem.Length>0)return problem;
                if(!Registered)return HasEntries?
                    "检测到旧版或不完整的登记。更新后请在 Codex 中重新审阅。":
                    "登记后，对当前用户的 Codex 项目生效。可随时解除，也可以直接看演示。";
                if(!Enabled)return "已暂停接收。要一起工作，请打开下方的联动开关。";
                if(Heard)return "点击桌宠的任务气泡可以回到 Codex。需要授权时，请在 Codex 里确认。";
                return "已登记 9 项规则。请在 Codex 设置 → Hooks 或命令行 /hooks 中审阅小霜的规则，确认后新开任务。演示不计入接收记录。";
            }
        }
        public void Dispose(){
            lock(gate)closed=true;
            EndListener();
        }
    }
}
