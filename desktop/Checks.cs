using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DittoDesktop
{
    static class Checks
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);

#if TEST
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,int command);
        static bool Above(IntPtr top,IntPtr bottom)
        {
            for(IntPtr h=GetWindow(bottom,3);h!=IntPtr.Zero;h=GetWindow(h,3))
                if(h==top) return true;
            return false;
        }
#endif
        static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
#if TEST
            Console.WriteLine("OK   " + name);
#endif
        }

        internal static int Run()
        {
            try
            {
                Options prefs = new Options();
                Check(prefs.Style==2 && prefs.Sculpted,"matte sticker mode by default");
#if TEST
                Studio.Proof();
#endif
                Motion m = new Motion(prefs);
                Rectangle screen = new Rectangle(0, 0, 1280, 720);
                Point pt = new Point(600, 390);
#if TEST
                Options stored=new Options { FollowDistance=50, DotSize=14, HideCursor=true, ShowPin=false };
                string settings=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
                try
                {
                    Check(!stored.HideInCapture,"pet is included in captures by default");
                    Check(!stored.AutoCheck,"no background network checks by default");
                    stored.FormIndex=10;
                    stored.Damping=2; stored.IdleRate=0; stored.Activity=2; stored.PlayRate=0; stored.SleepMs=30000;
                    stored.AutoCheck=true;
                    stored.HideInCapture=true;
                    stored.Save(settings);
                    Options loaded=new Options();
                    loaded.Load(settings);
                    Check(loaded.Damping==2 && loaded.IdleRate==0 && loaded.Activity==2 && loaded.PlayRate==0 && loaded.SleepMs==30000,"motion preferences survive restart");
                    Check(loaded.FormIndex==10,"shell form survives restart");
                    Check(loaded.AutoCheck,"automatic update preference survives restart");
                    Check(loaded.HideInCapture,"restart restores capture exclusion");
                    Check(loaded.FollowDistance==50 && loaded.DotSize==14 && loaded.HideCursor && !loaded.ShowPin,"restart restores distance, dot, size and border");
                }
                finally { System.IO.File.Delete(settings); }
                Motion corner=new Motion(new Options());
                corner.Tick(new Point(1274,5),screen,1,0);
                Check(corner.Center.X<1250 && corner.Center.Y>=31,"upper right corner switches to lower left");
                Motion spacing=new Motion(stored);
                spacing.Tick(pt,screen,1,0);
                Check(spacing.Center.X-pt.X==35 && pt.Y-spacing.Center.Y==35,"selected long distance");
                stored.FollowDistance=16;
                for(int t=16;t<640;t+=16) spacing.Tick(pt,screen,1,t);
                Check(spacing.Center.X-pt.X==18 && pt.Y-spacing.Center.Y==18,"distance changes without pointer movement");
#endif
#if TEST
                using(Rig bubbleRig=new Rig())
                using(Bitmap canvas=new Bitmap(512,512))
                using(Graphics graphics=Graphics.FromImage(canvas))
                {
                    graphics.TranslateTransform(256,256);
                    Motion middle=new Motion(new Options());
                    middle.Tick(pt,screen,1,0);
                    middle.Input(16,0,pt,1,1);
                    foreach(int elapsedMs in new[]{0,24,28,30,31,32,33,34,35,36,37,38,39,40,41,42,50,740,1430,1440,1445,1450,1455,1479})
                    {
                        middle.Tick(pt,screen,1,elapsedMs+1);
                        foreach(int size in new[]{26,36,54,96,128})
                        {
                            bubbleRig.Sticker=size!=36;
                            bubbleRig.Draw(graphics,middle,size,true);
                        }
                    }
                    Check(true,"bubble entry and exit across DPI and sizes");
                }
#endif
                PreviewGuard guard=new PreviewGuard();
                Rectangle monitor=new Rectangle(0,0,2560,1600), desktop=new Rectangle(0,0,2560,1528);
                Check(SpriteLayer.CoversMonitor("Game",monitor,monitor),"borderless game covers display");
                Check(!SpriteLayer.CoversMonitor("Maximized",desktop,monitor),"maximize keeps companion");
                Check(!SpriteLayer.CoversMonitor("WorkerW",monitor,monitor) &&
                    !SpriteLayer.CoversMonitor("Progman",monitor,monitor),"desktop stays interactive");
                Rectangle secondary=new Rectangle(-1920,-120,1920,1080);
                Check(SpriteLayer.CoversMonitor("Game",secondary,secondary),"fullscreen on secondary display");
                Point icon=new Point(1512,1564);
                Check(!guard.Update(monitor,desktop,icon,1.5,0),"quick crossing keeps dot");
                Check(guard.Update(monitor,desktop,icon,1.5,450),"taskbar dwell restores system pointer");
                Check(guard.Update(monitor,desktop,new Point(1512,1400),1.5,480),"system pointer inside preview");
                Check(!guard.Update(monitor,desktop,new Point(1512,1100),1.5,500),"leave preview restores dot");
                Check(!guard.Update(monitor,desktop,new Point(1512,1400),1.5,600),"ordinary popup region keeps dot");
                Check(SpriteLayer.IsStartHost("StartMenuExperienceHost") && SpriteLayer.IsStartHost("SearchHost"),"Start and Search use system cursor");
                Check(!SpriteLayer.IsStartHost("TextInputHost") && !SpriteLayer.IsStartHost("explorer"),"IME and desktop keep dot");
                Check(Updates.InstallArguments(123,@"D:\测试 目录")==@"/S /UPDATE=123 /D=D:\测试 目录",
                    "silent upgrade keeps path with spaces and waits for parent");
                var latest=Updates.Parse("{\"tag_name\":\"v1.0.10\",\"assets\":[]}");
                Check(latest.Version > new Version(1,0,9),"numeric update version comparison");
                Check(Updates.Parse("{\"tag_name\":\"v"+Updates.Current+"\",\"assets\":[]}").Version==Updates.Current,
                    "current release is not an upgrade");
                bool rejected=false;
                try { latest.Verify(new System.IO.MemoryStream()); }
                catch(System.IO.InvalidDataException) { rejected=true; }
                Check(rejected,"missing installer digest blocks launch");
                var sampleRelease=Updates.Parse("{\"tag_name\":\"v1.2.3\",\"assets\":[{\"name\":\"DittoCursor-1.2.3-Setup.exe\","+
                    "\"digest\":\"sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855\"}]}");
                sampleRelease.Verify(new System.IO.MemoryStream());
                rejected=false;
                try { sampleRelease.Verify(new System.IO.MemoryStream(new byte[] {1})); }
                catch(System.IO.InvalidDataException) { rejected=true; }
                Check(rejected,"modified installer fails digest verification");
                foreach(int interval in new[]{8,16,32})
                {
                    Motion toy=new Motion(new Options {FollowDistance=36});
                    Point aim=new Point(600,400);
                    for(int t=0;t<800;t+=interval) toy.Tick(aim,screen,1,t);
                    Point seat=toy.Center;
                    double drift=0, pace=0, headMin=2, headMax=-2, pawPeak=0;
                    for(int t=800;t<2400;t+=interval)
                    {
                        double a=(t-800)*Math.PI/800;
                        Point q=new Point(seat.X+(int)Math.Round(36*Math.Cos(a)),seat.Y+(int)Math.Round(36*Math.Sin(a)));
                        toy.Tick(q,screen,1,t);
                        drift=Math.Max(drift,Math.Abs(toy.Center.X-seat.X)+Math.Abs(toy.Center.Y-seat.Y));
                        pace=Math.Max(pace,toy.Walk);
                        pawPeak=Math.Max(pawPeak,toy.Swat);
                        headMin=Math.Min(headMin,toy.HeadYaw); headMax=Math.Max(headMax,toy.HeadYaw);
                    }
                    Check(drift<=2 && pace<.05,"hold feet during a close orbit at "+interval+"ms");
                    Check(pawPeak>.90,"reach for moving dot at "+interval+"ms");
                    Check(headMax-headMin>.8,"track toy with head at "+interval+"ms");
                    for(int t=2400;t<3200;t+=interval)
                        toy.Tick(new Point(seat.X+36+(t-2400)/4,seat.Y),screen,1,t);
                    Check(toy.Center.X>seat.X+145 && toy.Walk>.8,"resume pursuit when toy escapes");
                }
                foreach(int interval in new[]{8,16,32})
                {
                    var arrival=new Motion(new Options{Speed=0,FollowDistance=36});
                    for(int t=0;t<800;t+=interval) arrival.Tick(pt,screen,1,t);
                    Point targetDot=new Point(930,400);
                    for(int t=800;t<1152;t+=interval) arrival.Tick(targetDot,screen,1,t);
                    Point landing=new Point(targetDot.X-36,targetDot.Y-4);
                    double drift=0, glanceRange=0;
                    for(int t=1152;t<2544;t+=interval)
                    {
                        double angle=(t-1152)*Math.PI/690;
                        Point close=new Point(landing.X+(int)Math.Round(35*Math.Cos(angle)),
                            landing.Y+(int)Math.Round(35*Math.Sin(angle)));
                        arrival.Tick(close,screen,1,t);
                        if(t>1400)
                        {
                            drift=Math.Max(drift,Math.Abs(arrival.Center.X-landing.X)+Math.Abs(arrival.Center.Y-landing.Y));
                            glanceRange=Math.Max(glanceRange,Math.Abs(arrival.LookX));
                        }
                    }
                    Check(drift<=4 && glanceRange>.6 && arrival.Walk<.05,"play immediately after landing, "+interval+"ms");
                }
                foreach(int interval in new[]{8,16,32})
                {
                    int previousGap=int.MaxValue;
                    for(int mode=0;mode<3;mode++)
                    {
                        var follow=new Motion(new Options{Speed=mode,FollowDistance=36});
                        for(int t=0;t<=960;t+=interval) follow.Tick(new Point(300+t/2,400),screen,1,t);
                        int gap=780-follow.Center.X;
                        Check(gap<previousGap && gap<120 && gap>=(mode==0 ? 85 : mode==1 ? 70 : 58),
                            "distinct chase lag "+mode+" at "+interval+"ms");
                        previousGap=gap;
                        for(int t=960+interval;t<=1536;t+=interval)
                        {
                            follow.Tick(new Point(780,400),screen,1,t);
                            if(follow.Center.X>745) throw new InvalidOperationException("overshoot on stop");
                        }
                        Check(Math.Abs(follow.Center.X-744)<=1,"restored follow distance after braking");
                    }
                }
                foreach(int interval in new[]{8,16,32})
                {
                    var sprint=new Motion(new Options{Speed=0,FollowDistance=36});
                    int tick=0;
                    for(;tick<800;tick+=interval)
                        sprint.Tick(new Point(200+tick*7/10,400),screen,1,tick);
                    Point catchPoint=sprint.Center;
                    int maxDrift=0;
                    for(int t=0;t<1350;t+=interval)
                    {
                        double a=t*Math.PI/650;
                        Point q=new Point(catchPoint.X+(int)Math.Round(36*Math.Cos(a)),catchPoint.Y+(int)Math.Round(36*Math.Sin(a)));
                        sprint.Tick(q,screen,1,tick+t);
                        maxDrift=Math.Max(maxDrift,Math.Abs(sprint.Center.X-catchPoint.X)+Math.Abs(sprint.Center.Y-catchPoint.Y));
                    }
                    Check(maxDrift<=6 && sprint.Walk<.05,"cursor turns back to moving pet without pause, "+interval+"ms");
                }
                foreach(int interval in new[]{8,16,32})
                {
                    var start=new Motion(new Options{Speed=0,FollowDistance=36,FormIndex=4});
                    double gather=0, brake=0, falseReach=0;
                    for(int t=-960;t<=1280;t+=interval)
                    {
                        start.Tick(new Point(400+Math.Max(0,Math.Min(t,640))/2,400),screen,1,t+960);
                        if(t<320) gather=Math.Max(gather,start.Gather);
                        if(t>640) brake=Math.Max(brake,start.Brake);
                        falseReach=Math.Max(falseReach,start.Prepare);
                    }
                    Check(gather>.7 && brake>.5 && start.Brake<.01 && falseReach<.01,"gather, run past and brake "+interval);
                    var click=new Motion(new Options{Speed=0,FollowDistance=36});
                    var reverse=new Motion(new Options{Speed=0,FollowDistance=36});
                    int startX=0, forward=0, lastX=0;
                    double peak=0, swat=0;
                    for(int t=-960;t<=768;t+=interval)
                    {
                        var mouse=new Point(800+Math.Min(t,0)/2,400);
                        if(t==interval) click.Input(1,0,mouse,960+t,1);
                        if(t>=48 && click.Down) click.Input(2,0,mouse,960+t,1);
                        click.Tick(mouse,screen,1,t+960);
                        reverse.Tick(new Point(800-Math.Abs(t)/4,400),screen,1,t+960);
                        if(t==0) startX=reverse.Center.X;
                        if(t>0)
                        {
                            peak=Math.Max(peak,(click.Center.X-lastX)*1000.0/interval);
                            forward=Math.Max(forward,reverse.Center.X-startX);
                            swat=Math.Max(swat,reverse.Swat);
                        }
                        lastX=click.Center.X;
                    }
                    Check(peak<=625,"click retains pursuit inertia "+interval);
                    Check(forward>=10 && forward<=23 && swat<.001 && reverse.Center.X<700,"brake and reverse without play "+interval);
                }
                foreach(int step in new[]{8,16,32})
                {
                    var resumeTap=new Motion(new Options{Speed=0,FollowDistance=36,FormIndex=4});
                    var creep=new Motion(new Options{Speed=0,FollowDistance=36,FormIndex=4});
                    int footSlide=0, stops=0;
                    for(int t=-960;t<=6048;t+=step)
                    {
                        Point at=new Point(800+(t<0 ? t/2 : Math.Max(0,t-64)*350/1000),400);
                        if(t==0 || t==64) resumeTap.Input(t==0 ? 1 : 2,0,at,t+960,1);
                        if(t<=768)
                        {
                            int previous=resumeTap.Center.X;
                            resumeTap.Tick(at,screen,1,t+960);
                            if(t>128 && resumeTap.Walk<.05) footSlide+=Math.Abs(previous-resumeTap.Center.X);
                        }
                        creep.Tick(new Point(800+(t<0 ? t/2 : t*12/1000),400),screen,1,t+960);
                        if(t>=2000 && creep.FootPlant>.95) stops+=step;
                    }
                    Check(footSlide<15,"resume running after a click "+step);
                    Check(stops<450,"steady very slow pointer keeps taking steps "+step);
                }
                Motion jitter=new Motion(new Options {FollowDistance=36});
                for(int t=0;t<800;t+=16) jitter.Tick(pt,screen,1.5,t);
                Point still=jitter.Center;
                for(int t=800;t<1900;t+=16)
                {
                    jitter.Tick(new Point(pt.X+(t/16%2==0 ? 2 : -2),pt.Y),screen,1.5,t);
                    if(jitter.Center!=still || jitter.Swat>.001 || jitter.Walk>.01 || Math.Abs(jitter.LookX)>.01)
                        throw new InvalidOperationException("sensor jitter moved pet");
                }
                Check(true,"high-DPI jitter leaves paws and gaze still");
                Motion tiptoe=new Motion(new Options {FollowDistance=36,Size=36});
                Point dot=new Point(400,350);
                for(int t=0;t<=3200;t+=16)
                {
                    dot.X=400-Math.Max(0,t-800)/40;
                    tiptoe.Tick(dot,screen,1,t);
                }
                Check(dot.Y-tiptoe.Center.Y>=24 && Math.Abs(dot.X-tiptoe.Center.X)<23 &&
                    tiptoe.Walk>.18 && tiptoe.Run<.01,"small steps keep slow dot near front paws");
                for(int t=3216;t<=3808;t+=16) tiptoe.Tick(dot,screen,1,t);
                tiptoe.Input(1,0,dot,3824,1);
                tiptoe.Input(2,0,dot,3904,1);
                for(int t=3904;t<=4208;t+=16) tiptoe.Tick(dot,screen,1,t);
                Check(tiptoe.Animation==Pose.Tap && tiptoe.Swat==0 && Math.Abs(tiptoe.Phase-.48)<.02,
                    "single click keeps the original jump timing without a paw strike");
                for(int t=4224;t<=4608;t+=16) tiptoe.Tick(dot,screen,1,t);
                Check(tiptoe.Animation==Pose.Idle,"settle after click");

                double lastCadence=0;
                foreach(int speed in new[]{25,68,125,220,360,510})
                {
                    var gait=new Motion(new Options());
                    double turns=0;
                    for(int t=0;t<=1800;t+=10)
                    {
                        double old=gait.Beat;
                        gait.Tick(new Point(1120-t*speed/1000,360),screen,1,t);
                        if(t>800) turns+=(gait.Beat-old+2*Math.PI)%(2*Math.PI)/(2*Math.PI);
                    }
                    Check(turns>Math.Max(.8,lastCadence+.08) && turns<4.6,"smoothly increasing stride frequency at "+speed);
                    lastCadence=turns;
                }

                using(var gaitRig=new Rig())
                using(var image=new Bitmap(128,128))
                using(var page=Graphics.FromImage(image))
                {
                    page.TranslateTransform(64,64);
                    for(int species=0;species<Options.Forms.Length;species++)
                    {
                        foreach(bool farAway in new[]{false,true})
                        {
                            var attempt=new Motion(new Options{FormIndex=species,FollowDistance=50});
                            attempt.Tick(dot,screen,1,0);
                            Point seat=attempt.Center;
                            Point target=new Point(seat.X+(farAway ? 48 : 18),seat.Y);
                            double reaction=0;
                            for(int t=32;t<1100;t+=32)
                            {
                                attempt.Tick(target,screen,1,t);
                                if(t<=416) gaitRig.Draw(page,attempt,36,false);
                                reaction=Math.Max(reaction,attempt.Miss);
                            }
                            if(attempt.Center!=seat || attempt.Miss>.01 || (reaction>.9)!=farAway)
                                throw new InvalidOperationException("miss response "+species+" far="+farAway+" peak="+reaction);
                        }
                        Check(true,"high five distinguishes hit and miss, form "+species);
                        var miss=new Motion(new Options{FormIndex=species});
                        miss.Tick(dot,screen,1,0);
                        miss.Miss=1; miss.PawSide=1;
                        page.Clear(Color.Transparent);
                        gaitRig.Draw(page,miss,72,false);
                        int dry=image.GetPixel(32,34).ToArgb();
                        page.Clear(Color.Transparent);
                        gaitRig.Draw(page,miss,72,true);
                        Check((image.GetPixel(32,34).ToArgb()!=dry)==(species==10),"sweat only on shell, form "+species);
                    }
                    // Changing only the target height must move the actual paw or tongue.
                    for(int species=0;species<Options.Forms.Length;species++)
                    {
                        var five=new Motion(new Options{FormIndex=species});
                        five.Tick(dot,screen,1,0);
                        five.Swat=1;
                        foreach(int side in new[]{-1,1})
                        {
                            five.PawSide=side;
                            five.ReachX=side*22;
                            five.ReachY=-12;
                            page.Clear(Color.Transparent);
                            gaitRig.Draw(page,five,72,false);
                            using(var firstPose=new Bitmap(image))
                            {
                                five.ReachY=6;
                                page.Clear(Color.Transparent);
                                gaitRig.Draw(page,five,72,false);
                                int changed=0;
                                for(int row=16;row<112;row++) for(int col=0;col<64;col++)
                                {
                                    int x=side<0 ? col : 64+col;
                                    if(image.GetPixel(x,row).ToArgb()!=firstPose.GetPixel(x,row).ToArgb()) changed++;
                                }
                                if(changed<24) throw new InvalidOperationException("missing high five "+species+" side "+side);
                            }
                        }
                        Check(true,"high five tracks either side, form "+species);
                    }
                    // A planted stance must look the same whichever foot led the last step.
                    for(int species=0;species<=9;species++)
                    {
                        var stoppedPet=new Motion(new Options{FormIndex=species});
                        for(int t=0;t<=1120;t+=16)
                            stoppedPet.Tick(new Point(240+Math.Min(t,640)/2,360),screen,1,t);
                        stoppedPet.Yaw=stoppedPet.HeadYaw=stoppedPet.Turn=0;
                        int[] feet=new int[96*36];
                        for(int pose=0;pose<4;pose++)
                        {
                            stoppedPet.Beat=pose*Math.PI/2;
                            page.Clear(Color.Transparent);
                            gaitRig.Draw(page,stoppedPet,72,false);
                            int index=0;
                            for(int y=72;y<108;y++) for(int x=16;x<112;x++)
                            {
                                int color=image.GetPixel(x,y).ToArgb();
                                if(pose==0) feet[index]=color;
                                else if(feet[index]!=color) throw new InvalidOperationException("frozen stride, form "+species);
                                index++;
                            }
                        }
                        Check(stoppedPet.Walk>.95,"feet planted before sitting, form "+species);
                    }
                    foreach(int species in new[]{1,3,4,5,9})
                    {
                        var wag=new Motion(new Options{FormIndex=species});
                        int inner=128, outer=0;
                        for(int t=0;t<=4000;t+=80)
                        {
                            wag.Tick(dot,screen,1,t);
                            // Fix the camera and body orientation to isolate the tail silhouette.
                            wag.Yaw=wag.HeadYaw=wag.Turn=0;
                            page.Clear(Color.Transparent);
                            gaitRig.Draw(page,wag,72,false);
                            int edge=0;
                            for(int row=40;row<93;row++) for(int col=90;col<128;col++)
                                if(image.GetPixel(col,row).A>175) edge=Math.Max(edge,col);
                            inner=Math.Min(inner,edge); outer=Math.Max(outer,edge);
                        }
                        Check(outer-inner>=8 && inner>90,"visible idle tail sweep, form "+species);
                        for(int t=4080;t<=14000;t+=80) wag.Tick(dot,screen,1,t);
                        Check(Math.Abs(wag.TailSide)+Math.Abs(wag.TailUp)<.01,"quiet tail during sleep, form "+species);
                        if(!wag.CanGallop) continue;
                        var runner=new Motion(new Options{FormIndex=species});
                        runner.Yaw=runner.HeadYaw=Math.PI/2;
                        runner.Walk=1;
                        int walkSpan=0,runSpan=0;
                        for(int frame=0;frame<24;frame++)
                        {
                            runner.Run=frame<12 ? 0 : 1;
                            runner.Beat=frame*Math.PI/6;
                            page.Clear(Color.Transparent);
                            gaitRig.Draw(page,runner,72,false);
                            int minFoot=128,maxFoot=0;
                            for(int y0=80;y0<106;y0++) for(int x0=0;x0<128;x0++)
                                if(image.GetPixel(x0,y0).A>175) { minFoot=Math.Min(x0,minFoot); maxFoot=Math.Max(x0,maxFoot); }
                            if(frame<12) walkSpan=Math.Max(walkSpan,maxFoot-minFoot);
                            else runSpan=Math.Max(runSpan,maxFoot-minFoot);
                        }
                        Check(runSpan>walkSpan+11,"extended four-paw running stance, form "+species);
                        foreach(int msStep in new[]{8,16,32})
                        {
                            var change=new Motion(new Options{FormIndex=species});
                            double px=160, biggest=0, peak=0;
                            for(int t=0;t<=4000;t+=msStep)
                            {
                                double pace=t<500 ? 70 : t<1080 ? 460 : t<1580 ? 85 : t<2010 ? 490 : 0;
                                px+=pace*msStep*.001;
                                double priorRun=change.Run;
                                change.Tick(new Point((int)px,360),screen,1,t);
                                biggest=Math.Max(biggest,Math.Abs(change.Run-priorRun));
                                peak=Math.Max(peak,change.Run);
                                if(t>1440 && t<1570 && change.Run>.15)
                                    throw new InvalidOperationException("failed to return to walking");
                            }
                            Check(peak>.94 && biggest<.18 && change.Run<.02 && change.Walk<.02,
                                "walk-run-walk-run-stop, form "+species+" at "+msStep+"ms");
                        }
                    }
                }

                using(var sleeper=new Rig())
                using(var sheet=new Bitmap(128,128))
                using(var canvas=Graphics.FromImage(sheet))
                {
                    canvas.TranslateTransform(64,64);
                    foreach(int species in new[]{1,3,4,6,7,8})
                    {
                        var lying=new Motion(new Options{FormIndex=species});
                        lying.Yaw=lying.HeadYaw=-.47;
                        foreach(double curl in new[]{.25,.5,.75})
                        {
                            lying.Curl=curl;
                            canvas.Clear(Color.Transparent);
                            sleeper.Draw(canvas,lying,72,false);
                            int bottom=0;
                            for(int y=127;y>=0 && bottom==0;y--)
                                for(int x=0;x<128;x++)
                                    if(sheet.GetPixel(x,y).A>=175) { bottom=y; break; }
                            Check(bottom>=92 && bottom<=101,"ground contact at curl "+curl+", form "+species);
                        }
                        lying.Curl=1;
                        canvas.Clear(Color.Transparent);
                        sleeper.Draw(canvas,lying,72,false);
                        // Read the face ink and opaque silhouette, excluding the soft shadow.
                        int low=0, count=0, leftFoot=128, rightFoot=0;
                        double sumX=0, sumY=0, sumXY=0;
                        for(int y0=0;y0<128;y0++) for(int x0=0;x0<128;x0++)
                        {
                            Color c=sheet.GetPixel(x0,y0);
                            if(c.A<175) continue;
                            low=Math.Max(low,y0);
                            if(y0>=90) { leftFoot=Math.Min(leftFoot,x0); rightFoot=Math.Max(rightFoot,x0); }
                            if(c.R>55 || c.G>50 || c.B>60) continue;
                            count++; sumX+=x0; sumY+=y0; sumXY+=x0*y0;
                        }
                        Check(rightFoot-leftFoot>=30 && leftFoot<56 && rightFoot>72,
                            "broad support under sleeping body, form "+species);
                        if(species==8)
                            Check(count>8 && sumX/count>39 && sumX/count<52 && sumY/count<61 &&
                                Math.Abs(sumXY/count-sumX*sumY/(count*count))<2,
                                "reclining bear keeps the face visible and level above the left shoulder");
                        else
                        {
                            bool round=species==6 || species==7;
                            Check(count>4 && (round ? Math.Abs(sumXY/count-sumX*sumY/(count*count))>8 :
                                sumX/count<56),"sleeping face rests sideways, form "+species);
                        }
                        Check(low>=92 && low<=101,"sleeping body stays grounded, form "+species);
                    }
                }

                Motion doze=new Motion(new Options());
                for(int t=0;t<=13900;t+=20)
                    doze.Tick(new Point(dot.X+(t>600 ? t%40==0 ? 1 : -1 : 0),dot.Y),screen,1,t);
                Check(doze.Animation==Pose.Sleep,"minor sensor noise allows falling asleep");

                Motion nap=new Motion(new Options{FollowDistance=36});
                for(int t=0;t<=14300;t+=20) nap.Tick(dot,screen,1,t);
                Point nest=nap.Center;
                for(int t=14320;t<=14800;t+=20)
                    nap.Tick(new Point(dot.X+(t%40==0 ? 2 : -2),dot.Y),screen,1,t);
                Check(nap.Animation==Pose.Sleep && nap.Curl>.95 && nap.Center==nest,"sleep through small sensor jitter");
                nap.Tick(new Point(dot.X+9,dot.Y),screen,1,14820);
                Check(nap.Animation==Pose.Idle && nap.Curl>.65 && nap.Center==nest,"unfold in place on a nearby wake");
                for(int t=14840;t<=15100;t+=20) nap.Tick(new Point(dot.X+9,dot.Y),screen,1,t);
                Check(nap.Wake>.9 && nap.Walk<.01,"stretch before returning to rest");
                for(int t=15120;t<=15600;t+=20) nap.Tick(new Point(dot.X+9,dot.Y),screen,1,t);
                Check(nap.Curl<.02 && nap.Center==nest && nap.Swat==0,"awake without chasing a nearby dot");

                var tapToy=new Motion(new Options{FollowDistance=36});
                tapToy.Tick(dot,screen,1,0);
                Point palm=tapToy.Center;
                for(int t=16;t<=960;t+=16)
                    tapToy.Tick(new Point(palm.X+(t<688 ? -24 : 24),palm.Y-5),screen,1,t);
                Check(tapToy.Swat<.01 && tapToy.PawSide==-1 && tapToy.Center==palm,"high five cooldown on reversal");
                for(int t=976;t<=2720;t+=16)
                    tapToy.Tick(new Point(palm.X+(t<2432 ? 24 : 19),palm.Y+(t<2432 ? -5 : 14)),screen,1,t);
                Check(tapToy.Swat>.8 && tapToy.PawSide==1,"fresh movement after cooldown");
                for(int t=2736;t<=5600;t+=16)
                {
                    tapToy.Tick(new Point(palm.X+19,palm.Y+14),screen,1,t);
                    if(t>3300 && tapToy.Swat>.01) throw new InvalidOperationException("stationary high five repeated");
                }
                var tease=new Motion(new Options {FollowDistance=36});
                for(int t=0;t<=800;t+=16) tease.Tick(dot,screen,1,t);
                Point closeDot=new Point(dot.X+21,dot.Y-7);
                for(int t=816;t<=912;t+=16) tease.Tick(closeDot,screen,1,t);
                Check(tease.LookX<-.05 && tease.Swat<.1,"look before reaching for nearby movement");
                for(int t=928;t<=1120;t+=16) tease.Tick(closeDot,screen,1,t);
                Check(tease.Swat>.85 && tease.Walk<.01,"reach after watching without moving feet");
                for(int t=1136;t<=2816;t+=16)
                {
                    tease.Tick(closeDot,screen,1,t);
                    if(tease.Walk>.05) throw new InvalidOperationException("stood up after watching");
                }
                Check(tease.Walk<.01 && tease.Center.X==dot.X+25,"no second stand after seated interaction");
                Check(tease.Swat<.01,"relax without repeated swats at a stationary cursor");

                for(int t=0;t<=8800;t+=16)
                {
                    dot.X=400+Math.Min(t,8800-t)/40;
                    tiptoe.Tick(dot,screen,1,5000+t);
                    if(t>=4200 && dot.Y-tiptoe.Center.Y<26)
                        throw new InvalidOperationException("slow reversal crossed the toy");
                }
                Check(tiptoe.Center.X>dot.X,"slow reversal switches sides without crossing dot");

                Motion steps=new Motion(new Options());
                for(int i=0;i<=100;i++) steps.Tick(new Point(300+i,300),screen,1,i*16);
                Check(steps.Walk>.6 && steps.Run<.05 && Math.Sin(steps.Yaw)>.75,"small steps at 62 pixels per second");
                Check(400-steps.Center.X>=25 && 400-steps.Center.X<=34,"short walking lag");
                for(int i=1;i<=52;i++) steps.Tick(new Point(400+10*i,300),screen,1,1600+i*16);
                Check(steps.Run>.85 && 920-steps.Center.X>=75 && 920-steps.Center.X<=95,"running lag at 625 pixels per second");
                double turnStep=0;
                for(int i=1;i<=40;i++)
                {
                    double before=steps.Yaw;
                    steps.Tick(new Point(920,300+6*i),screen,1,2432+i*16);
                    turnStep=Math.Max(turnStep,Math.Abs(Math.Atan2(Math.Sin(steps.Yaw-before),Math.Cos(steps.Yaw-before))));
                }
                Check(turnStep<.29 && Math.Cos(steps.Yaw)>.95,"smooth quarter turn");
                foreach(int frame in new[]{8,16,32})
                {
                    Motion resume=new Motion(new Options{FollowDistance=36});
                    for(int t=0;t<=960;t+=frame)
                        resume.Tick(new Point(850-Math.Min(t,640)/2,350),screen,1,t);
                    Check(resume.Walk>.7 && resume.Center==new Point(566,346),"hold arrival side during pause "+frame);
                    for(int t=frame;t<=480;t+=frame)
                        resume.Tick(new Point(530+t/2,350),screen,1,960+t);
                    Check(Math.Abs((770-resume.Center.X)-84)<=10 && resume.Walk>.8,"resume walking after pause "+frame);
                    for(int t=480+frame;t<=608;t+=frame)
                        resume.Tick(new Point(530+t/2,350),screen,1,960+t);
                    Check(Math.Sin(resume.Yaw)>.9,"turn when pointer reverses "+frame);
                }
                Motion nudges=new Motion(new Options());
                for(int t=0;t<=3040;t+=16)
                {
                    int dx=Math.Min(t,640)/2+Math.Max(0,t-640)/320*5;
                    nudges.Tick(new Point(300+dx,350),screen,1,t);
                    if(t>=640 && (Math.Sin(nudges.Yaw)<.95 || Math.Sin(nudges.HeadYaw)<.95))
                        throw new InvalidOperationException("turned forward between short movements");
                    if(t>=640 && nudges.Walk<.8) throw new InvalidOperationException("repeated sitting between short movements");
                }
                Check(nudges.Center.X>620,"follow intermittent movement without sitting");
                Point stopped=nudges.Center;
                for(int t=3056;t<=4800;t+=16)
                    nudges.Tick(new Point(655,350),screen,1,t);
                Check(nudges.Walk<.02 && Math.Abs(stopped.X-nudges.Center.X)<=2,"sit in place after intermittent movement");
                Motion trail=new Motion(new Options());
                Point cursor=pt;
                int clock=0;
                trail.Tick(cursor,screen,1,clock);
                foreach(Point dir in new[]{new Point(1,0),new Point(0,-1),new Point(-1,0),new Point(0,1)})
                {
                    for(int i=0;i<40;i++)
                    {
                        cursor.Offset(dir.X*5,dir.Y*5);
                        trail.Tick(cursor,screen,1,clock+=16);
                    }
                    Check((cursor.X-trail.Center.X)*dir.X+(cursor.Y-trail.Center.Y)*dir.Y>25,"trail behind "+dir);
                    Point landed=Point.Empty;
                    double approachYaw=trail.Yaw;
                    for(int i=0;i<125;i++)
                    {
                        trail.Tick(cursor,screen,1,clock+=16);
                        if(i<38 && Math.Cos(trail.Yaw-approachYaw)<.98)
                            throw new InvalidOperationException("turned while planting feet "+dir);
                        if(i==16) landed=trail.Center;
                        if(i>16 && trail.Center!=landed) throw new InvalidOperationException("moved while sitting "+dir);
                        if(i==26) Check(trail.Walk>.85 && trail.Run<.1 && trail.FootPlant==1,"stand still after stop "+dir);
                        if(i==52) Check(trail.Walk>.15 && trail.Walk<.9 && trail.FootPlant==1,"lower gradually in place "+dir);
                    }
                    Check((cursor.X-landed.X)*dir.X+(cursor.Y-landed.Y)*dir.Y>=20 && trail.Walk<.02,"sit on arrival side "+dir);
                    Point parked=trail.Center;
                    for(int i=0;i<40;i++) trail.Tick(new Point(cursor.X+i%2,cursor.Y),screen,1,clock+=16);
                    Check(Math.Abs(parked.X-trail.Center.X)<=2 && Math.Abs(parked.Y-trail.Center.Y)<=2,"ignore tiny reversals");
                }
                m.Tick(pt, screen, 1, 500);
                Check(m.Animation == Pose.Idle && m.Center.X>=pt.X+17 && m.Center.Y<=pt.Y-17, "offset from cursor");
                m.Input(1, 0, pt, 1000, 1); m.Input(2, 0, pt, 1030, 1);
                m.Tick(pt, screen, 1, 1040); Check(m.Animation == Pose.Tap, "left click");
                m.Input(1, 0, pt, 1150, 1); m.Input(2, 0, pt, 1170, 1);
                m.Tick(pt, screen, 1, 1200); Check(m.Animation == Pose.Morph && m.RenderForm == 0, "double click starts as Ditto");
                m.Tick(pt, screen, 1, 1650); Check(m.Animation == Pose.Morph && m.RenderForm > 0, "morph changes form");
                m.Input(4, 0, pt, 2300, 1); m.Tick(pt, screen, 1, 2310);
                Check(m.Animation == Pose.Copy, "right click");
                m.Input(16, 0, pt, 2400, 1); m.Tick(pt, screen, 1, 2420);
                Check(m.Animation == Pose.Bubble, "wheel button");
                m.Input(1, 0, pt, 2500, 1); m.Tick(pt, screen, 1, 3000);
                Check(m.Animation == Pose.Hold, "hold");
                Point end = new Point(700, 380);
                m.Tick(end, screen, 1, 3100); Check(m.Animation == Pose.Drag, "hold to drag");
                Rectangle work=new Rectangle(0,0,1280,672);
                foreach(int petSize in new[]{26,36,48,64})
                {
                    Motion pet=new Motion(new Options {Size=petSize});
                    foreach(int button in new[]{0,4,0x400,1})
                    {
                        pet.Reset(0);
                        Point nearBar=new Point(460,670);
                        pet.Tick(nearBar,screen,1.5,0,work);
                        if(button!=0) pet.Input(button,120,nearBar,1,1.5);
                        for(int t=16;t<=800;t+=16)
                        {
                            pet.Tick(new Point(460+t/2,718),screen,1.5,t,work);
                            if(pet.Center.Y+Math.Ceiling(pet.ScaleSize*1.25)>work.Bottom)
                                throw new InvalidOperationException("taskbar overlaps animation");
                        }
                    }
                    Motion resting=new Motion(new Options {Size=petSize});
                    resting.Tick(new Point(400,700),screen,1.5,0,work);
                    int feet=petSize/2;
                    Check(resting.DisplayCenter(feet).Y+feet==work.Bottom,"feet meet taskbar at "+petSize);
                    resting.Tick(new Point(400,300),screen,1.5,500,work);
                    Check(resting.DisplayCenter(feet)==resting.Center,"no docking away from taskbar");
                    Check(true,"taskbar clearance for follow, split, roll and drag at "+petSize);
                }
                foreach(int side in new[]{-1,1})
                foreach(int step in new[]{8,16,32})
                {
                    Motion hanging=new Motion(new Options());
                    Point grip=new Point(640+side*170,660);
                    hanging.Tick(grip,screen,1,0,work);
                    hanging.Input(1,0,grip,1,1);
                    grip.X+=side*45;
                    for(int t=step;t<=960;t+=step) hanging.Tick(grip,screen,1,t,work);
                    double axis=Math.Atan2(grip.X-hanging.Center.X,hanging.Center.Y-grip.Y);
                    Check(Math.Sign(hanging.DragAngle)==Math.Sign(axis) && Math.Abs(hanging.DragAngle)>.65 && Math.Abs(hanging.DragAngle)<1.25,"braced tilt at taskbar "+side+" "+step);
                    hanging.Input(2,0,grip,961,1);
                    for(int t=960+step;t<=1600;t+=step) hanging.Tick(grip,screen,1,t,work);
                    Check(hanging.Animation==Pose.Idle && Math.Abs(hanging.DragAngle)<.05,"release upright at edge");
                }
                Motion edgeDrag=new Motion(new Options());
                edgeDrag.Tick(pt,screen,1,0);
                edgeDrag.Input(1,0,pt,5,1);
                for(int t=10;t<800;t+=10)
                {
                    edgeDrag.Tick(new Point(500+t/2,718),screen,1,t);
                    if(edgeDrag.Center.Y>690 || edgeDrag.Center.Y<0) throw new InvalidOperationException("drag clipping");
                }
                Check(edgeDrag.Center.X>900 && edgeDrag.Center.Y<=690,"drag slides along bottom without switching sides");
                foreach(int stepMs in new[]{8,16,32})
                {
                    foreach(int direction in new[]{1,-1})
                    {
                        Motion loop=new Motion(new Options());
                        Point start=new Point(690,360);
                        loop.Tick(start,screen,1,0);
                        loop.Input(1,0,start,1,1);
                        double total=0,peakStretch=0;
                        for(int t=stepMs;t<=1600;t+=stepMs)
                        {
                            double theta=direction*2*Math.PI*t/600;
                            Point pos=new Point(600+(int)(90*Math.Cos(theta)),360+(int)(90*Math.Sin(theta)));
                            double lastAngle=loop.DragAngle;
                            loop.Tick(pos,screen,1,t);
                            double change=loop.DragAngle-lastAngle;
                            total+=Math.Atan2(Math.Sin(change),Math.Cos(change));
                            peakStretch=Math.Max(peakStretch,loop.DragStretch);
                        }
                        Check(total*direction>Math.PI*3.5 && peakStretch>.32,"two-way orbit and stretch at "+stepMs+" ms");
                        for(int t=1600+stepMs;t<3000;t+=stepMs) loop.Tick(pt,screen,1,t);
                        Check(Math.Abs(loop.DragAngle)<.05 && Math.Abs(loop.DragStretch)<.03,"orbit settles upright");
                    }
                }
                Motion whip=new Motion(new Options());
                whip.Tick(pt,screen,1,0);
                whip.Input(1,0,pt,1,1);
                double gentle=0, hard=0, rotation=0;
                for(int t=10;t<=1100;t+=10)
                {
                    int offset=t<=400 ? t/5 : t<=550 ? 80+2*(t-400) : 380-2*Math.Min(150,t-550);
                    double priorAngle=whip.DragAngle;
                    whip.Tick(new Point(pt.X+offset,pt.Y),screen,1,t);
                    if(t<=400) gentle=Math.Max(gentle,whip.DragStretch);
                    if(t>=500) hard=Math.Max(hard,whip.DragStretch);
                    if(t>550)
                    {
                        double delta=whip.DragAngle-priorAngle;
                        rotation+=Math.Atan2(Math.Sin(delta),Math.Cos(delta));
                    }
                }
                Check(hard>.48 && hard>gentle*2,"strong pull stretches farther than gentle pull");
                Check(Math.Abs(rotation)>2*Math.PI,"hard reversal completes a full turn");
                Motion pendant=new Motion(new Options());
                pendant.Tick(pt,screen,1,0);
                pendant.Input(1,0,pt,10,1);
                pendant.Tick(new Point(pt.X+4,pt.Y),screen,1,20);
                Check(pendant.Animation!=Pose.Drag,"tiny click motion is not a drag");
                for(int t=40;t<=460;t+=20) pendant.Tick(end,screen,1,t);
                Check(pendant.Center.Y>end.Y+25 && Math.Abs(pendant.Center.X-end.X)<14,"hang under pointer at rest");
                for(int t=480;t<=1600;t+=20) pendant.Tick(end,screen,1,t);
                Check(Math.Abs(pendant.DragAngle)<.04 && pendant.Walk<.01,"swing settles when held");
                for(int t=1620;t<=1740;t+=20) pendant.Tick(new Point(end.X+(t-1600)/2,end.Y),screen,1,t);
                Check(pendant.DragAngle>.16 && pendant.DragAngle<1.1,"body lags behind a rightward pull");
                for(int t=1760;t<=1920;t+=20) pendant.Tick(new Point(end.X+70-(t-1740),end.Y),screen,1,t);
                Check(pendant.DragAngle<-.16,"pendulum swings through reversal");
                pendant.Input(2,0,pt,1930,1);
                for(int t=1940;t<=2850;t+=10) pendant.Tick(pt,screen,1,t);
                Check(!pendant.Down && pendant.Animation==Pose.Idle && Math.Abs(pendant.Center.Y-pt.Y)<30,"release returns to trail");
                m.Input(2, 0, end, 3140, 1); m.Tick(end, screen, 1, 3150);
                Check(!m.Down && m.Animation == Pose.Tap, "elastic release");
                m.Input(0x400, 120, pt, 4000, 1); m.Tick(pt, screen, 1, 4100);
                Check(m.Backward && m.Animation == Pose.Spin, "scroll up");
                m.Input(0x400, -120, pt, 4500, 1); m.Tick(pt, screen, 1, 4570);
                Check(!m.Backward && m.Animation == Pose.Spin, "scroll down");
                m.Tick(pt, screen, 1, 5700);
                for(int n=0; n<6; n++) m.Tick(n%2==0?end:pt, screen, 1, 5750 + n*50);
                Check(m.Animation == Pose.Dizzy, "shake");
                Point frozen=m.Center;
                Point destination=new Point(1030,240);
                for(int t=6016;t<=7216;t+=16)
                {
                    m.Tick(destination,screen,1,t);
                    if(m.Center!=frozen || m.Animation!=Pose.Dizzy) throw new InvalidOperationException("moved during dizziness");
                }
                Check(m.Center==frozen,"dizzy stays at trigger position");
                int runningFrames=0;
                for(int t=7232;t<=8500;t+=16)
                {
                    Point prior=m.Center;
                    m.Tick(destination,screen,1,t);
                    int dx=m.Center.X-prior.X,dy=m.Center.Y-prior.Y;
                    if(m.Air>.01 || dx*dx+dy*dy>19*19) throw new InvalidOperationException("jump or slide after dizziness");
                    if(m.Run>.55 && m.Walk>.8 && dx*dx+dy*dy>16) runningFrames++;
                }
                Check(runningFrames>=8,"run on foot to a stationary cursor after dizziness");
                Check(Math.Abs(m.Center.X-destination.X)<40 && Math.Abs(m.Center.Y-destination.Y)<40,"catch up after dizziness");
                Motion redirected=new Motion(new Options{FollowDistance=36});
                redirected.Tick(pt,screen,1,0);
                for(int n=0;n<6;n++) redirected.Tick(n%2==0?end:pt,screen,1,100+n*50);
                Check(redirected.Animation==Pose.Dizzy,"shake before intercept");
                for(int t=366;t<=2100;t+=16) redirected.Tick(new Point(1070,400),screen,1,t);
                Point intercept=redirected.Center;
                Check(redirected.Run>.5,"running before intercept");
                for(int t=2116;t<=2452;t+=16)
                {
                    redirected.Tick(new Point(intercept.X+24,intercept.Y),screen,1,t);
                    if(Math.Abs(redirected.Center.X-intercept.X)>8 || Math.Abs(redirected.Center.Y-intercept.Y)>8)
                        throw new InvalidOperationException("ran past pointer");
                }
                Check(redirected.Walk>.7 && redirected.Run<.05,"stop at pointer during recovery");
                Motion chain=new Motion(new Options());
                chain.Tick(pt,screen,1,0);
                chain.Input(4,0,pt,10,1);
                chain.Tick(pt,screen,1,270);
                double splitPhase=chain.Phase;
                chain.Input(4,0,pt,275,1);
                chain.Tick(pt,screen,1,285);
                Check(chain.Phase>=splitPhase,"right click continues without restart");
                for(int t=300;t<600;t+=15) chain.Tick(pt,screen,1,t);
                Check(chain.Copies==3 && chain.SplitCount>2.9,"third body on second click");
                for(int t=600;t<1500;t+=100){chain.Input(4,0,pt,t,1);chain.Tick(pt,screen,1,t);}
                Check(chain.Copies==6 && chain.SplitCount>5.9,"bounded repeated splits");
                for(int t=1510;t<2800;t+=10) chain.Tick(pt,screen,1,t);
                Check(chain.Animation==Pose.Idle,"reunite after final click");
                for(int n=1;n<=130;n++) m.Tick(pt,screen,1,8500 + n*100);
                Check(m.Animation == Pose.Sleep, "sleep");
                m.Tick(end, screen, 1, 21520);
                Check(m.Animation == Pose.Right, "wake and move");
                prefs.DoubleClick = false;
                m.Input(1,0,pt,22500,1);m.Input(2,0,pt,22550,1);
                m.Input(1,0,pt,22600,1);m.Input(2,0,pt,22650,1);
                m.Tick(pt,screen,1,20200); Check(m.Animation==Pose.Tap, "double click disabled");
                Rectangle left = new Rectangle(-1920, -230, 1920, 1080);
                m.Tick(new Point(-2, -226), left, 1.5, 20300);
                Check(left.Contains(m.Center) && m.Center.X < -36 && m.Center.Y >= -190 && m.ScaleSize == 54,
                    "negative monitor coordinates, edge flip and DPI");
                foreach (int step in new int[] { 8, 16, 32 })
                {
                    Motion chase = new Motion(new Options());
                    chase.Tick(pt,screen,1,0);
                    int target = pt.X+256-25, peak = 0;
                    for (int t=step; t<=2048; t+=step)
                    {
                        chase.Tick(new Point(pt.X+Math.Min(t,256),pt.Y),screen,1,t);
                        peak=Math.Max(peak,chase.Center.X-target);
                        if(t>=320 && t<950 && chase.Walk<.6) throw new InvalidOperationException("sat during short pause");
                    }
                    Check(peak<=2 && chase.Center.X==target, "damped stop at "+step+" ms");
                    double look=0;
                    for (int t=2048+step; t<=6000; t+=step)
                    {
                        chase.Tick(new Point(pt.X+256,pt.Y),screen,1,t);
                        look=Math.Max(look,chase.HeadYaw);
                    }
                    Check(look>.55 && chase.Center.X==target, "idle glance without drift");
                }
                Motion rolling=new Motion(new Options()), slow=new Motion(new Options());
                int sounds=0;
                rolling.Sound=delegate(string key){ if(key=="spin") sounds++; };
                double phase=0,fastTurns=0,slowTurns=0,prevSlow=0;
                for(int t=0;t<2400;t+=10)
                {
                    if(t%30==0) rolling.Input(0x400,120,pt,t,1);
                    if(t%120==0) slow.Input(0x400,30,pt,t,1);
                    rolling.Tick(pt,screen,1,t);
                    slow.Tick(pt,screen,1,t);
                    double step=(rolling.Phase-phase+1)%1;
                    if(step>.035) throw new InvalidOperationException("wheel phase jump");
                    fastTurns+=step;
                    slowTurns+=(slow.Phase-prevSlow+1)%1;
                    prevSlow=slow.Phase;
                    phase=rolling.Phase;
                }
                Check(fastTurns>slowTurns*1.6 && slowTurns>2 && sounds==1,"wheel intensity controls rate without restarting");
                rolling.Input(0x400,-120,pt,2400,1);
                rolling.Tick(pt,screen,1,2410);
                Check(rolling.Backward && (rolling.Phase-phase+1)%1<.06,"inertia on reversal");
                for(int t=2420;t<=2550;t+=10) rolling.Tick(pt,screen,1,t);
                Check(!rolling.Backward && rolling.Animation==Pose.Spin,"reverse while rolling");
                for(int t=2560;t<=3100;t+=10) rolling.Tick(pt,screen,1,t);
                Check(rolling.Animation==Pose.Idle,"no scroll backlog");
                Motion single=new Motion(new Options());
                single.Tick(pt,screen,1,0);
                single.Input(0x400,120,pt,10,1);
                single.Tick(pt,screen,1,75);
                Check(Math.Abs(single.Tuck-.5)<.001,"classic 130 ms tuck");
                for(int t=80;t<=700;t+=10) single.Tick(pt,screen,1,t);
                Check(single.Animation==Pose.Idle && single.Tuck==0 && single.Squish==0,"classic upright finish");
                foreach(int delay in new[]{8000,12500,30000,60000})
                {
                    var sleeperMotion=new Motion(new Options{SleepMs=delay});
                    for(int t=0;t<delay;t+=50) sleeperMotion.Tick(pt,screen,1,t);
                    Check(sleeperMotion.Animation!=Pose.Sleep,"awake before chosen delay "+delay);
                    sleeperMotion.Tick(pt,screen,1,delay);
                    Check(sleeperMotion.Animation==Pose.Sleep,"sleep on chosen delay "+delay);
                    sleeperMotion.Tick(end,screen,1,delay+16);
                    Check(sleeperMotion.Startle>.95,"quick movement wakes promptly "+delay);
                }
                Motion quiet=new Motion(new Options());
                double first=0, second=0;
                for(int t=0;t<12500;t+=16)
                {
                    quiet.Tick(pt,screen,1,t);
                    double energy=quiet.Signature+Math.Abs(quiet.IdleHop)+Math.Abs(quiet.IdleLean)+Math.Abs(quiet.IdleStretch);
                    if(t<4200 && energy>.001) throw new InvalidOperationException("premature gesture");
                    if(t<7000) first=Math.Max(first,energy);
                    else if(t<11000) second=Math.Max(second,energy);
                }
                Check(first>.45 && second>.45,"two expressive idle gestures");
                quiet.Tick(pt,screen,1,12512);
                Check(quiet.Animation==Pose.Sleep && Math.Abs(quiet.IdleHop)+Math.Abs(quiet.IdleLean)+Math.Abs(quiet.IdleStretch)<.001,"settled before sleep");
                for(int t=12528;t<=18000;t+=16) quiet.Tick(end,screen,1,t);
                quiet.Input(1,0,end,18001,1);
                quiet.Input(2,0,end,18002,1);
                quiet.Tick(end,screen,1,18016);
                Check(quiet.Animation==Pose.Tap,"click takes priority over idle gesture");
                Motion leap=new Motion(new Options());
                Point far=new Point(960,390);
                for(int t=0;t<=800;t+=16) leap.Tick(pt,screen,1,t);
                int origin=leap.Center.X;
                for(int t=816;t<=896;t+=16) leap.Tick(far,screen,1,t);
                Check(leap.Squish<-.25 && leap.Center.X-origin<55 && leap.HeadYaw>.5,"look and gather before a long chase");
                for(int t=912;t<=1040;t+=16) leap.Tick(far,screen,1,t);
                Check(leap.Air>.95 && leap.Center.X-origin>180 && leap.Center.X-origin<360,"travel during flight");
                for(int t=1056;t<=1168;t+=16) leap.Tick(far,screen,1,t);
                Check(leap.Squish<-.22 && leap.Air==0,"compress at touchdown");
                for(int t=1184;t<=2960;t+=16)
                {
                    leap.Tick(far,screen,1,t);
                    if(t>=1184 && t<=1712 && (leap.Walk<.65 || leap.Animation==Pose.Idle)) throw new InvalidOperationException("sat too soon after landing");
                }
                Check(leap.Center.X==far.X-25 && leap.Walk<.02,"land beside pointer");
                Motion interrupt=new Motion(new Options());
                interrupt.Tick(pt,screen,1,0);
                interrupt.Tick(far,screen,1,16);
                interrupt.Input(1,0,far,32,1);
                interrupt.Tick(pt,screen,1,48);
                Check(interrupt.Animation==Pose.Drag && interrupt.Air==0 && interrupt.Squish==0,"drag cancels chase");
                Motion glide=new Motion(new Options());
                long ms=0;
                for(int i=0;i<40;i++) glide.Tick(new Point(800,600-i*9),screen,1,ms+=16);
                Check(Math.Cos(glide.Yaw)<-.88 && glide.Run>.28,"upward travel presents the back");
                bool led=false;
                for(int i=0;i<36;i++)
                {
                    glide.Tick(new Point(800+i*6,249),screen,1,ms+=16);
                    if (Math.Abs(glide.Yaw-glide.HeadYaw)>.14) led=true;
                }
                Check(led && Math.Sin(glide.Yaw)>.94,"head leads body through quarter turn");
                for(int i=0;i<125;i++)glide.Tick(new Point(1010,249),screen,1,ms+=16);
                Check(Math.Cos(glide.Yaw)>.74 && glide.Walk<.02,"settle to rest");
                Point last=glide.Center;
                double largestStep=0;
                for(int i=1011;i<1280;i++)
                {
                    glide.Tick(new Point(i,249),screen,1,ms+=16);
                    largestStep=Math.Max(largestStep,Math.Abs(last.X-glide.Center.X));
                    last=glide.Center;
                }
                Check(glide.Run<.02 && largestStep<5 && last.X<1250,"smooth screen edge avoidance");

                using (Assets assets = new Assets())
                {
                    Check(assets.Previews.Size == new Size(64,640) && assets.Toys.Size == new Size(128,32), "atlas sizes");
                    for(int i=0; i<10; i++) Check(assets.Sprites(i).Size == new Size(1536,768), "animation strip " + i);
                    foreach (string k in "tap copy bubble morph hold drag spin dizzy sleep ui".Split(' ')) assets.LoadSound(k);
                    Check(assets.TrayIcon.Width >= 16, "audio resources and tray icon");
                    prefs.FormIndex = 0;
                    prefs.DoubleClick = true;
                    using (PetPanel panel = new PetPanel(prefs, assets.Previews, delegate {}, delegate(int i) {}, delegate {}, delegate {}))
                    {
                        panel.RefreshState();
                        Check(panel.Controls[10].Text=="大舌贝" && panel.Controls[10].Bottom<225,"shell selector fits above settings");
                        Check(panel.Controls.Count >= 27, "settings and form buttons");
                        bool startupFound=false;
                        foreach(Control c in panel.Controls)
                            if(c.Text=="开机自启动") startupFound=panel.ClientRectangle.Contains(c.Bounds);
                        bool updateFound=false;
                        foreach(Control c in panel.Controls)
                            if(c.Text=="检查更新") updateFound=panel.ClientRectangle.Contains(c.Bounds);
                        Check(updateFound,"update button inside settings");
                        Check(startupFound,"login startup switch is inside settings");
#if TEST
                        using (Bitmap b = new Bitmap(panel.Width,panel.Height))
                        {
                            foreach(bool motionPage in new[]{false,true})
                            {
                                panel.ShowMotion(motionPage);
                                panel.DrawToBitmap(b, panel.ClientRectangle);
                                int choices=0;
                                foreach(Control control in panel.Controls)
                                {
                                    if(!panel.OnCurrentPage(control)) continue;
                                    if(control.Top>=230 && control.Top<490) choices++;
                                    control.DrawToBitmap(b, control.Bounds);
                                }
                                Check(choices==(motionPage ? 16 : 21),"settings choices "+motionPage);
                                b.Save(motionPage ? @"obj\motion-panel.png" : @"obj\panel.png",ImageFormat.Png);
                            }
                        }
#endif
                    }
                    using (MouseSource source = new MouseSource())
                    using (SpriteLayer surface = new SpriteLayer())
                    {
                        Check(source.Registered, "mouse input registration");
                        source.Listen(false);
                        Check(!source.Registered, "pause releases input");
#if TEST
                        if (Environment.GetEnvironmentVariable("DITTO_TEST_CURSOR") == "1")
                        {
                            using (CursorMode visibility = new CursorMode(source.Handle))
                            {
                                Point pointer;
                                Check(MouseSource.Position(out pointer), "cursor position available before test");
                                string failure = visibility.Update(true,false,true,pointer,1);
                                Check(failure == null, failure ?? "recovery hotkey available");
                                bool positionOk = false, hidden = false;
                                try
                                {
                                    for (int i=0;i<120;i++)
                                    {
                                        System.Threading.Thread.Sleep(20);
                                        failure = visibility.Update(true,true,true,pointer,1);
                                        if (failure != null || visibility.Hidden) break;
                                    }
                                    hidden = visibility.Hidden;
                                    positionOk = MouseSource.Position(out pointer);
                                }
                                finally { visibility.Reveal(); }
                                Check(hidden && failure == null, failure ?? "hide with live recovery helper");
                                Check(positionOk, "pointer position available during hide");
                                Check(!visibility.Hidden && MouseSource.Position(out pointer), "restore on settings or pause");
                            }
                        }
#endif
                        int flags = GetWindowLong(surface.Handle,-20);
                        Check((flags & SpriteLayer.LayerFlags) == SpriteLayer.LayerFlags, "click-through, topmost, non-activating flags");
                        Point center = new Point(Screen.PrimaryScreen.Bounds.Left + 42, Screen.PrimaryScreen.Bounds.Top + 42);
                        IntPtr before = GetForegroundWindow();
                        Graphics g = surface.Begin(64);
                        g.DrawImage(assets.Sprites(0), new Rectangle(0,0,64,64),0,0,64,64,GraphicsUnit.Pixel);
                        surface.Present(center,100);
                        bool shown = surface.Visible;
                        bool hit = WindowFromPoint(center) == surface.Handle;
                        bool focused = GetForegroundWindow() != before;
#if TEST
                        using(ContextMenuStrip testMenu=new ContextMenuStrip())
                        {
                            testMenu.Items.Add("Ditto Cursor");
                            testMenu.Show(new Point(center.X-10,center.Y-10));
                            Application.DoEvents();
                            Check(Above(testMenu.Handle,surface.Handle),"popup starts above pet");
                            Rectangle hitArea=new Rectangle(center.X-2,center.Y-2,5,5);
                            Check(!surface.CoveringWindow(hitArea).IsEmpty,"detect hover popup without right click");
                            IntPtr focus=GetForegroundWindow();
                            surface.Raise();
                            Check(Above(surface.Handle,testMenu.Handle) && focus==GetForegroundWindow()
                                && WindowFromPoint(center)!=surface.Handle,"above popup without taking focus or clicks");
                            Check(surface.CoveringWindow(hitArea).IsEmpty,"pointer no longer covered");
                            testMenu.Close();
                        }
#endif
                        surface.Hide();
                        Graphics sample=surface.Begin(91);
                        sample.FillRectangle(Brushes.Black,18,25,40,39);
                        using(var shadow=new SolidBrush(Color.FromArgb(64,0,0,0)))
                            sample.FillRectangle(shadow,18,64,40,8);
                        Check(surface.FootOffset()==19,"contact excludes translucent floor shadow");
                        Check(shown && !hit && !focused, "real layered window hit testing and focus preservation");
                    }
                    using (DesktopArt art = new DesktopArt(assets, prefs))
                    {
                        prefs.Toys = true;
                        Rectangle area = Screen.PrimaryScreen.Bounds;
                        Point center = new Point(area.Left+80,area.Top+90);
                        m.Reset(21000);
                        for (int i=0; i<11; i++)
                        {
                            long time = 21000 + i*1400;
                            m.Choose(i,time);
                            m.Tick(center,area,1,time+580);
                            art.Render(m);
                        }
                        art.UpdateItems(new Point(area.Left + 34,area.Top + area.Height/4),area,1,m,37000);
                        art.Hide();
                        Check(prefs.FormIndex == 6, "four desktop props and contact transformation");
                        prefs.Style=1;
                        m.Tick(center,area,1,37070); art.Render(m); art.Hide();
                        Check(prefs.Sculpted, "glossy style");
                        prefs.Style=0;
                        m.Tick(center,area,1,37100); art.Render(m); art.Hide();
                        Check(!prefs.Sculpted,"legacy pixel style");
                        foreach(int species in new[]{1,3,4,6,7,8,10})
                        {
                            prefs.FormIndex=species;
                            var small=new Motion(prefs);
                            prefs.Size=26;
                            for(int t=0;t<=14400;t+=40) small.Tick(center,area,1,t);
                            foreach(int style in new[]{0,1,2})
                            {
                                prefs.Style=style;
                                art.Render(small);
                                art.Hide();
                            }
                            Check(small.Animation==Pose.Sleep && small.ScaleSize==26,"small sleep render in all styles, form "+species);
                        }
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
