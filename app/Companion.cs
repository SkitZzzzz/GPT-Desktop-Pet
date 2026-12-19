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
        [STAThread]
        static void Main()
        {
            bool first;
            using (Mutex guard = new Mutex(true, @"Local\Frostwing.WhiteDragon.41D7", out first))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Frostwing.Restore.41D7"))
            {
                if (!first) { show.Set(); return; }
                // A small transparent sprite does not need a full Direct3D device.
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var main = new Companion();
                var registration = ThreadPool.RegisterWaitForSingleObject(show, delegate {
                    if (!main.Dispatcher.HasShutdownStarted)
                        main.Dispatcher.BeginInvoke(new Action(main.ReturnHome));
                }, null, -1, false);
                try { app.Run(main); }
                finally { registration.Unregister(null); guard.ReleaseMutex(); }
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
            LostMouseCapture += delegate { if (gesture.Active) End(true); };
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
            // Interacting with the pet should not interrupt typing in the active program.
            if (message == 0x0021 && (((long)lParam >> 16) & 0xffff) == 0x0201)
            {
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
                ReturnHome, delegate { Dispatcher.BeginInvoke(new Action(Close)); });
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
                File.WriteAllLines(PrefsFile,new string[] { parkX.ToString(), parkY.ToString(), size.ToString(), Topmost?"1":"0", talk?"1":"0",motion.EnableIdle?"1":"0",autoWalk?"1":"0","arc" });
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
            if (gesture.Active || !GetWindowRect(handle,out startWindow)) return;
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
            double budget=(motion.Spinning || motion.Walk.Active || motion.Walk.Blend>0)?5.8:10.5;
            if(lastDisplay==t || (t>lastDisplay && (t-lastDisplay).TotalMilliseconds<budget))return;
            lastDisplay=t;Tick(true);
        }
        void Tick(bool fromDisplay=false)
        {
            if (!ready || closed || !art.IsLoaded) return;
            double now=clock.Elapsed.TotalSeconds;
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
            bool active=motion.Advance(now,local.X/sx-Motion.EyeX,local.Y/sy-Motion.EyeY,dragTilt);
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
