using System;
using System.Collections.Generic;
using System.Globalization;

namespace Frostwing
{
    // This state machine only sees the small, allow-listed packet, never the hook's
    // command or transcript. All timestamps use the pet's monotonic frame clock.
    internal sealed class WorkDirector
    {
        sealed class Run {
            internal string Session,Turn;
            internal double Born,Last,ToolUntil,ApprovalUntil,HoldUntil,LastPre=-10,LastPost=-10;
            internal bool FollowingPost;
            internal WorkKind Tool=WorkKind.Think;
            internal int Open;
            internal bool Fault;
            internal WorkKind Phase(double t){
                if(t<ApprovalUntil)return WorkKind.Approve;
                if(t<HoldUntil)return WorkKind.Trouble;
                if(t-Born<1.025)return WorkKind.Start;
                if(t<ToolUntil || (Open>0 && t-LastPre<180))return Tool;
                return WorkKind.Think;
            }
        }
        sealed class Child {
            internal string Key,Session;
            internal int Number;
            internal WorkKind Kind;
            internal double Born,Last,Leave=Double.PositiveInfinity;
            internal bool Shown,Completed,Failed;
        }

        readonly Dictionary<string,Run> sessions=new Dictionary<string,Run>();
        readonly Dictionary<string,double> closed=new Dictionary<string,double>();
        readonly List<Child> brood=new List<Child>();
        readonly List<string> garbage=new List<string>();
        readonly Motion actor;
        readonly Hatchlings flock;
        readonly WorkBanner banner;
        internal WorkDirector(Motion actor){
            this.actor=actor;
            flock=actor.Flight;banner=actor.Ribbon;
        }
        double lastFrame, changedAt=-99, urgentUntil, lastSweep=-1;
        double finishAt=-100,finishUntil=-100,finishedAge,inspectUntil,firstPing=-1;
        double spinAt=double.PositiveInfinity,lastAutoSpin=-100, lastNotice=-100;
        WorkKind finish=WorkKind.Idle;
        string inspectKey, notice;
        int serial;
        bool lastFault, activeDemo;
        Run sessionClosure;
        const double ClosingGrace=.78;
        double demoAt;
        int cue;
        string bannerLine, badge;
        int lastSecond=-100, lastCount=-1;
        bool refreshCaption=true;
        internal bool Previewing {get{return activeDemo;}}
        internal bool ShowHelpers=true, ShowBanner=true, Celebrate=true;
        internal bool IsMuted {get;set;}
        internal WorkKind Current {get;private set;}
        internal int Running {get{return sessions.Count;}}
        internal int Helpers {get;private set;}
        internal double LastSignal {get{return firstPing;}}
        internal double ActiveSeconds {get;private set;}
        internal bool HasWork {get{return sessions.Count>0 || Helpers>0;}}
        internal int Notices {get;private set;}
        internal bool NeedsAttention {get{return Current==WorkKind.Approve;}}
        internal Action<WorkKind,string> OnNotice {get;set;}
        const double Timeout=45*60;
        static string Key(string session,string id){return session+"|"+id;}
        static string DoneKey(string session,string id){return "t|"+Key(session,id);}
        static string TickKey(string session,string id){return "a|"+Key(session,id);}
        static bool IsEnding(WorkKind kind){return kind==WorkKind.Done || kind==WorkKind.Interrupted;}
        bool Closed(string k,double now){
            double until;
            return closed.TryGetValue(k,out until) && now<until;
        }
        void Mark(string k,double now){
            if(closed.Count>=320) {
                string first=null;double oldest=double.MaxValue;
                foreach(var e in closed)if(e.Value<oldest){oldest=e.Value;first=e.Key;}
                if(first!=null)closed.Remove(first);
            }
            closed[k]=now+90;
        }
        Child Find(string key){
            for(int i=0;i<brood.Count;i++)if(brood[i].Key==key)return brood[i];
            return null;
        }
        void SendHome(string session,double t,bool immediate){
            foreach(Child child in brood)if(child.Session==session) {
                child.Leave=Math.Min(child.Leave,immediate?t:Math.Max(t+.09,child.Born+.82));
                Mark(TickKey(session,child.Key.Substring(session.Length+1)),t);
            }
        }
        void Finish(Run run,WorkKind kind,double t,bool sessionOnly=false){
            if(run==null)return;
            if(run.Turn.Length>0)Mark(DoneKey(run.Session,run.Turn),t);
            sessions.Remove(run.Session);
            SendHome(run.Session,t,kind==WorkKind.Interrupted);
            sessionClosure=sessionOnly?run:null;
            finish=kind;finishAt=t;lastFault=run.Fault;
            finishedAge=Math.Max(0,t-run.Born);
            finishUntil=t+(sessionOnly?3.7:kind==WorkKind.Interrupted?3.0:6.4);
            if(sessions.Count==0){
                if(!sessionOnly && kind==WorkKind.Done && !run.Fault && finishedAge>=9 && t-lastAutoSpin>20)
                    spinAt=t+1.12;
                else spinAt=double.PositiveInfinity;
            }
            refreshCaption=true;
        }
        internal void Reset(double t){
            actor.Job.Pair.Reset(t);
            if(brood.Count>0)flock.Clear(t);
            sessions.Clear();closed.Clear();brood.Clear();
            activeDemo=false;serial=Helpers=0;
            spinAt=Double.PositiveInfinity;
            finish=WorkKind.Idle;finishUntil=finishAt=-100;
            inspectKey=null;inspectUntil=0;
            urgentUntil=0;refreshCaption=true;
            Current=WorkKind.Idle;
            ActiveSeconds=0;lastFault=false;sessionClosure=null;
            changedAt=t;
            actor.Job.Set(WorkKind.Idle,t);
            banner.Hide(t);
        }
        internal void Receive(HookEvent ev,double now){
            if(activeDemo)Reset(now);
            firstPing=now;
            Process(ev,now);
        }

        void Process(HookEvent ev,double now){
            if(ev==null || String.IsNullOrEmpty(ev.Session))return;
            string session=ev.Session, turn=ev.Turn??"",agent=ev.Agent??"";
            string type=ev.Type;
            Run run;
            sessions.TryGetValue(session,out run);
            bool childStop=type=="SubagentStop";
            bool explicitStart=type=="UserPromptSubmit";
            // SessionEnd is synchronous and can beat (or outlive) an async
            // Stop on CLI shutdown. It also fires on archive and idle close.
            // Only an explicit Interrupt means the user interrupted a turn.
            string endKey="e|"+session;
            if(type=="SessionEnd"){
                Mark(endKey,now);
                if(run!=null)Finish(run,WorkKind.Done,now,true);
                SendHome(session,now,true);
                return;
            }
            if(sessionClosure!=null && sessionClosure.Session==session && agent.Length==0 &&
               now-finishAt<=ClosingGrace && (type=="Stop" || type=="Interrupt") &&
               (turn.Length==0 || sessionClosure.Turn.Length==0 || turn==sessionClosure.Turn)){
                Finish(sessionClosure,type=="Interrupt"?WorkKind.Interrupted:WorkKind.Done,now);
                return;
            }
            if(!explicitStart && Closed(endKey,now))return;
            // Async hooks can cross: a late child start, post-tool or permission
            // packet must never resurrect a session that already stopped.
            if(turn.Length>0 && Closed(DoneKey(session,turn),now) && !childStop)return;
            if(explicitStart && agent.Length==0)closed.Remove(endKey);
            if(agent.Length>0) {
                string id=Key(session,agent), tomb=TickKey(session,agent);
                Child kid=Find(id);
                if(childStop || type=="Stop" || type=="Interrupt"){
                    Mark(tomb,now);
                    if(kid!=null){
                        if(Double.IsInfinity(kid.Leave))kid.Completed=type!="Interrupt" && !kid.Failed;
                        kid.Leave=Math.Min(kid.Leave,Math.Max(now,kid.Born+.84));
                    }
                    return;
                }
                if(Closed(tomb,now))return;
                if(type=="SubagentStart" || kid!=null){
                    if(kid==null){
                        if(brood.Count>=64)return;
                        if(brood.Count==0)serial=0;
                        kid=new Child{Key=id,Session=session,Number=++serial,Born=now};
                        brood.Add(kid);
                        refreshCaption=true;
                    }
                    if((type!="SubagentStart"||kid.Last<=0) && !IsEnding(ev.Kind)){
                        kid.Kind=ev.Kind==WorkKind.Idle?WorkKind.Think:ev.Kind;
                        if(kid.Shown)flock.Set(kid.Key,kid.Kind,now);
                    }
                    if(type=="PostToolUse")kid.Failed=ev.Kind==WorkKind.Trouble;
                    kid.Last=now;
                }
                // The child may have its own turn ID. Only explicit requests for
                // attention may change the parent's visible state.
                if(run!=null){
                    run.Last=now;
                    if(type=="PermissionRequest")run.ApprovalUntil=now+180;
                    if(type=="PostToolUse"&&run.ApprovalUntil>now)run.ApprovalUntil=0;
                    return;
                }
                if(type!="SubagentStart" && type!="PermissionRequest")return;
                turn="";
            }
            if(type=="Stop" || type=="Interrupt"){
                if(run!=null && (turn.Length==0 || run.Turn.Length==0 || turn==run.Turn))
                    Finish(run,type=="Interrupt"?WorkKind.Interrupted:WorkKind.Done,now);
                else if(turn.Length>0)Mark(DoneKey(session,turn),now);
                return;
            }
            if(childStop)return;
            if(run!=null && run.Turn.Length>0 && turn.Length>0 && run.Turn!=turn){
                if(!explicitStart && now-run.Last<1.5)return;
                Mark(DoneKey(session,run.Turn),now);
                SendHome(session,now,false);
                sessions.Remove(session);
                run=null;
            }
            if(run==null){
                if(sessions.Count>=24)return;
                run=new Run{Session=session,Turn=turn,Born=now,Last=now};
                sessions.Add(session,run);spinAt=double.PositiveInfinity;sessionClosure=null;
                finish=WorkKind.Idle;finishUntil=-100;
                refreshCaption=true;
            }else if(turn.Length>0 && run.Turn.Length==0)run.Turn=turn;
            run.Last=now;
            if(type=="PermissionRequest"){
                run.ApprovalUntil=now+180;
                return;
            }
            if(type=="PreToolUse"){
                bool reversed=run.FollowingPost && now-run.LastPost<.16 && run.Open==0;
                if(!reversed)run.Open=Math.Min(run.Open+1,20);
                run.FollowingPost=false;run.LastPre=now;
                run.Tool=ev.Kind;
                run.ToolUntil=now+(ev.Kind==WorkKind.Test?2.4:1.85);
                if(now+179.4<run.ApprovalUntil) return;
                run.ApprovalUntil=0;
            }
            if(type=="PostToolUse"){
                run.ApprovalUntil=0;
                run.FollowingPost=run.Open==0;run.LastPost=now;
                run.Open=Math.Max(0,run.Open-1);
                run.Fault=ev.Kind==WorkKind.Trouble;
                if(run.Fault){
                    run.HoldUntil=now+1.65;
                    run.ToolUntil=0;
                }else if(run.ToolUntil>now || run.LastPre>0){
                    run.ToolUntil=Math.Max(run.ToolUntil,now+.52);
                }
            }
        }
        void Expire(double t){
            if(t-lastSweep<1)return;
            lastSweep=t;
            garbage.Clear();
            foreach(var e in closed) if(t>e.Value)garbage.Add(e.Key);
            foreach(string s in garbage)closed.Remove(s);
            garbage.Clear();
            foreach(var e in sessions)if(t-e.Value.Last>Timeout)garbage.Add(e.Key);
            foreach(string s in garbage){
                sessions.Remove(s);SendHome(s,t,true);
            }
        }
        Run Select(double t){
            Run best=null;
            foreach(Run r in sessions.Values){
                if(best==null || (r.ApprovalUntil>t && best.ApprovalUntil<=t) ||
                   (r.ApprovalUntil>t)==(best.ApprovalUntil>t) && r.Last>best.Last)
                    best=r;
            }
            return best;
        }
        bool BlockMeeting(){
            return !ShowHelpers || IsMuted || actor.Held || actor.Pressed || actor.Spinning ||
                actor.MenuOpen || actor.Mood>=0 || actor.Walk.Active || (actor.Rest.Manual && actor.Rest.Kind>=0) ||
                Current==WorkKind.Approve || Current==WorkKind.Trouble || IsEnding(Current) || Current==WorkKind.Idle;
        }
        void UpdateChildren(double t){
            if(!ShowHelpers && flock.VisibleCount>0) {
                bool any=false;
                foreach(var kid in brood)if(kid.Shown){kid.Shown=false;any=true;}
                if(any)flock.Clear(t);
            }
            int visible=0;
            for(int i=brood.Count-1;i>=0;i--){
                var c=brood[i];
                if(t>=c.Leave || t-c.Last>Timeout){
                    if(c.Shown){
                        bool cheer=c.Completed && !BlockMeeting() && sessions.ContainsKey(c.Session) &&
                            brood.Count<=4 && actor.Job.Pair.Finish(flock.Find(c.Key),t,activeDemo);
                        if(!cheer)flock.Retire(c.Key,t);
                    }
                    brood.RemoveAt(i);refreshCaption=true;
                }else if(c.Shown)visible++;
            }
            Helpers=brood.Count;
            if(ShowHelpers)foreach(var c in brood){
                if(visible>=4)break;
                if(c.Shown || !Double.IsInfinity(c.Leave))continue;
                c.Shown=true;visible++;
                flock.Set(c.Key,c.Kind,t);
                if(!BlockMeeting() && t-c.Born<.48)actor.Job.Pair.Arrive(flock.Find(c.Key),t,activeDemo);
            }
        }

        // A touch on a hatchling shows a safe summary for that child only.
        internal bool Inspect(string key,double now){
            Child c=Find(key);
            if(c==null || !c.Shown)return false;
            flock.Pet(key,now);
            inspectKey=key;inspectUntil=now+3.8;refreshCaption=true;
            return true;
        }
        internal static string Clock(double age){
            int v=Math.Max(0,Math.Min(359999,(int)age));
            return v<3600
                ? String.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}",v/60,v%60)
                : String.Format(CultureInfo.InvariantCulture,"{0}:{1:00}:{2:00}",v/3600,v/60%60,v%60);
        }
        internal static string Short(WorkKind kind){
            switch(kind){
                case WorkKind.Start:return "收到任务";
                case WorkKind.Think:return "思考中";
                case WorkKind.Read:return "阅读中";
                case WorkKind.Write:return "编写中";
                case WorkKind.Test:return "检查中";
                case WorkKind.Trouble:return "遇到问题";
                case WorkKind.Approve:return "等待确认";
                case WorkKind.Done:return "本轮结束";
                case WorkKind.Interrupted:return "已经暂停";
                default:return "待命";
            }
        }
        string Line(WorkKind state){
            switch(state){
                case WorkKind.Start:return "交给我吧";
                case WorkKind.Think:return Helpers>0?"和小龙一起想":"让我想想";
                case WorkKind.Read:return "在读代码";
                case WorkKind.Write:return "在改代码";
                case WorkKind.Test:return "在做检查";
                case WorkKind.Trouble:return "咦，遇到问题了";
                case WorkKind.Approve:return "等你确认一下";
                case WorkKind.Done:return sessionClosure!=null?"会话已结束":lastFault?"有结果啦，来看看":"这一轮结束啦";
                case WorkKind.Interrupted:return "那就先停一下";
                default:return "";
            }
        }
        void Caption(double t){
            Child pinned=t<inspectUntil && ShowHelpers && !NeedsAttention?Find(inspectKey):null;
            if(pinned==null && inspectKey!=null){
                inspectKey=null;refreshCaption=true;
            }
            double age=pinned==null?ActiveSeconds:t-pinned.Born;
            if(refreshCaption || lastSecond!=(int)age || lastCount!=Helpers){
                refreshCaption=false;lastSecond=(int)age;lastCount=Helpers;
                bannerLine=pinned==null?Line(Current):"小龙 "+pinned.Number+" · "+(pinned.Kind==WorkKind.Think?"协作中":Short(pinned.Kind));
                badge=(activeDemo?"演示 ":"")+Clock(age);
                if(pinned==null && Helpers>4)badge=Helpers+"只 · "+Clock(age);
            }
            if(!IsMuted && (ShowBanner||pinned!=null) && Current!=WorkKind.Idle && actor.BubbleAlpha<=.02 &&
               !actor.Held && !actor.Pressed && !actor.MenuOpen && !actor.Spinning){
                banner.Show(pinned==null?Current:pinned.Kind,bannerLine,badge,t);
            }else banner.Hide(t);
        }
        void Set(WorkKind next,double now){
            if(next==Current)return;
            // Let a gesture make contact before swapping props. Requests for
            // attention and end events can always pre-empt this short dwell.
            if(next!=WorkKind.Idle && next!=WorkKind.Approve && !IsEnding(next) &&
               Current!=WorkKind.Idle && !IsEnding(Current) && Current!=WorkKind.Approve &&
               next!=WorkKind.Trouble && now<urgentUntil)return;
            Current=next;changedAt=now;
            urgentUntil=now+(next==WorkKind.Think?.63:next==WorkKind.Start?.93:next==WorkKind.Trouble?1.40:1.38);
            refreshCaption=true;
            actor.Job.Set(next,now);
            if(next==WorkKind.Approve || IsEnding(next)){
                notice=Line(next);
                if(!IsMuted && !activeDemo && (next==WorkKind.Approve || (sessionClosure==null && now-lastNotice>3))){
                    lastNotice=now;
                    Notices++;
                    if(OnNotice!=null)OnNotice(next,notice);
                }
            }
        }
        internal bool Step(double t){
            if(activeDemo)PlayTimeline(t);
            Expire(t);
            Run selected=Select(t);
            WorkKind want=selected==null?(t<finishUntil?finish:WorkKind.Idle):selected.Phase(t);
            if(selected==null && sessionClosure!=null){
                if(t<finishAt+ClosingGrace)want=Current;
                if(t>=finishUntil)sessionClosure=null;
            }
            ActiveSeconds=selected!=null?Math.Max(0,t-selected.Born):
                (IsEnding(want) || sessionClosure!=null)?finishedAge:0;
            if(activeDemo && t>=finishUntil && IsEnding(finish) && !HasWork){
                activeDemo=false;refreshCaption=true;
            }
            Set(want,t);
            UpdateChildren(t);
            actor.Job.Pair.Step(t,BlockMeeting());
            if(!Double.IsInfinity(spinAt) && t>=spinAt){
                if(IsMuted || !Celebrate || actor.Pressed || actor.Held || actor.MenuOpen ||
                   actor.Mood>=0 || actor.Rest.Manual || actor.Walk.Active || t-spinAt>1.7 || want!=WorkKind.Done){
                    spinAt=Double.PositiveInfinity;
                }else if(!actor.Spinning){
                    actor.StartSpin();lastAutoSpin=t;spinAt=Double.PositiveInfinity;
                }
            }
            Caption(t);
            double dt=Math.Min(.12,Math.Max(0,t-lastFrame));lastFrame=t;
            bool active=flock.Update(t,dt,actor.Tilt);
            return banner.Step(t) || active || t-changedAt<.4;
        }

        // Runs through the same event path as real hooks. No shell, file or Codex
        // operation is triggered by the preview. A live packet always takes over.
        struct DemoCue {
            internal double Time;
            internal HookEvent Packet;
            internal DemoCue(double t,string action,WorkKind state,string child=""){
                Time=t;Packet=new HookEvent(action,"preview","01",child,state);
            }
        }
        static readonly DemoCue[] demo={
            new DemoCue(.00,"UserPromptSubmit",WorkKind.Start),
            new DemoCue(3.60,"SubagentStart",WorkKind.Read,"01"),
            new DemoCue(4.54,"SubagentStart",WorkKind.Write,"02"),
            new DemoCue(5.44,"SubagentStart",WorkKind.Test,"03"),
            new DemoCue(5.84,"PreToolUse",WorkKind.Read),
            new DemoCue(7.36,"PostToolUse",WorkKind.Think),
            new DemoCue(7.44,"PreToolUse",WorkKind.Write),
            new DemoCue(9.15,"SubagentStop",WorkKind.Done,"01"),
            new DemoCue(10.93,"PostToolUse",WorkKind.Think),
            new DemoCue(11.05,"PermissionRequest",WorkKind.Approve),
            new DemoCue(14.09,"PreToolUse",WorkKind.Test),
            new DemoCue(16.38,"SubagentStop",WorkKind.Done,"02"),
            new DemoCue(17.41,"PostToolUse",WorkKind.Trouble),
            new DemoCue(19.12,"PreToolUse",WorkKind.Write),
            new DemoCue(21.82,"PostToolUse",WorkKind.Think),
            new DemoCue(21.94,"PreToolUse",WorkKind.Test),
            new DemoCue(23.58,"SubagentStop",WorkKind.Done,"03"),
            new DemoCue(24.48,"PostToolUse",WorkKind.Think),
            new DemoCue(24.90,"Stop",WorkKind.Done)
        };
        internal const double DemoLength=31.35;
        internal bool StartDemo(double t){
            if(!activeDemo && HasWork)return false;
            Reset(t);
            activeDemo=true;cue=0;demoAt=t;lastAutoSpin=-100;
            actor.Message=null;actor.BubbleAlpha=0;
            PlayTimeline(t);
            return true;
        }
        void PlayTimeline(double t){
            while(cue<demo.Length && t-demoAt+1e-6>=demo[cue].Time){
                var ev=demo[cue++];
                Process(ev.Packet,demoAt+ev.Time);
            }
        }
    }
}
