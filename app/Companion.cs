using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using System.Windows.Controls;

namespace Frostwing
{
    internal static class Program
    {
        const string Name=@"Local\Frostwing.";
        static void Signal(string name){
            EventWaitHandle channel;
            if(EventWaitHandle.TryOpenExisting(Name+name,out channel))using(channel)channel.Set();
        }
        static RegisteredWaitHandle Watch(EventWaitHandle evt,Companion main,Action action){
            return ThreadPool.RegisterWaitForSingleObject(evt, delegate{
                if (!main.Dispatcher.HasShutdownStarted)main.Dispatcher.BeginInvoke(action);
            },null,-1,false);
        }

        [STAThread]
        static void Main(string[] args)
        {
            string option=args.Length==1?args[0]:"";
            if(option=="--codex-install" || option=="--codex-remove" || option=="--codex-status"){
                try{
                    var config=CodexRegistration.ForUser();
                    bool ok=option=="--codex-status"?config.Registered:config.Change(option=="--codex-install");
                    if(ok && option!="--codex-status")Signal("Reload.60");
                    Environment.ExitCode=ok?0:2;
                }catch(Exception){Environment.ExitCode=3;}
                return;
            }
            bool preview=option=="--demo",settings=option=="--codex-settings";
            bool first;
            using (Mutex guard = new Mutex(true, Name+"WhiteDragon.41D7", out first))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, Name+"Restore.41D7"))
            using (EventWaitHandle demo = new EventWaitHandle(false, EventResetMode.AutoReset, Name+"Preview.60"))
            using (EventWaitHandle reload = new EventWaitHandle(false, EventResetMode.AutoReset, Name+"Reload.60"))
            using (EventWaitHandle options = new EventWaitHandle(false, EventResetMode.AutoReset, Name+"Settings.60"))
            {
                if (!first) { (preview?demo:settings?options:show).Set();return; }
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var main = new Companion();
                if(preview || settings)main.Loaded+=delegate{
                    main.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                        preview?new Action(main.Replay):new Action(main.OpenLink));
                };
                var registrations=new[]{
                    Watch(show,main,main.ReturnHome),Watch(demo,main,main.Replay),
                    Watch(reload,main,main.RefreshLink),Watch(options,main,main.OpenLink)
                };
                try { app.Run(main); }
                finally {
                    foreach(var item in registrations)item.Unregister(null);
                    guard.ReleaseMutex();
                }
            }
        }
    }

    internal sealed class Companion : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct NativePoint { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out NativePoint p);
        [DllImport("user32.dll")] static extern uint GetMessagePos();
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Bounds rc);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int l, uint flags);

        static readonly string PrefsFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FrostwingDesk", "settings.txt");
        static readonly double[] Sizes = { .84375, 1, 1.375, 1.875 };
        // The sole sits above the transparent footer. Resize around it
        // instead of around the top-left of the transparent window.
        const double Ground = (66+1010*Dragon.Factor)/Motion.Height;
        bool oldCanvas, oldScale;
        int previousSize;
        static double ScaleFor(int i)
        {
            return Math.Min(Sizes[i],Math.Max(.45,(SystemParameters.WorkArea.Height-4)/Motion.Height));
        }
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Motion motion = new Motion();
        readonly DragonSurface art;
        readonly DragGesture gesture = new DragGesture();
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Input);
        readonly TimeSpan slow = TimeSpan.FromMilliseconds(40);
        bool followingDisplay;
        TimeSpan lastDisplay;
        readonly RefreshGate cadence=new RefreshGate();
        IntPtr handle;
        Bounds startWindow;
        Point? buttonOrigin;
        System.Drawing.Point? saved;
        bool talk=true, closed, ready, doubleTap;
        int size=0;
        double dragTilt, lastX, lastMove, lastFrame, pressTime;
        int lastWindowX,lastWindowY;
        readonly Random strollRandom=new Random();
        bool autoWalk=true, onRoute, requested;
        int walkStart,walkTop,walkLast,preferred,parkX,parkY;
        double nextWalk,walkScale;
        Forms.NotifyIcon tray;
        System.Drawing.Icon icon;
        ContextMenu menu;
        HwndSource source;

        readonly WorkDirector tasks;
        readonly WorkLink link;
        LinkPanel panel;
        bool quiet;
        double nextQuietCheck;
        readonly TimeSpan backgroundCadence=TimeSpan.FromMilliseconds(310);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Bounds r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref NativePoint p);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int GetClassName(IntPtr h,System.Text.StringBuilder value,int n);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        bool openingCodex;
        int returnRequest;

        internal void RefreshLink(){
            if(closed || !ready)return;
            link.Refresh(clock.Elapsed.TotalSeconds);
            if(panel!=null)panel.Sync();
        }
        internal void Replay(){
            if(closed || !ready || (tasks.HasWork && !tasks.Previewing))return;
            if(tasks.Previewing)tasks.Reset(clock.Elapsed.TotalSeconds);
            ToggleDemo();
        }
        internal void ToggleDemo(){
            if(closed || !ready)return;
            motion.MenuOpen=false;
            double now=clock.Elapsed.TotalSeconds;
            if(tasks.Previewing)tasks.Reset(now);
            else if(!tasks.HasWork){
                StopWalk();
                tasks.StartDemo(now);
            }
            Tick();
        }
        void OptionsChanged(){
            Save();
            nextQuietCheck=0;
            Tick();
        }
        internal void OpenLink(){
            if(closed || !ready)return;
            motion.MenuOpen=false;
            if(panel!=null){panel.Activate();return;}
            link.Refresh(clock.Elapsed.TotalSeconds);
            panel=new LinkPanel(link,delegate{return clock.Elapsed.TotalSeconds;},OptionsChanged,ToggleDemo,JumpToCodex);
            panel.Owner=this;
            panel.Closed+=delegate{panel=null;};
            panel.Show();
            panel.Activate();
        }
        void Receive(HookEvent e){
            if(closed || !ready || !link.Listening)return;
            if(!tasks.HasWork || tasks.Previewing){
                if(onRoute || requested)StopWalk();
                motion.Message=null;
            }
            tasks.Receive(e,clock.Elapsed.TotalSeconds);
        }
        void Notice(WorkKind state,string text){
            if(!link.Balloon || tray==null || quiet || tasks.Previewing || closed)return;
            if(state!=WorkKind.Approve && (state!=WorkKind.Done || tasks.ActiveSeconds<30))return;
            // Incoming packets must never change focus.
            try{if(CodexDesktop.IsForeground())return;}catch(Exception){}
            try{
                string note=state==WorkKind.Approve?"Codex 正在等你确认，请在原窗口中处理。":
                    "本轮对话已结束，用时 "+WorkDirector.Clock(tasks.ActiveSeconds)+"。";
                tray.ShowBalloonTip(4200,"小霜 · Codex",note,Forms.ToolTipIcon.Info);
            }catch(Exception){}
        }
        void JumpToCodex(){
            if(closed || openingCodex)return;
            int request=++returnRequest;
            try{
                var target=CodexDesktop.Find();
                if(target.Exists){
                    IntPtr prior=GetForegroundWindow();
                    target.BringForward();
                    if(target.Current)return;
                    // A restore request goes through the target's message
                    // queue. Give it time to unminimize without blocking WPF.
                    // A newer click or another foreground app cancels a retry.
                    var retry=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(105)};
                    int tries=0;
                    retry.Tick+=delegate{
                        IntPtr now=GetForegroundWindow();
                        if(closed || request!=returnRequest || !target.Exists || target.Current ||
                            (now!=IntPtr.Zero && now!=prior && now!=target.Window)){
                            retry.Stop();return;
                        }
                        if(++tries>2){
                            retry.Stop();motion.Say("请点任务栏里的 Codex",2.4);return;
                        }
                        if(target.BringForward() && target.Current)retry.Stop();
                    };
                    retry.Start();
                    return;
                }
                // Only an explicit click can ask Windows to reopen the app.
                openingCodex=true;
                ThreadPool.QueueUserWorkItem(delegate{
                    bool sent=false;
                    try{sent=CodexDesktop.OpenRegistered();}catch(Exception){}
                    if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(delegate{
                        openingCodex=false;
                        if(!sent && !closed)motion.Say("未能打开 Codex",2.5);
                    }));
                });
            }catch(Exception){openingCodex=false;motion.Say("未能切回 Codex",2.5);}
        }
        bool FullScreen(){
            var fg=GetForegroundWindow();
            if(fg==IntPtr.Zero || fg==handle || fg==GetShellWindow() || IsIconic(fg))return false;
            var name=new System.Text.StringBuilder(80);
            GetClassName(fg,name,name.Capacity);
            switch(name.ToString()){
                case "Progman":case "WorkerW":case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":return false;
            }
            Bounds rect;
            NativePoint origin=new NativePoint();
            if(!GetClientRect(fg,out rect)||!ClientToScreen(fg,ref origin))return false;
            var mon=Forms.Screen.FromHandle(fg);
            var b=mon.Bounds;
            return mon.DeviceName==Forms.Screen.FromHandle(handle).DeviceName &&
                   origin.X<=b.Left+1 && origin.Y<=b.Top+1 &&
                   origin.X+rect.Right>=b.Right-1 && origin.Y+rect.Bottom>=b.Bottom-1;
        }
        bool Resting(double now){
            if(now>=nextQuietCheck || gesture.Active){
                nextQuietCheck=now+.42;
                bool hide=link.QuietFull && !gesture.Active && !motion.Ribbon.Pressed && !motion.MenuOpen && FullScreen();
                if(hide!=quiet){
                    quiet=tasks.IsMuted=hide;
                    if(hide){
                        if(onRoute)StopWalk();
                        if(followingDisplay)CompositionTarget.Rendering-=OnDisplay;
                        followingDisplay=false;
                    }
                    IsHitTestVisible=!quiet;
                    Opacity=quiet?0:1;
                    timer.Interval=quiet?backgroundCadence:slow;
                }
            }
            if(!quiet)return false;
            lastFrame=now;
            tasks.Step(now);
            return true;
        }

        public Companion()
        {
            Title = "白龙助手 · 小霜";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Topmost = true;
            Cursor = Cursors.Hand;
            tasks=new WorkDirector(motion);
            tasks.OnNotice=Notice;
            CodexRegistration config=null;
            try{config=CodexRegistration.ForUser();}catch(Exception){}
            link=new WorkLink(tasks,Dispatcher,Receive,config);
            ReadSettings();
            Width = Motion.Width * ScaleFor(size);
            Height = Motion.Height * ScaleFor(size);
            Rect work = SystemParameters.WorkArea;
            Left = work.Right-Width-18; Top = work.Bottom-Height-12;
            art = new DragonSurface(motion);
            Content = art;
            SourceInitialized += Ready;
            Loaded += Open;
            Closed += OnClosedWindow;
            MouseLeftButtonDown += Down;
            MouseLeftButtonUp += Up;
            MouseMove += Move;
            LostMouseCapture += delegate { motion.Ribbon.Cancel();if (gesture.Active) End(true); };
            MouseRightButtonDown += delegate { if (!gesture.Active) StopWalk(); };
            MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) {
                e.Handled = true;
                if (!gesture.Active) OpenMenu();
            };
            timer.Interval = slow;
            timer.Tick += delegate {
                // The watchdog should not insert extra animation ticks in
                // the middle of a normal display refresh interval.
                if(!followingDisplay || clock.Elapsed.TotalSeconds-lastFrame>.085)Tick();
            };
        }

        void Ready(object sender, EventArgs args)
        {
            handle = new WindowInteropHelper(this).Handle;
            source = HwndSource.FromHwnd(handle);
            source.AddHook(WindowMessage);
        }

        IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message==0x0201 || message==0x0203)
            {
                // The message holds the press location even if the cursor has already
                // moved on by the time the dispatcher processes a rapid drag.
                Bounds b;
                if (GetWindowRect(hwnd,out b))
                    buttonOrigin=new Point(b.Left+(short)((long)lParam&0xffff),b.Top+(short)(((long)lParam>>16)&0xffff));
            }
            // Permit normal mouse activation for the explicit return button.
            // Petting or dragging must not disturb typing in the foreground app.
            if (message == 0x0021 && (((long)lParam >> 16) & 0xffff) == 0x0201)
            {
                if(ready && art.IsLoaded && motion.Ribbon.IsVisible){
                    uint cursor=GetMessagePos();
                    Point local=art.PointFromScreen(new Point((short)(cursor&0xffff),(short)(cursor>>16)));
                    Point spot=WorkBanner.ToStage(local,art.ActualWidth,art.ActualHeight);
                    if(motion.Ribbon.Hit(spot.X,spot.Y))return IntPtr.Zero;
                }
                handled=true;
                return new IntPtr(3);
            }
            if (ready && (message == 0x007E || message == 0x001A || message == 0x02E0))
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate {
                    if (!closed && !gesture.Active) { StopWalk(); Fit(); Park(); }
                }));
            return IntPtr.Zero;
        }

        void Open(object sender, RoutedEventArgs e)
        {
            ready = true;
            if (saved.HasValue) {
                var target=saved.Value;
                Bounds box;
                if ((oldCanvas || oldScale) && GetWindowRect(handle,out box)) {
                    var dpi=source.CompositionTarget.TransformToDevice;
                    double prior=oldCanvas ? new double[]{.48,.68,.98}[previousSize] : Sizes[previousSize+1];
                    double priorWidth=(oldCanvas ? 320 : Motion.Width)*prior*dpi.M11;
                    double priorHeight=Motion.Height*prior*dpi.M22;
                    double baseHeight=ScaleFor(previousSize+1)*Motion.Height*dpi.M22;
                    // In 5.0, pre-5.0 coordinates were read as bottom-centre.
                    // Match that location before anchoring the new miniature.
                    double previousGround=oldCanvas ? priorHeight-(1-Ground)*baseHeight : Ground*baseHeight;
                    target.X+=(int)Math.Round(((oldCanvas ? priorWidth : ScaleFor(previousSize+1)*Motion.Width*dpi.M11)-box.Right+box.Left)*.5);
                    target.Y+=(int)Math.Round(previousGround-Ground*(box.Bottom-box.Top));
                }
                Place(target.X,target.Y);
            }
            else Home();
            Fit(); Park();
            preferred=strollRandom.Next(2)==0?1:-1;
            nextWalk=clock.Elapsed.TotalSeconds+9+3*strollRandom.NextDouble();
            SetupTray();
            link.Refresh(clock.Elapsed.TotalSeconds,false);
            Puppet.Load();
            if (talk) motion.Say("你好，我是小霜", 2.6);
            timer.Start(); Tick();
        }

        void SetupTray()
        {
            try
            {
                icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                if (icon == null) return;
                tray = new Forms.NotifyIcon { Icon = icon, Text = "白龙助手 · 小霜  |  双击回到右下角" };
                var shortcuts = new Forms.ContextMenuStrip();
                shortcuts.Items.Add("Codex 联动",null,delegate{OpenLink();});
                var play=shortcuts.Items.Add("演示小龙协作",null,delegate{ToggleDemo();});
                shortcuts.Opening+=delegate{
                    play.Text=tasks.Previewing?"结束演示":"演示小龙协作";
                    play.Enabled=tasks.Previewing||!tasks.HasWork;
                };
                tray.BalloonTipClicked+=delegate{JumpToCodex();};
                shortcuts.Items.Add(new Forms.ToolStripSeparator());
                shortcuts.Items.Add("回到右下角", null, delegate { ReturnHome(); });
                shortcuts.Items.Add("退出白龙助手", null, delegate { Close(); });
                tray.ContextMenuStrip=shortcuts;
                tray.MouseDoubleClick += delegate(object s, Forms.MouseEventArgs e) { if (e.Button==Forms.MouseButtons.Left) ReturnHome(); };
                tray.Visible=true;
            }
            catch (Exception ex) { Trace.WriteLine(ex.Message); }
        }

        void OnClosedWindow(object sender, EventArgs e)
        {
            closed=true; ready=false;
            link.Dispose();
            timer.Stop();
            if(followingDisplay) CompositionTarget.Rendering-=OnDisplay;
            if (tray!=null) {
                tray.Visible = false;
                if (tray.ContextMenuStrip!=null) tray.ContextMenuStrip.Dispose();
                tray.Dispose();
            }
            if (icon!=null) icon.Dispose();
        }

        void OpenMenu()
        {
            if (menu!=null && menu.IsOpen) return;
            StopWalk();
            Activate();
            motion.MenuOpen=true;
            menu = PetMenu.Create(size,Topmost,talk,motion.EnableIdle,autoWalk,ResizePet,
                delegate { Topmost = !Topmost; Save(); },
                delegate { talk = !talk; motion.Message = null; if (talk) motion.Say("我在听哦",1.6); Save(); },
                delegate { motion.EnableIdle=!motion.EnableIdle; Save(); },
                delegate {
                    autoWalk=!autoWalk;
                    if(!autoWalk)Park();
                    nextWalk=clock.Elapsed.TotalSeconds+9+strollRandom.NextDouble()*3;
                    Save();
                },
                delegate { motion.MenuOpen=false; motion.PlayNext(); Tick(); },
                delegate { motion.MenuOpen=false; motion.PlayNext(10); Tick(); },
                delegate { motion.MenuOpen=false; motion.StartSpin(); Tick(); },
                delegate { motion.MenuOpen=false; requested=true; Tick(); },
                delegate { Dispatcher.BeginInvoke(new Action(OpenLink)); },
                delegate { Dispatcher.BeginInvoke(new Action(ToggleDemo)); },
                ReturnHome, delegate { Dispatcher.BeginInvoke(new Action(Close)); },
                tasks.Previewing, !tasks.HasWork);
            menu.Closed+=delegate { motion.MenuOpen=false; };
            menu.PlacementTarget=art;
            menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.IsOpen=true;
        }

        void ResizePet(int i)
        {
            Bounds old;
            if (i==size || i<0 || i>=Sizes.Length || !GetWindowRect(handle,out old)) return;
            size=i;
            Width = Motion.Width * ScaleFor(size);
            Height = Motion.Height * ScaleFor(size);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate {
                Bounds current;
                if (closed || !GetWindowRect(handle,out current)) return;
                Place((old.Left+old.Right-current.Right+current.Left)/2,
                    old.Top+(int)Math.Round(Ground*(old.Bottom-old.Top-current.Bottom+current.Top)));
                Fit(); Park(); Save();
            }));
        }

        void Place(int x, int y)
        {
            const uint noSizeNoZNoActivate=0x0001|0x0004|0x0010;
            SetWindowPos(handle,IntPtr.Zero,x,y,0,0,noSizeNoZNoActivate);
        }

        void Home()
        {
            Bounds r;
            if (!GetWindowRect(handle,out r)) return;
            var work = Forms.Screen.PrimaryScreen.WorkingArea;
            Place(work.Right-(r.Right-r.Left)-16,work.Bottom-(r.Bottom-r.Top)-8);
        }

        internal void ReturnHome()
        {
            if (!ready || closed) return;
            if (!IsVisible) Show();
            if (WindowState!=WindowState.Normal) WindowState=WindowState.Normal;
            StopWalk(); Home(); Fit(); Park(); Save();
            if (!Topmost) Activate();
            if (talk) motion.Say("在这里！",1.7);
        }

        void Fit()
        {
            Bounds r;
            if (!GetWindowRect(handle,out r)) return;
            int w=r.Right-r.Left, h=r.Bottom-r.Top;
            var work=Forms.Screen.FromRectangle(new System.Drawing.Rectangle(r.Left,r.Top,w,h)).WorkingArea;
            int x=Math.Max(work.Left, Math.Min(r.Left,work.Right-w));
            int y=Math.Max(work.Top, Math.Min(r.Top,work.Bottom-h));
            if (x!=r.Left || y!=r.Top) Place(x,y);
        }

        void Park()
        {
            Bounds r;
            if(GetWindowRect(handle,out r)) { parkX=r.Left; parkY=r.Top; }
        }

        void StopWalk()
        {
            requested=false;
            motion.CancelPendingTap();
            motion.Walk.Cancel();
            motion.Walk.PixelCorrection=0;
            onRoute=false;
            nextWalk=Math.Max(nextWalk,clock.Elapsed.TotalSeconds+12);
        }

        void UpdateWalk(double now,Point pointer)
        {
            WalkCycle gait=motion.Walk;
            if(onRoute) {
                int x=walkStart+(int)Math.Round(gait.X*walkScale);
                if(x!=walkLast) { Place(x,walkTop); walkLast=x; }
                // Window positions are integral device pixels. Retain the
                // fraction on the drawing surface for smooth low-speed starts.
                gait.PixelCorrection=gait.X-(x-walkStart)/walkScale;
                if(!gait.Active) {
                    onRoute=false;
                    gait.PixelCorrection=0;
                    nextWalk=now+48+strollRandom.NextDouble()*40;
                }
                return;
            }
            if(motion.MenuOpen || gesture.Active || motion.Spinning || gait.Blend>0 || WindowState!=WindowState.Normal)return;
            if(!requested && (!autoWalk || now<nextWalk || !motion.MayStroll))return;
            Bounds r;
            if(!GetWindowRect(handle,out r))return;
            int w=r.Right-r.Left, h=r.Bottom-r.Top;
            var work=Forms.Screen.FromRectangle(new System.Drawing.Rectangle(r.Left,r.Top,w,h)).WorkingArea;
            int dest=WalkCycle.Destination(r.Left,parkX,w,work.Left,work.Right,preferred,strollRandom.NextDouble());
            // Do not walk through a stationary cursor at the start of an automatic visit.
            if(!requested && pointer.Y>=r.Top && pointer.Y<=r.Bottom &&
               pointer.X>=Math.Min(r.Left,dest)-6 && pointer.X<=Math.Max(r.Left,dest)+w+6) {
                nextWalk=now+3;
                return;
            }
            bool roundTrip=requested || strollRandom.NextDouble()<.57;
            requested=false;
            nextWalk=now+12;
            if(dest==r.Left || w<=0)return;
            walkScale=w/Motion.Width;
            if(!motion.StartWalk((dest-r.Left)/walkScale,roundTrip))return;
            walkStart=walkLast=r.Left; walkTop=r.Top;
            preferred=-Math.Sign(dest-r.Left);
            onRoute=true;
        }

        void ReadSettings()
        {
            try
            {
                if (!File.Exists(PrefsFile)) return;
                string[] p = File.ReadAllLines(PrefsFile);
                int x,y,i;
                if (p.Length<5 || !int.TryParse(p[0],out x) || !int.TryParse(p[1],out y) ||
                    !int.TryParse(p[2],out i) || i<0 || i>=Sizes.Length || Math.Abs((long)x)>500000 || Math.Abs((long)y)>500000) return;
                oldScale=p.Length>=8 && p[7]=="ivory";
                oldCanvas=p.Length<8 || (!oldScale && p[7]!="arc");
                if((oldCanvas || oldScale) && i>=3)return;
                previousSize=i;
                saved = new System.Drawing.Point(x,y);
                size=(oldScale || oldCanvas) && i>0 ? i+1 : i;
                Topmost=p[3]!="0"; talk=p[4]!="0";
                motion.EnableIdle=p.Length<6 || p[5]!="0";
                autoWalk=p.Length<7?motion.EnableIdle:p[6]!="0";
                link.Load(p);
            }
            catch (IOException) {} catch (UnauthorizedAccessException) {}
        }

        void Save()
        {
            Bounds r;
            if (!ready || !GetWindowRect(handle,out r) || WindowState!=WindowState.Normal) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PrefsFile));
                File.WriteAllLines(PrefsFile,link.Store(new string[] { parkX.ToString(), parkY.ToString(), size.ToString(), Topmost?"1":"0", talk?"1":"0",motion.EnableIdle?"1":"0",autoWalk?"1":"0","arc" }));
            }
            catch (IOException) {} catch (UnauthorizedAccessException) {}
        }

        bool Pointer(out Point screen)
        {
            NativePoint p;
            bool ok=GetCursorPos(out p);
            screen = new Point(p.X,p.Y);
            return ok;
        }

        void Down(object sender, MouseButtonEventArgs e)
        {
            uint pos=GetMessagePos();
            Point p=buttonOrigin ?? new Point((short)(pos&0xffff),(short)(pos>>16));
            buttonOrigin=null;
            if (gesture.Active || motion.Ribbon.Pressed || !GetWindowRect(handle,out startWindow)) return;
            Point spot=WorkBanner.ToStage(art.PointFromScreen(p),art.ActualWidth,art.ActualHeight);
            if(motion.Ribbon.Press(spot)){
                motion.CancelPendingTap();
                e.Handled=true;
                if(!CaptureMouse())motion.Ribbon.Cancel();
                art.InvalidateVisual();
                return;
            }
            string child=motion.Flight.Hit(spot.X,spot.Y);
            if(child!=null && tasks.Inspect(child,clock.Elapsed.TotalSeconds)){
                motion.CancelPendingTap();
                motion.Message=null;
                e.Handled=true;Tick();return;
            }
            if (!CaptureMouse()) return;
            StopWalk();
            doubleTap=e.ClickCount==2;
            pressTime=clock.Elapsed.TotalSeconds;
            e.Handled = true;
            Matrix scale = source.CompositionTarget.TransformToDevice;
            gesture.Start(p,Math.Max(4,SystemParameters.MinimumHorizontalDragDistance*scale.M11),
                            Math.Max(4,SystemParameters.MinimumVerticalDragDistance*scale.M22));
            motion.Pressed = true; lastX = p.X; lastMove=clock.Elapsed.TotalSeconds;
            lastWindowX=startWindow.Left; lastWindowY=startWindow.Top;
            dragTilt = 0;
            Tick();
        }

        void Move(object sender, MouseEventArgs e)
        {
            if (gesture.Active) MoveToPointer();
        }

        void MoveToPointer()
        {
            Point p;
            if (!Pointer(out p)) return;
            Vector d=gesture.Update(p);
            if (!gesture.Moved) return;
            if (!motion.Held) { motion.PickUp(); Cursor=Cursors.SizeAll; }
            if (p.X!=lastX)
            {
                dragTilt=Math.Max(-6,Math.Min(6,(p.X-lastX)*.5));
                lastMove=clock.Elapsed.TotalSeconds;
                lastX=p.X;
            }
            int x=startWindow.Left+(int)d.X, y=startWindow.Top+(int)d.Y;
            if (x!=lastWindowX || y!=lastWindowY) {
                Place(x,y); lastWindowX=x; lastWindowY=y;
            }
        }

        void Up(object sender, MouseButtonEventArgs e)
        {
            if(motion.Ribbon.Pressed){
                e.Handled=true;
                Point spot=WorkBanner.ToStage(e.GetPosition(art),art.ActualWidth,art.ActualHeight);
                bool open=motion.Ribbon.Release(spot);
                if(IsMouseCaptured)ReleaseMouseCapture();
                art.InvalidateVisual();
                if(open)JumpToCodex();
                return;
            }
            if (!gesture.Active) return;
            e.Handled=true;
            MoveToPointer();
            End(false);
        }

        void End(bool cancel)
        {
            bool moved=gesture.Moved;
            bool tap=gesture.Finish(cancel);
            if (IsMouseCaptured) ReleaseMouseCapture();
            Cursor=Cursors.Hand;
            motion.Drop();
            if (!ready || closed) return;
            if (moved) { Fit(); Park(); Save(); }
            else if (tap) {
                if (doubleTap) motion.StartSpin();
                else motion.QueueTap(talk,pressTime+.001*Forms.SystemInformation.DoubleClickTime-motion.Time);
            }
            Tick();
        }

        void OnDisplay(object sender,EventArgs e)
        {
            var t=((RenderingEventArgs)e).RenderingTime;
            double budget=(motion.Spinning || motion.Walk.Active || motion.Walk.Blend>0 || motion.Job.Busy || motion.Flight.VisibleCount>0)?5.8:10.5;
            if(lastDisplay==t || (t>lastDisplay && (t-lastDisplay).TotalMilliseconds<budget))return;
            lastDisplay=t;Tick(true);
        }
        void Tick(bool fromDisplay=false)
        {
            if (!ready || closed || !art.IsLoaded) return;
            double now=clock.Elapsed.TotalSeconds;
            if(Resting(now))return;
            Point p;
            if (!Pointer(out p)) return;
            // Only check the pressed mouse button during a live gesture. A non-activated
            // window may stop getting WM_MOUSEMOVE outside its bounds on a fast drag.
            if (gesture.Active) {
                MoveToPointer();
                if (GetAsyncKeyState(Forms.SystemInformation.MouseButtonsSwapped?2:1)>=0) {
                    End(false);
                    return;
                }
            }
            Point local=art.PointFromScreen(p);
            double sx=art.ActualWidth/Motion.Width, sy=art.ActualHeight/Motion.Height;
            if (sx<=0 || sy<=0) return;
            double dt=now-lastFrame; lastFrame=now;
            if (now-lastMove>.055) dragTilt*=Math.Exp(-16*dt);
            Point spot=WorkBanner.ToStage(local,art.ActualWidth,art.ActualHeight);
            motion.Ribbon.Hover=motion.Ribbon.Hit(spot.X,spot.Y);
            bool hint=motion.Ribbon.Hover && !motion.Ribbon.Pressed && !gesture.Active;
            if(hint!=(art.ToolTip!=null))art.ToolTip=hint?"回到 Codex":null;
            motion.Flight.GazeAt(spot.X,spot.Y);
            bool active=tasks.Step(now);
            active|=motion.Advance(now,local.X/sx-Motion.EyeX,local.Y/sy-Motion.EyeY,dragTilt);
            UpdateWalk(now,p);
            active|=motion.Walk.Active;
            if (!fromDisplay || cadence.Repaint(active,lastDisplay.TotalSeconds))
                art.InvalidateVisual();
            active|=motion.Limbs.Intensity>.05;
            // Match the display clock during motion. Keep a watchdog for
            // hidden windows and allow the compositor to sleep when idle.
            if(active!=followingDisplay){
                followingDisplay=active;
                if(active) {
                    timer.Interval=TimeSpan.FromMilliseconds(180);
                    CompositionTarget.Rendering+=OnDisplay;
                } else {
                    CompositionTarget.Rendering-=OnDisplay;
                    timer.Interval=slow;
                }
            }
        }
    }
}
