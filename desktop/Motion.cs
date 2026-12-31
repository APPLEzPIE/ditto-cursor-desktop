using System;
using System.Drawing;
using System.Windows.Forms;

namespace DittoDesktop
{
    // These values are the row offsets in export.cjs. Each group has 24 frames.
    internal enum Pose { Idle, Right, Left, Tap, Copy, Bubble, Morph, Hold, Drag, Spin, Dizzy, Sleep }

    internal sealed partial class Motion
    {
        private readonly Options options;
        private readonly Random random = new Random();
        private Point prev, press, lastTap, turnPoint;
        private double previousDx, previousDy, travel, vx, vy, x, y;
        private int turns;
        private long lastTurn, firstTurn, shakeTime = -5000, lastInput, lastTapTime = -10000, pressedAt;
        private long lastMove = -10000, actionStart, lastTick, until;
        private bool positioned;
        private int oldForm;
        private Pose action;
        private readonly int doubleTime;
        private readonly Size doubleSize;
        internal Action<string> Sound;
        internal Action FormChanged;
        internal int ScaleSize { get; private set; }
        internal int Frame { get; private set; }
        internal Pose Animation { get; private set; }
        internal bool Backward { get; private set; }
        internal Point Center { get; private set; }
        internal bool Down { get; private set; }
        internal bool AtRest { get { return (Animation == Pose.Idle || Animation == Pose.Sleep) && Resting; } }
        internal int RenderForm { get { return Animation == Pose.Morph && Phase < .46 ? oldForm : options.FormIndex; } }
        internal bool CanGallop { get { return RenderForm==1 || RenderForm==3 || RenderForm==4; } }
        internal bool Busy { get { return Down || action != Pose.Idle; } }
        internal double DragAngle, DragStretch;
        internal Point Grip;
        internal bool Dropping { get { return Animation==Pose.Tap && dropped; } }
        private bool dropped;
        private double swingV, dragStretchV, handX, handY, tilt;
        private long flipStart=-1000;
        private int flipDirection;
        private Point releasePoint;

        internal Motion(Options prefs)
        {
            options = prefs;
            doubleTime = SystemInformation.DoubleClickTime;
            doubleSize = SystemInformation.DoubleClickSize;
        }

        internal void Reset(long now)
        {
            Down = false; action = Pose.Idle; positioned = false;
            lastInput = now; lastTapTime = lastMove = -10000; turns = 0;
            previousDx = previousDy = 0; travel = 0;
        }

        private void Play(Pose next, long now, int duration)
        {
            actionStart = now;
            dropped=next==Pose.Tap && action==Pose.Drag;
            if (next==Pose.Tap) Rebound=action==Pose.Hold || dropped;
            if (dropped) { releasePoint=Center; duration=530; vx=vy=0; }
            if (next==Pose.Drag)
            {
                DragAngle=DragStretch=swingV=dragStretchV=handX=handY=tilt=0;
                flipStart=-1000;
            }
            action = next;
            until = duration == 0 ? long.MaxValue : now + duration;
            if (Sound != null && next != Pose.Idle) Sound(next.ToString().ToLowerInvariant());
        }

        internal void Choose(int index, long now)
        {
            if (index < 0)
            {
                index = random.Next(Options.Forms.Length-1);
                if (index >= options.FormIndex) index++;
            }
            if (index >= Options.Forms.Length) return;
            Down = false;
            oldForm = options.FormIndex;
            options.FormIndex = index;
            lastInput = now; lastTapTime = -10000;
            Play(Pose.Morph, now, 900);
            if (FormChanged != null) FormChanged();
        }

        internal void Input(int flags, int wheel, Point p, long now, double dpi)
        {
            if (action==Pose.Dizzy && now<until) return;
            lastInput = now;
            if ((flags & 1) != 0)
            {
                Down = true;
                press = p;
                pressedAt = now;
                action = Pose.Idle;
            }
            if ((flags & 2) != 0 && Down)
            {
                Down = false;
                if (action == Pose.Drag || action == Pose.Hold || now - pressedAt > 435 || Distance(p, press) > 7 * dpi)
                {
                    lastTapTime = -10000;
                    Play(Pose.Tap, now, 380);
                }
                else if (options.DoubleClick && now - lastTapTime < doubleTime &&
                    Math.Abs(p.X - lastTap.X) <= Math.Max(doubleSize.Width, 5 * dpi) &&
                    Math.Abs(p.Y - lastTap.Y) <= Math.Max(doubleSize.Height, 5 * dpi))
                {
                    Choose(-1, now);
                }
                else
                {
                    lastTap = p; lastTapTime = now;
                    swatAt=-2000;
                    tapPoint=p;
                    Play(Pose.Tap, now, 630);
                }
            }
            if (Down) return;
            if ((flags & 0xc14) != 0) lastTapTime = -10000;
            if ((flags & 4) != 0)
            {
                if(action!=Pose.Copy || now>=until)
                {
                    Play(Pose.Copy,now,1250);
                    Copies=1; SplitCount=1; splitVelocity=0;
                }
                else if(Sound!=null) Sound("copy");
                if(Copies<6) Copies++;
                lastSplit=now;
                until=now+1250;
            }
            if ((flags & 16) != 0) Play(Pose.Bubble, now, 1480);
            if ((flags & 0xc00) != 0 && wheel != 0)
            {
                if (action==Pose.Spin) AdvanceRoll(now);
                if (action!=Pose.Spin)
                {
                    Play(Pose.Spin,now,0);
                    rollTick=now;
                    rollTurns=rollSpeed=wheelRate=0;
                    Backward=wheel>0; Tuck=0;
                }
                lastWheel=now;
                wheelSign=Math.Sign(wheel);
                wheelRate=Math.Min(5250,wheelRate+Math.Min(600,Math.Abs(wheel))/.14);
            }
        }

        private long lastSplit;
        internal int Copies;
        internal double SplitCount, SplitKick;
        private double splitVelocity;
        private long lastWheel, rollTick;
        private int wheelSign;
        private double rollTurns, rollSpeed, wheelRate;
        internal double Tuck;

        // Integrate between both raw inputs and frames so touchpads and notched wheels
        // can reverse mid-turn without reflecting or restarting the pose.
        private void AdvanceRoll(long now)
        {
            if (now-rollTick>800) { action=Pose.Idle; return; }
            while (rollTick<now)
            {
                long ms=Math.Min(10,now-rollTick);
                double dt=ms*.001;
                rollTick+=ms;
                wheelRate*=Math.Exp(-dt/.14);
                bool finish=rollTick-lastWheel>160;
                double target=wheelSign*(finish ? 3.25 : 1.15+1.85*Clamp((wheelRate-250)/4250,0,1));
                rollSpeed+=(target-rollSpeed)*(1-Math.Exp(-dt/.065));
                Backward=rollSpeed>0;
                double before=rollTurns;
                rollTurns+=rollSpeed*dt;
                if (finish && (Math.Floor(before)!=Math.Floor(rollTurns)))
                {
                    action=Pose.Idle;
                    Tuck=0;
                    return;
                }
                double remaining=wheelSign>0 ? Math.Floor(rollTurns)+1-rollTurns : rollTurns-Math.Floor(rollTurns);
                Tuck=Ease((rollTick-actionStart)/130.0)*(finish ? Ease(remaining/.36) : 1);
            }
        }
        private static double Distance(Point p, Point q)
        {
            double dx = (double)p.X - q.X, dy = (double)p.Y - q.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private void Shake(Point p, long now, double dpi)
        {
            double step = Distance(p, turnPoint);
            if (step < 19 * dpi) return;
            double dx = p.X - turnPoint.X, dy = p.Y - turnPoint.Y;
            double dot = dx * previousDx + dy * previousDy;
            if (now - lastTurn > 235 || now - firstTurn > 740)
            {
                turns = 0; travel = 0; firstTurn = now;
            }
            else if (dot < -.62 * step * Math.Sqrt(previousDx * previousDx + previousDy * previousDy)) turns++;
            previousDx = dx; previousDy = dy; lastTurn = now;
            travel += step;
            turnPoint = p;
            if (turns >= 3 && travel > 250 * dpi && now - shakeTime > 1700)
            {
                shakeTime = now; turns = 0; travel = 0;
                Play(Pose.Dizzy, now, 1550);
            }
        }

        private static int Limit(double v, int a, int b)
        {
            return (int)Math.Round(Math.Max(a, Math.Min(v, b)));
        }

        private long chaseStart = -5000, readyUntil = -1;
        internal double Air, Squish, Yawn;
        private double yawnV;

        // Only pounce on a burst from rest. Keep tracking the live goal in flight.
        private void Chase(Point p, long now, bool reset, double gap, ref double freq, ref double damping)
        {
            Air = Squish = 0;
            if (reset || returning || Down || (action!=Pose.Idle && action!=Pose.Sleep))
            {
                chaseStart = -5000;
                readyUntil = -1;
                return;
            }
            if (p!=prev && now-lastMove>420) readyUntil = now+155;
            if (p!=prev && now<=readyUntil && gap>115 && now-chaseStart>950)
            {
                chaseStart=now;
                readyUntil=-1;
            }
            double t=(now-chaseStart)*.001;
            if (t>=.58) return;
            if (t<.10 && gap<22) { chaseStart=-5000; return; }
            double flight=Clamp((t-.10)/.235,0,1);
            Air=4*flight*(1-flight);
            double load=Ease(t/.075)*(1-Ease((t-.085)/.065));
            double impact=Ease((t-.30)/.06)*(1-Ease((t-.36)/.075));
            double rebound=Ease((t-.38)/.07)*(1-Ease((t-.45)/.13));
            Squish=-.32*load+.19*Air-.29*impact+.105*rebound;
            if (t<.10) freq=3;
            else if (t<.335)
            {
                freq=Clamp(freq,17,23);
                damping=.91;
            }
        }

        // Retain a short section of the actual pointer path, measured in pixels
        // rather than frames. A corner stays in the path until the pet reaches it.
        private readonly System.Collections.Generic.List<Point> path = new System.Collections.Generic.List<Point>();
        private int SampleTrail(double remaining,out double tx,out double ty)
        {
            for(int i=path.Count-1;i>0;i--)
            {
                Point a=path[i], b=path[i-1];
                double segment=Distance(a,b);
                if(remaining<=segment)
                {
                    tx=a.X+(b.X-a.X)*remaining/segment;
                    ty=a.Y+(b.Y-a.Y)*remaining/segment;
                    return i-1;
                }
                remaining-=segment;
            }
            tx=path[0].X; ty=path[0].Y;
            return 0;
        }

        // At rest a short orbit belongs to the head and paws, not to the trail.
        private bool watching, returning;
        private Point lastGoal;
        private double returnLimit;
        private Point watchSeat, watchStart, watchOrigin;
        private double interest;
        private int watchDistance;
        private long swatAt=-2000, nextSwat;
        private bool touched;
        internal double Miss;

        // The renderer knows where the posed paw actually landed, including
        // perspective, body lean and the different lengths of each limb.
        internal bool TouchesPointer(double x,double y)
        {
            double dx=x-(prev.X-Center.X)*36.0/ScaleSize;
            double dy=y-(prev.Y-Center.Y)*36.0/ScaleSize;
            bool near=dx*dx+dy*dy<=36;
            if(near && Swat>.84 && Miss==0) touched=true;
            return near;
        }
        internal double Swat, Prepare, LookX, LookY, ReachX, ReachY;
        private long wakeAt=-2000, resumeAt=-2000, creepUntil=-1;
        private Point tapPoint;
        internal double TapCarry, Startle;
        internal double Wake;
        internal int PawSide;
        private double lookVX, lookVY;
        private bool passing;
        private Point entry;
        private long enteredAt;

        private Point Follow(Point p, Rectangle area, double dpi, int radius, bool reset, long now)
        {
            // Let an unfinished reach trail off when the toy leaves the play area.
            double release=action==Pose.Idle && !Down && !reset ? Math.Exp(-.021*Math.Max(0,now-lastTick)) : 0;
            Prepare*=release;
            Swat*=release;
            Miss*=release;
            if(reset) nextSwat=now;
            if(reset || !watching || Down || returning || action!=Pose.Idle) passing=false;
            if(reset || watchDistance!=options.FollowDistance || action==Pose.Drag || Dropping)
            {
                watching=false;
                swatAt=-2000;
            }
            bool sameDistance=watchDistance==options.FollowDistance;
            watchDistance=options.FollowDistance;
            if(!reset && sameDistance && !watching && p!=prev && action==Pose.Idle && !Down)
            {
                // A new path sample would pull the landing point around the circle.
                // Compare against the incoming goal before adding that sample.
                double radiusNow=Distance(p,lastGoal)/dpi;
                double radiusBefore=Distance(prev,lastGoal)/dpi;
                double radial=((double)(p.X-prev.X)*(prev.X-lastGoal.X)+(double)(p.Y-prev.Y)*(prev.Y-lastGoal.Y))
                    /Math.Max(1,Distance(prev,lastGoal)*Distance(p,prev));
                bool paused=now-lastMove>=55;
                if(paused && path.Count>=2 && !atStart && (now-lastMove<=180 || (now-lastStride<500 && Distance(p,prev)>=3*dpi)))
                {
                    Point prior=path[path.Count-2];
                    double along=(double)(prev.X-prior.X)*(p.X-prev.X)+(double)(prev.Y-prior.Y)*(p.Y-prev.Y);
                    if(along>.9*Distance(prev,prior)*Distance(p,prev))
                    {
                        paused=false;
                        if(Distance(p,prev)<=3*dpi) creepUntil=now+215;
                    }
                }
                bool closing=Distance(Center,lastGoal)<=Math.Max(12,watchDistance*.55)*dpi;
                bool turning=radial<.15 && radiusNow<=watchDistance+3;
                bool atGoal=(!returning || closing) && radiusBefore<=watchDistance+6 && radiusNow<=watchDistance+5 &&
                    (paused || (closing && (turning || radiusNow<watchDistance*.8)));
                // A fast pointer can double back to the pet while the goal is
                // still several strides ahead. Brake at the pet, not at the goal.
                double here=Distance(p,Center)/dpi;
                double elapsed=Math.Max(1,now-lastTick);
                double approach=(Distance(prev,Center)/dpi-here)*1000/elapsed;
                bool caught=here<=watchDistance+3 && approach>115;
                if(atGoal || caught)
                {
                    watching=true;
                    // A straight pass brakes the body but doesn't start a paw gesture.
                    passing=caught && approach>145 &&
                        (!atGoal || (paused && Distance(p,prev)<.65*watchDistance*dpi));
                    entry=paused ? prev : p;
                    enteredAt=now;
                    watchSeat=atGoal ? lastGoal : Center;
                    watchOrigin=watchStart=atGoal ? prev : p;
                    interest=0;
                    if(!atGoal)
                    {
                        vx*=.22; vy*=.22;
                        returning=false;
                    }
                }
            }
            if(watching)
            {
                double away=Distance(p,watchSeat)/dpi;
                double reach=Math.Max(watchDistance,.72*ScaleSize/dpi)+Math.Max(8,options.Size*.23);
                if(passing)
                {
                    double along=(double)(p.X-watchSeat.X)*(entry.X-watchSeat.X)+(double)(p.Y-watchSeat.Y)*(entry.Y-watchSeat.Y);
                    double radialStep=Math.Abs(away-Distance(prev,watchSeat)/dpi);
                    bool circling=away>watchDistance*.88 && radialStep<.35*Distance(p,prev)/dpi;
                    if(away>watchDistance && along<0) reach=watchDistance;
                    else if((p==prev && now-lastMove>=32) || now-enteredAt>360 || circling)
                    {
                        passing=false;
                        watchOrigin=watchStart=entry;
                    }
                    else if(away<=reach) return watchSeat;
                }
                if(away<=reach && !(Down && Distance(p,press)>7*dpi))
                {
                    // A sensor wobble should not cause a full glance or a paw strike.
                    interest=Math.Max(interest,Ease((Distance(p,watchOrigin)/dpi-2.5)/11));
                    if(!returning && action==Pose.Idle && !Down && (p!=prev || now-lastMove<=48) && now>=nextSwat && now-wakeAt>450 &&
                        Distance(p,watchStart)>Math.Max(9,watchDistance*.39)*dpi)
                    {
                        swatAt=now;
                        nextSwat=now+(options.PlayRate==0 ? 4600 : options.PlayRate==1 ? 2400 : 1450);
                        touched=false;
                        PawSide=p.X>=watchSeat.X ? 1 : -1;
                        watchStart=p;
                        ReachX=(p.X-watchSeat.X)*36.0/ScaleSize;
                        ReachY=(p.Y-watchSeat.Y)*36.0/ScaleSize;
                    }
                    if(action==Pose.Idle && !Down)
                    {
                        // Track the dot through the wind-up, then let the wrist rebound.
                        double t=(now-swatAt)*.001;
                        if(t<.28)
                        {
                            double follow=1-Math.Exp(-.034*Math.Max(0,now-lastTick));
                            ReachX+=((p.X-watchSeat.X)*36.0/ScaleSize-ReachX)*follow;
                            ReachY+=((p.Y-watchSeat.Y)*36.0/ScaleSize-ReachY)*follow;
                            if(t<.065 && Math.Abs(ReachX)>4) PawSide=ReachX>=0 ? 1 : -1;
                        }
                        Prepare=Ease(t/.145)*(1-Ease((t-.145)/.14))+.27*Ease((t-.34)/.095)*(1-Ease((t-.435)/.16));
                        // Pause at full extension on a miss, then let the paw drop.
                        Miss=touched ? 0 : Ease((t-.33)/.16)*(1-Ease((t-.65)/.31));
                        Swat=Ease((t-.125)/.145)*(1-Ease((t-(touched ? .315 : .42))/.23));
                    }
                    if(now-lastMove>1450 && p==prev)
                    {
                        watchOrigin=watchStart=p;
                        interest=0;
                    }
                    return watchSeat;
                }
                // Rebuild from the escape direction. Small loops must never be replayed.
                watching=false;
                swatAt=-2000;
                path.Clear();
                atStart=false;
                double dx=p.X-watchSeat.X, dy=p.Y-watchSeat.Y;
                double scale=80*dpi/Math.Max(1,Distance(p,watchSeat));
                path.Add(new Point(p.X-(int)Math.Round(dx*scale),p.Y-(int)Math.Round(dy*scale)));
                if(path[0]==p) path[0]=new Point(p.X-80,p.Y);
            }
            return TrailTarget(p,area,dpi,radius,reset,now);
        }

        private Point Home(Point p,Rectangle area,int radius,double dpi)
        {
            // Keep the pointer clear even at the shortest follow distance.
            double offset=Math.Max(watchDistance*dpi,.72*ScaleSize)/Math.Sqrt(2);
            double dx=p.X+offset<=area.Right-radius ? offset : -offset;
            double dy=p.Y-offset>=area.Top+radius ? -offset : offset;
            return new Point(Limit(p.X+dx,area.Left+radius,area.Right-radius),
                Limit(p.Y+dy,area.Top+radius,area.Bottom-radius));
        }

        private long lastStride=-2000;
        private double stand;
        private bool atStart;
        private long sampleTime;
        private double tiptoe;
        private Point TrailTarget(Point p, Rectangle area, double dpi, int radius, bool reset, long now)
        {
            double length=options.FollowDistance*dpi;
            double lift=Math.Min(.115*ScaleSize,.17*length);
            // The release animation already carries the pet back to its seat.
            if(reset || (action==Pose.Tap && dropped && lastTick<=actionStart))
            {
                path.Clear();
                Point seat=Home(p,area,radius,dpi);
                double extension=1.45*length/Math.Max(1,Distance(p,seat));
                path.Add(new Point(p.X+(int)Math.Round((seat.X-p.X)*extension),
                    p.Y+(int)Math.Round((seat.Y-p.Y)*extension)));
                path.Add(p);
                sampleTime=now;
                tiptoe=0;
                atStart=true;
            }
            Point latest=path[path.Count-1];
            double step=Distance(p,latest)/dpi;
            if(step>=3)
            {
                atStart=false;
                // Measure over the trail segment so one-pixel mouse reports don't
                // alternate between walking and stopping. Freeze the offset at rest.
                double speed=1000*step/Math.Max(1,Math.Min(150,now-sampleTime));
                double slow=action==Pose.Idle && !Down ? 1-Ease((speed-30)/32) : 0;
                slow*=Ease(Math.Abs(p.X-latest.X)/(step*dpi));
                // Smooth the side offset over time as well as path length.
                double blend=Math.Min(step/(slow>tiptoe ? 14 : 8),Math.Max(1,now-sampleTime)/145.0);
                tiptoe+=(slow-tiptoe)*(1-Math.Exp(-blend));
                sampleTime=now;
                path.Add(p);
            }
            else if(atStart) return Home(latest,area,radius,dpi);
            else p=latest;

            // Average two points across a bend, preserving straight-line spacing.
            double nearX,nearY,farX,farY;
            SampleTrail(.55*length,out nearX,out nearY);
            SampleTrail(1.45*length,out farX,out farY);
            double unusedX,unusedY;
            int oldest=SampleTrail(1.45*50*dpi,out unusedX,out unusedY);
            if(oldest>0) path.RemoveRange(0,oldest);
            double tx=(nearX+farX)*.5, ty=(nearY+farY)*.5;
            // Bend around a reversal on the inside of the turn.
            double separation=Math.Sqrt((tx-p.X)*(tx-p.X)+(ty-p.Y)*(ty-p.Y));
            double arc=1-Ease(separation/length);
            // Use a section of the trail, not the last 3-pixel reversal, for the bend.
            double span=Math.Max(.55*length,1);
            tx+=arc*.82*length*(p.Y-nearY)/span;
            ty-=lift+arc*.82*length*(p.X-nearX)/span;
            // Sidestep alongside a slowly moving toy with the dot in front.
            tx+=(p.X-tx)*.68*tiptoe;
            ty+=(p.Y-.94*length-ty)*tiptoe;
            return FitTrail(p,area,radius,length,tx,ty);
        }

        private static Point FitTrail(Point p,Rectangle area,int radius,double length,double tx,double ty)
        {
            double edge=radius+length;
            double left=Ease((area.Left+edge-p.X)/edge), right=Ease((p.X-area.Right+edge)/edge);
            double top=Ease((area.Top+edge-p.Y)/edge), bottom=Ease((p.Y-area.Bottom+edge)/edge);
            tx+=(p.X+length-tx)*left+(p.X-length-tx)*right;
            ty+=(p.Y+length-ty)*top+(p.Y-length-ty)*bottom;
            return new Point(Limit(tx,area.Left+radius,area.Right-radius),Limit(ty,area.Top+radius,area.Bottom-radius));
        }

        // A moving support drives the swing. A sudden reversal supplies a larger
        // impulse than steady travel, and the vertical stretch settles separately.
        private void Swing(Point p, Rectangle area, int radius, double dpi, double dt,
            long now, ref int goalX, ref int goalY)
        {
            if(action==Pose.Drag)
            {
                Grip=p;
                double elapsed=Math.Max(.008,dt);
                // Filter pointer velocity in logical pixels per second. A hard
                // reversal of a sustained pull adds one turn in the release direction.
                double sx=Clamp((p.X-prev.X)/(dpi*elapsed),-2600,2600);
                double sy=Clamp((p.Y-prev.Y)/(dpi*elapsed),-2600,2600);
                double prior=Math.Sqrt(handX*handX+handY*handY);
                double raw=Math.Sqrt(sx*sx+sy*sy);
                if(prior>1050 && raw>1100 && sx*handX+sy*handY<-.8*prior*raw && now-flipStart>540)
                {
                    flipStart=now;
                    flipDirection=Math.Sign(Math.Abs(handX)>Math.Abs(handY) ? -handX : handY);
                }
                double filter=1-Math.Exp(-elapsed*30);
                handX+=(sx-handX)*filter;
                handY+=(sy-handY)*filter;
                double speed=Math.Sqrt(handX*handX+handY*handY);
                double impulse=Clamp(Math.Abs(speed-prior)/elapsed/24000,0,1);
                // The trailing direction takes over from gravity as speed builds.
                // Follow the shortest angular arc across the +/- pi boundary.
                double gravity=650-410*Ease((speed-340)/520);
                double aim=Math.Atan2(handX,gravity-handY);
                double force=Ease((speed-70)/1350);
                double delta=Angle(aim-tilt);
                SpringStep(ref tilt,ref swingV,tilt+delta,dt,17+7*force,.50+.22*force);
                tilt=Angle(tilt);
                double flip=Clamp((now-flipStart)/440.0,0,1);
                DragAngle=Angle(tilt+flipDirection*2*Math.PI*Ease(flip));
                double tension=.49*force+.16*impulse+.18*Clamp(Math.Abs(swingV)/14,0,1)
                    +.18*Math.Sin(Math.PI*flip);
                SpringStep(ref DragStretch,ref dragStretchV,Math.Min(.63,tension),dt,21,.49);
                DragStretch=Clamp(DragStretch,-.12,.68);
                double lift=Ease((now-actionStart)/135.0);
                double length=ScaleSize*(.98+.72*DragStretch)+4*dpi;
                double edge=Ease((p.Y+radius+length-area.Bottom)/length);
                double side=press.X<area.Left+area.Width*.5 ? 1 : -1;
                // Move around the grip on an arc. Blending opposite offsets
                // directly can collapse the tether through the pointer.
                double corner=Ease((radius+length-Math.Min(p.X-area.Left,area.Right-p.X))/length);
                double rest=-side*(Math.PI/2+corner*Math.PI/4);
                double direction=DragAngle+edge*Angle(rest-DragAngle);
                double tx=p.X-length*Math.Sin(direction), ty=p.Y+length*Math.Cos(direction);
                goalX=Limit(goalX+lift*(tx-goalX),area.Left+radius,area.Right-radius);
                goalY=Limit(goalY+lift*(ty-goalY),area.Top+radius,area.Bottom-radius);
            }
            else if(action==Pose.Tap && dropped)
            {
                double t=Clamp((now-actionStart)/530.0,0,1);
                double back=Ease((t-.23)/.63);
                double fall=ScaleSize*.26*Math.Pow(Math.Min(1,t/.31),2);
                goalX=Limit(goalX*back+releasePoint.X*(1-back),area.Left+radius,area.Right-radius);
                goalY=Limit(goalY*back+(releasePoint.Y+fall)*(1-back),area.Top+radius,area.Bottom-radius);
                SpringStep(ref DragAngle,ref swingV,0,dt,16,.57);
                SpringStep(ref DragStretch,ref dragStretchV,0,dt,21,.52);
            }
        }

        private int barTop;
        private double dock;
        internal bool Docked { get { return dock > .001; } }

        internal Point DisplayCenter(int feet)
        {
            if (!Docked) return Center;
            int floor = barTop - feet;
            // A quick trip to the taskbar must not pull a distant pet across the screen.
            int shift = (int)Math.Round(dock * Math.Min(2 * ScaleSize, floor - Center.Y));
            return new Point(Center.X, Math.Min(floor, Center.Y + shift));
        }

        internal void Tick(Point p, Rectangle area, double dpi, long now, Rectangle? workArea=null)
        {
            if(action==Pose.Dizzy && now<until)
            {
                double elapsed=Math.Min(.08,Math.Max(0,now-lastTick)*.001);
                lastTick=now;
                vx=vy=0;
                Clearance=1;
                Integrate(prev,now,dpi,elapsed,false,0,0);
                Frame=(int)(Phase*24);
                return;
            }
            bool recovered=action==Pose.Dizzy;
            if(recovered)
            {
                action=Pose.Idle;
                lastInput=lastMove=now;
                turnPoint=p;
                turns=0; travel=previousDx=previousDy=0;
                vx=vy=0;
            }
            ScaleSize = Math.Max(18, (int)Math.Round(options.Size * dpi));
            int radius = (int)Math.Ceiling(ScaleSize * .86);
            bool bottomBar=workArea.HasValue && workArea.Value.Bottom<area.Bottom;
            // Keep the entire sprite above docked bars, including split bodies
            // and rotating ears. The cursor still travels across the full monitor.
            if(workArea.HasValue)
            {
                Rectangle work=workArea.Value;
                int pad=(int)Math.Ceiling(ScaleSize*1.25)-radius;
                area=Rectangle.FromLTRB(work.Left+(work.Left>area.Left ? pad : 0),
                    work.Top+(work.Top>area.Top ? pad : 0),
                    work.Right-(work.Right<area.Right ? pad : 0),
                    work.Bottom-(work.Bottom<area.Bottom ? pad : 0));
            }
            bool reset = !positioned || (!recovered && (now - lastTick > 350 || !area.Contains(Center)));
            // Keep the sleep anchor fixed, so a deliberate slow move still wakes us.
            if(reset) { wakeAt=resumeAt=-2000; creepUntil=-1; Startle=0; }
            if(action==Pose.Tap && !Rebound && !dropped && Distance(p,tapPoint)>6*dpi)
            {
                resumeAt=now;
                // Match the height of the interrupted jump, then land on the next stride.
                double flight=Clamp(((now-actionStart)/630.0-.13)/.60,0,1);
                TapCarry=4*flight*(1-flight);
                action=Pose.Idle;
            }
            else if(action!=Pose.Idle || Down || now-resumeAt>=175) TapCarry=0;
            else TapCarry*=Math.Exp(-.015*Math.Max(0,now-lastTick));
            if(action==Pose.Sleep && p!=prev)
            {
                if(!reset && Distance(p,prev)<=3*dpi) p=prev;
                else { action=Pose.Idle; wakeAt=now; Startle=Ease((Distance(p,prev)/dpi-7)/30); }
            }
            if(now-wakeAt<120) Startle=Math.Max(Startle,Ease((Distance(p,prev)/dpi-7)/30));
            double wake=(now-wakeAt)*.001*(1+Startle);
            Wake=action==Pose.Idle && !Down ? Ease(wake/.28)*(1-Ease((wake-.28)/.36)) : 0;
            if(reset || Down || action!=Pose.Idle) returning=false;
            if(recovered)
            {
                // Discard the shake trail and seed the new path from the frozen position.
                watchDistance=options.FollowDistance;
                watching=true;
                watchSeat=Center;
                watchOrigin=watchStart=p;
                interest=0;
                swatAt=-2000;
                chaseStart=-5000;
                readyUntil=-1;
                tiptoe=0;
            }
            Point goal=Follow(p,area,dpi,radius,reset,now);
            lastGoal=goal;
            // Ignore the same dead zone for the idle timer as for the gaze.
            if(watching && action==Pose.Idle && !Down && interest==0 && Distance(p,prev)<=3*dpi) p=prev;
            int goalX=goal.X, goalY=goal.Y;
            if (reset)
            {
                x = goalX; y = goalY; vx = vy = 0;
                turnPoint = prev = p; positioned = true;
                lastInput = now;
            }
            double dt = Math.Min(.08, Math.Max(0, now - lastTick) * .001);
            lastTick = now;
            double fast=options.Speed==0 ? 23 : options.Speed==1 ? 36 : 50;
            double freq=Down ? 44 : fast;
            if (Down)
            {
                if (action!=Pose.Drag && Distance(p,press)>7*dpi) Play(Pose.Drag,now,0);
                else if(action==Pose.Idle && now-pressedAt>=435) Play(Pose.Hold,now,0);
            }
            double previousAngle=DragAngle;
            if(action==Pose.Drag || (action==Pose.Tap && dropped))
            {
                Swing(p,area,radius,dpi,dt,now,ref goalX,ref goalY);
                freq=action==Pose.Drag ? 94 : 46;
            }
            // A short elastic stop, with stronger damping for long jumps and drags.
            double gap = Math.Sqrt((x-goalX)*(x-goalX)+(y-goalY)*(y-goalY))/dpi;
            double damping = Down ? .98 : .62 + .36*Ease((gap-75)/145);
            if(recovered && gap>1)
            {
                returning=true;
                returnLimit=Math.Min(1350,520+.54*gap);
            }
            // A button press is still pursuit until the drag threshold is crossed.
            if((action==Pose.Idle || (action==Pose.Tap && !dropped)) && !watching && !returning)
            {
                // Ease into ordinary pursuit, but catch up across large screen jumps.
                double cruise=options.Speed==0 ? 13 : options.Speed==1 ? 17 : 24;
                if(RenderForm==8) cruise*=.86;
                if(RenderForm==5 || RenderForm==9) cruise*=1.09;
                double catchUp=Ease((gap-110)/240);
                // Finish the last steps before the standing pose plants both feet.
                if(p==prev) cruise*=1+.45*Ease((now-lastMove-32)/88.0);
                freq=cruise+(fast-cruise)*catchUp;
                damping=.89+.09*catchUp+.07*(options.Damping-1)*(1-catchUp);
            }
            Chase(p,now,reset,gap,ref freq,ref damping);
            if(returning)
            {
                // Accelerate on foot and brake over the remaining distance, even
                // if the target stays completely still. Limit travel per frame.
                double speed=Math.Sqrt(vx*vx+vy*vy)/dpi;
                speed=Math.Min(returnLimit,Math.Min(speed+3400*dt,Math.Sqrt(2*3400*gap)));
                double fraction=gap<.5 ? 1 : Math.Min(1,speed*dt/gap);
                vx=(goalX-x)*fraction/Math.Max(.001,dt);
                vy=(goalY-y)*fraction/Math.Max(.001,dt);
                x+=(goalX-x)*fraction;
                y+=(goalY-y)*fraction;
                if(fraction>=1) { returning=false; vx=vy=inputX=inputY=pace=0; }
            }
            else
            {
                if(watching) damping=Math.Max(damping,.89);
                SpringStep(ref x, ref vx, goalX, dt, freq, damping);
                SpringStep(ref y, ref vy, goalY, dt, freq, damping);
            }
            // Do not teleport the body when the mouse reverses or cuts across it.
            // Fade briefly if the pointer overtakes the pet, then let the spring catch up.
            double near = Math.Sqrt((x-p.X)*(x-p.X)+(y-p.Y)*(y-p.Y)) / ScaleSize;
            Clearance = watching ? 1 : .35 + .65 * Ease((near-.18)/.36);
            Center = new Point(Limit(x, area.Left + radius, area.Right - radius), Limit(y, area.Top + radius, area.Bottom - radius));
            if(action==Pose.Drag)
            {
                // A screen boundary can displace the body from its free swing.
                // Follow the visible cord, keeping inertia separate from the constraint.
                double margin=Math.Min(Math.Min(x-area.Left,area.Right-x),Math.Min(y-area.Top,area.Bottom-y));
                double contact=Ease((radius+.45*ScaleSize-margin)/(.45*ScaleSize));
                double atBottom=Ease((p.Y+radius+ScaleSize-area.Bottom)/ScaleSize);
                double weight=Math.Max(contact,atBottom)*Ease((now-actionStart)/135.0);
                if(weight>0)
                {
                    double axis=Math.Atan2(p.X-Center.X,Center.Y-p.Y);
                    // Below the usable floor, the feet brace instead of tipping over.
                    axis+=atBottom*(Clamp(axis,-1.04,1.04)-axis);
                    double target=DragAngle+weight*Angle(axis-DragAngle);
                    DragAngle=Angle(previousAngle+Clamp(Angle(target-previousAngle),-18*dt,18*dt));
                }
            }
            // Blend the visual contact point without disturbing the spring or cursor trail.
            if(bottomBar)
            {
                barTop=workArea.Value.Bottom;
                double range=Math.Max(ScaleSize,options.FollowDistance*dpi);
                double target=Ease(1+(p.Y-barTop+4*dpi)/range);
                if(action==Pose.Drag || dropped && action==Pose.Tap) target=0;
                if(reset) dock=target;
                else dock+=(target-dock)*(1-Math.Exp(-dt*22));
                if(dock<.001) dock=0;
            }
            else dock=0;
            if (action==Pose.Spin) AdvanceRoll(now);
            else if (now>=until) action=Pose.Idle;
            int pointerDX=p.X-prev.X, pointerDY=p.Y-prev.Y;
            if (p != prev)
            {
                lastMove = lastInput = now;
                if (!Down && !watching && !returning && action == Pose.Idle) Shake(p, now, dpi);
                prev = p;
            }
            if (action!=Pose.Spin) Tuck=0;
            if (!Down && action == Pose.Idle && now - lastInput >= options.SleepMs) Play(Pose.Sleep, now, 0);
            // Hold the stance, not the feet's walking cycle. Nearby play and
            // sensor jitter must not start another sit/stand transition.
            if(reset || Down || action!=Pose.Idle) lastStride=-2000;
            else if(!watching && (returning || now<creepUntil || (Center!=goal && Math.Abs(vx)+Math.Abs(vy)>14*dpi)))
                lastStride=now;
            stand=1-Ease((now-lastStride-480)/530.0);
            Pose previous=Animation;
            Animation = action;
            if (action == Pose.Idle && (returning || stand>.05 || !watching && (now - lastMove < 100 || Math.Abs(vx) + Math.Abs(vy) > 95 * dpi)))
            {
                // Keep the last facing on planted feet, including pixel sprites.
                if((Math.Abs(vx)<10*dpi || (!returning && stand>.05 && now-lastMove>100)) &&
                    (previous==Pose.Left || previous==Pose.Right))
                    Animation=previous;
                else Animation=vx<0 ? Pose.Left : Pose.Right;
            }
            Integrate(p, now, dpi, dt, reset,pointerDX,pointerDY);
            if(action==Pose.Copy)
            {
                double close=Ease((until-now)/390.0);
                SpringStep(ref SplitCount,ref splitVelocity,1+(Copies-1)*close,dt,28,.83);
                SplitCount=Clamp(SplitCount,1,6);
                SplitKick=Math.Sin(Math.PI*Clamp((now-lastSplit)/260.0,0,1));
                Phase=now-actionStart<350 ? .3*(now-actionStart)/350.0 : .3+.7*(1-close);
            }
            if (action == Pose.Idle)
                Frame = Animation==Pose.Idle ? (int)(now*24/2100%24) : (int)(Beat*24/(2*Math.PI))%24;
            else if (action==Pose.Spin)
                Frame=(int)(Phase*24)%24;
            else if (until == long.MaxValue)
                Frame = (int)((now - actionStart) * 24 / (action == Pose.Sleep ? 2150 : 1050) % 24);
            else
                Frame = (int)Math.Min(23, (now - actionStart) * 24 / (until - actionStart));
        }
    }
}
