using System;
using System.Drawing;

namespace DittoDesktop
{
    internal sealed partial class Motion
    {
        internal double Time, Phase, Beat, Walk, Run, Yaw, HeadYaw, Pitch, Spring, Turn, Flop, Curl, Clearance;
        // Walk holds the torso up. Fade the last stride independently so
        // neither foot stays in the air while the pet waits to sit.
        internal double FootPlant;
        internal bool Rebound, Resting;
        internal double TailSide, TailUp, EarLag, Brake, Gather, Curiosity;
        private double earV, brakeV, lastBodySpeed;
        private long pushOff=-1000;
        private double tailSideV, tailUpV;
        private double walkV, runV, yawV, headV, pitchV, springV, turnV, flopV, curlV;
        private double pace, heading, envelope, oldSpeed, oldElevation, inputX, inputY;
        private long nextRest, gestureAt;
        private int gesture = -1;
        private double hopV, leanV, stretchV;
        internal double IdleHop, IdleLean, IdleStretch, Signature;
        internal double Energy { get { return .70+.30*options.Activity; } }
        private bool signatureTurn=true;

        // Leave the initial glance and the sleep transition free of other gestures.
        private void IdleGesture(long now, double dt, bool reset)
        {
            if (reset)
            {
                gestureAt = 0;
                signatureTurn=true;
                IdleHop = IdleLean = IdleStretch = hopV = leanV = stretchV = 0;
            }
            int interval=options.IdleRate==0 ? 6200 : options.IdleRate==1 ? 3200 : 2100;
            bool quiet=action==Pose.Idle && !Down && now-lastInput >= (options.IdleRate==2 ? 2800 : 4200);
            if (!quiet) gestureAt = 0;
            else if (now-lastInput < options.SleepMs-2500 && (gestureAt == 0 || now-gestureAt >= interval))
            {
                gestureAt = now + random.Next(100,750);
                gesture=signatureTurn ? 4 : random.Next(4);
                signatureTurn=!signatureTurn;
            }
            double t = quiet ? Clamp((now-gestureAt)/1550.0,0,1) : 0;
            double wave = Math.Sin(Math.PI*t);
            double weight = wave*wave;
            double poseWeight=gesture==4 && quiet && gestureAt>0 ? weight*Energy : 0;
            if(reset || action!=Pose.Idle || Down) Signature=0;
            else Signature+=(poseWeight-Signature)*(1-Math.Exp(-dt*23));
            double hop = 0, lean = 0, stretch = 0;
            switch (gesture)
            {
                case 0: // Two bounces with a softer second landing.
                    hop = Math.Max(0,Math.Sin(4*Math.PI*t-1.6))*(1-.35*t);
                    stretch = .5*hop-.42*weight;
                    break;
                case 1: lean = weight*Math.Sin(4*Math.PI*t); break;
                case 2: stretch = weight; lean = -.4*weight; break;
                case 3: stretch = -.75*weight; lean = .8*weight; break;
            }
            SpringStep(ref IdleHop,ref hopV,hop*Energy,dt,32,.74);
            SpringStep(ref IdleLean,ref leanV,lean*Energy,dt,24,.78);
            SpringStep(ref IdleStretch,ref stretchV,stretch*Energy,dt,26,.75);
            if (quiet && t>0 && t<1) Resting=false;
        }

        static double Clamp(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
        static double Ease(double t) { t=Clamp(t,0,1);return t*t*(3-2*t); }
        static double Angle(double a) { return Math.Atan2(Math.Sin(a),Math.Cos(a)); }

        // An exact damped oscillator. dt is measured in seconds, independent of display refresh.
        static void SpringStep(ref double v, ref double dv, double target, double dt, double f, double damping)
        {
            double d = v-target, k=f*damping, w=f*Math.Sqrt(1-damping*damping);
            double decay = Math.Exp(-k*dt), a = Math.Cos(w*dt), b = Math.Sin(w*dt)/w;
            v = target + decay*(d*a+(dv+k*d)*b);
            dv = decay*(dv*a-(f*f*d+k*dv)*b);
        }

        internal void Integrate(Point p, long now, double dpi, double dt, bool reset, int dx, int dy)
        {
            Time = now*.001;
            Phase = action==Pose.Spin ? rollTurns-Math.Floor(rollTurns) : until == long.MaxValue ? Math.Max(0,now-actionStart)*.001 : Clamp((double)(now-actionStart)/Math.Max(1,until-actionStart),0,1);
            if (reset)
            {
                LookX=LookY=lookVX=lookVY=0;
                TailSide=TailUp=tailSideV=tailUpV=0;
                EarLag=earV=Brake=brakeV=Gather=lastBodySpeed=Curiosity=0;
                pushOff=-1000;
                Yaw = HeadYaw = -.18; heading = 0;
                yawV=headV=walkV=runV=pitchV=springV=turnV=flopV=curlV=0;
                pace=Walk=Run=Pitch=Spring=Turn=Flop=Curl=envelope=oldSpeed=oldElevation=inputX=inputY=0;
            }

            bool play=watching && !passing && !returning && action==Pose.Idle && !Down;
            if(watching && !passing) dx=dy=0;
            double focus=play ? interest*(1-Ease((now-lastMove-350)/1100.0)) : 0;
            Curiosity+=(focus*(.5+.5*Math.Sin(Time*4.3))-Curiosity)*(1-Math.Exp(-dt*10));
            double radius=Math.Max(14,options.FollowDistance*(1-.34*focus))*dpi;
            SpringStep(ref LookX,ref lookVX,focus*Clamp((p.X-x)/radius,-1,1),dt,17,.94);
            double down=action==Pose.Idle && !Down && !watching ? tiptoe*(1-Ease((now-lastMove-180)/650.0)) : 0;
            // Follow a fast pass above the head without starting a full-body turn.
            double overhead=action==Pose.Idle && !Down && !returning && !reset
                ? Ease((y-p.Y)/radius)*(1-Ease(Math.Abs(p.X-x)/radius))*
                    (1-Ease((y-p.Y-radius)/radius))*Ease(Math.Abs(dx)/(250*dpi*Math.Max(.006,dt)))
                : 0;
            SpringStep(ref LookY,ref lookVY,Math.Max(overhead,Math.Max(down,focus))*Clamp((p.Y-y)/radius,-1,1),dt,17,.94);
            double follow=returning ? 1 : 1-Math.Exp(-dt*19);
            double driveX=returning ? vx : dx/Math.Max(dt,.006);
            double driveY=returning ? vy : dy/Math.Max(dt,.006);
            inputX+=(driveX/dpi-inputX)*follow;
            inputY+=(driveY/dpi-inputY)*follow;
            double speed=Math.Sqrt(inputX*inputX+inputY*inputY);
            double distance = Math.Sqrt((x-p.X)*(x-p.X)+(y-p.Y)*(y-p.Y))/dpi;
            double activity = returning ? 1 : 1 - Ease((now-lastMove-80)/225.0);
            bool locomotion = action == Pose.Idle;
            if (speed>18 && (activity>0 || speed>150))
            {
                // In screen space, up means away from us. Unwrap before filtering across ±pi.
                double aim = Math.Atan2(inputX,inputY);
                heading += Angle(aim-heading) * (1-Math.Exp(-dt*40));
            }
            if (speed>50 || activity>.4) nextRest = now+700;
            Resting = now > nextRest && Math.Abs(headV)+Math.Abs(yawV)<.3 && Math.Abs(curlV)<.1;
            double speed01 = Clamp(speed/920,0,1);
            double chase = 1-Ease((now-chaseStart-250)/160.0);
            // Smooth the travelling speed across mouse reports and turns. Footfall
            // frequency rises continuously even while the stride is lengthening.
            double bodySpeed = Math.Sqrt(vx*vx+vy*vy)/dpi;
            bool pursuing=locomotion && !Down && !watching && !returning && chase==0;
            if(pursuing && speed>145 && bodySpeed<150 && pace<45 && now-pushOff>700 && now-lastStride<120)
                pushOff=now;
            double start=(now-pushOff)*.001;
            Gather=pursuing ? Ease(start/.065)*(1-Ease((start-.065)/.115)) : 0;
            double decel=(lastBodySpeed-bodySpeed)/Math.Max(dt,.006);
            double stop=pursuing ? Ease((decel-300)/1900)*Ease(lastBodySpeed/240) : 0;
            SpringStep(ref Brake,ref brakeV,stop,dt,27,.82);
            lastBodySpeed=bodySpeed;
            double travelSpeed=locomotion && (returning || !watching) ? Math.Min(1100,.18*speed+.82*bodySpeed) : 0;
            if(returning) pace=travelSpeed;
            else pace+=(travelSpeed-pace)*(1-Math.Exp(-dt*(travelSpeed>pace?22:29)));
            double weight=locomotion ? Ease((pace-4)/23)*(.53+.47*Ease((pace-20)/60))*(1-chase) : 0;
            if(locomotion && !Down)
            {
                weight=Math.Max(weight,stand*Ease((now-chaseStart-185)/110.0));
            }
            SpringStep(ref Walk,ref walkV,weight,dt,24,.88);
            if(reset || !locomotion || Down) FootPlant=0;
            else if(now-lastStride<35) FootPlant=Math.Max(0,FootPlant-dt/.12);
            else FootPlant=Math.Max(FootPlant,Ease((now-lastStride-35)/205.0));
            double stride=Walk*(1-FootPlant);
            // Give the forepaws time to plant before the first bound.
            double runTarget=CanGallop ? Ease((pace-155)/225) : Ease((pace-160)/320);
            SpringStep(ref Run,ref runV,locomotion?runTarget*(1-chase):0,dt,returning ? 24 : CanGallop ? 13 : 18,CanGallop ? .94 : .85);
            // Phase follows ground travel; the pose can ease out after footfall.
            double ground=locomotion ? Math.Min(1100,bodySpeed) : pace;
            double rate=.80+3.65*(1-Math.Exp(-(.75*ground+.25*pace)/(335*Math.Sqrt(options.Size/36.0))));
            // Shorter steps under braking bring the hind feet forward.
            rate*=1+.24*Brake;
            if(RenderForm==8) rate*=.84;
            if(RenderForm==5 || RenderForm==9) rate*=1.06;
            Beat = (Beat + dt * 2*Math.PI*rate*Ease(Walk/.48)*Ease(ground/24)) % (2*Math.PI);

            double curious = locomotion && !Down ? Ease((speed-4)/12)*(1-Ease((speed-20)/35))*activity : 0;
            double targetWeight=locomotion?Math.Max(chase,Ease((speed-7)/48)*activity*(1-.78*curious)):0;
            envelope += (targetWeight-envelope)*(1-Math.Exp(-dt*(targetWeight>envelope?28:11)));
            bool active = envelope>.21;
            double rest = (.24*Math.Sin(Time*1.14)+.12*Math.Sin(Time*2.18))*(1-focus);
            if (distance>5) rest += action==Pose.Spin ? -.24 : .24*Clamp((p.X-x)/(dpi*32),-1,1);
            // Look back toward the pointer, then stretch before settling down.
            double idle = (now-lastInput)*.001;
            double glance = action==Pose.Idle && !Down ? Ease((idle-2.6)/.32)*(1-Ease((idle-3.48)/.55)) : 0;
            // Track tiny movements with the face and glance back after landing.
            double checkBack=Ease((now-chaseStart-380)/170.0)*(1-Ease((now-chaseStart-830)/350.0));
            if (action==Pose.Idle && !Down) glance=Math.Max(glance,Math.Max(.8*curious,checkBack));
            IdleGesture(now,dt,reset);
            if (reset) Yawn=yawnV=0;
            double remaining=options.SleepMs*.001-idle;
            double sleepy=action==Pose.Idle && !Down ? Ease((2.05-remaining)/.68)*(1-Ease((.85-remaining)/.74)) : 0;
            SpringStep(ref Yawn,ref yawnV,sleepy,dt,16,.85);
            rest += (Clamp((p.X-x)/ScaleSize,-1,1)*1.24-rest)*glance;
            if (action==Pose.Sleep) rest=-1.05;
            if (action!=Pose.Idle) rest *= .45;
            // Foot placement can finish before the next mouse report. Keep the
            // travel direction until the stance relaxes into a seated pose.
            double facing=Math.Max(envelope,Ease(stand*1.65));
            if (facing<.01 && speed<14 && chase==0) heading=Yaw;
            double requested = Yaw+Angle(rest-Yaw)*(1-facing)+Angle(heading-Yaw)*facing;
            // Eyes anticipate the cursor; the torso takes the bend on its own path.
            double travelYaw=Math.Atan2(vx,vy);
            double bend=Clamp(Angle(travelYaw-heading),-.95,.95);
            double align=envelope*Ease((bodySpeed-30)/110)*(1-chase);
            double delta = action==Pose.Spin ? Angle(requested-Yaw) : Clamp(Angle(requested-Yaw+.68*align*bend),-1.12,1.12);
            double lead=pursuing ? Clamp(Angle(heading-travelYaw),-.8,.8)*align : 0;
            double headDelta = Angle(requested+.78*LookX+.26*lead-HeadYaw);
            if(play) delta=Clamp(delta+.32*LookX*focus,-1.12,1.12);
            if (Math.Abs(headDelta)>2.65 && headDelta*delta<0) headDelta += 2*Math.PI*Math.Sign(delta);
            SpringStep(ref HeadYaw,ref headV,HeadYaw+headDelta,dt,active?26:13,.79);
            SpringStep(ref Yaw,ref yawV,Yaw+delta,dt,active?(action==Pose.Spin?17:16):10,action==Pose.Spin?.77:.86);
            Yaw=Angle(Yaw);
            HeadYaw=Yaw+Clamp(Angle(HeadYaw-Yaw),-.66,.66);
            SpringStep(ref Turn,ref turnV,Clamp(yawV*.075,-1,1),dt,22,.62);

            double earForce=locomotion && !Down ? (1-Ease(Curl))*(.76*Turn+.48*Brake-.35*Gather+.19*stride*Math.Sin(Beat*2)) : 0;
            SpringStep(ref EarLag,ref earV,earForce,dt,19,.38);
            double bounce = Math.Cos(Beat*2);
            double launch = Clamp((speed01-oldSpeed)/Math.Max(.01,dt)*.075,-1,1);
            oldSpeed = speed01;
            if(CanGallop || RenderForm==5 || RenderForm==9)
            {
                // A loose tip trails the stride and swings outward on a turn.
                // Braking lifts it, then the underdamped spring settles on its own.
                double awake=locomotion && !Down ? 1-Ease(Curl) : 0;
                double flick=Math.Pow(Math.Max(0,Math.Cos(Time*1.61)),8)*Math.Sin(Time*12.88);
                double side=(1-stride)*(.76*Math.Sin(Time*2.88)+.60*flick)
                    +stride*.81*Math.Sin(Beat-.46)-Turn*1.1+.42*LookX;
                double up=(1-stride)*(.57*Math.Sin(Time*2.88-.92)+.65*flick)
                    +stride*.86*Math.Sin(Beat+.68)-1.45*launch+.55*Prepare+.88*Brake-.45*Gather;
                SpringStep(ref TailSide,ref tailSideV,awake*side,dt,15+5*Run,.53);
                SpringStep(ref TailUp,ref tailUpV,awake*up,dt,15+6*Run,.44);
            }
            else TailSide=TailUp=tailSideV=tailUpV=0;
            double stress = (stride*.30+Run*.18)*bounce + launch*1.03*(1-chase);
            if (action==Pose.Tap && !dropped) stress += Phase<.13 ? -.9 : Phase<.42 ? 1 : Phase<.73 ? .1 : Phase<.86 ? -1 : .22;
            if (action==Pose.Hold) stress=-.8;
            SpringStep(ref Spring,ref springV,stress,dt,28,.48);
            double elevation = stride*Math.Sin(Beat*2) + Spring*.62;
            double force = (elevation-oldElevation)/Math.Max(dt,.012);
            oldElevation=elevation;
            SpringStep(ref Flop,ref flopV,Clamp(.06*force+.38*launch,-1,1),dt,22,.4);
            SpringStep(ref Pitch,ref pitchV,.26*Run+.11*stride+.26*launch+.08*Spring-.23*glance-.32*IdleStretch-.34*Yawn,dt,19,.55);
            SpringStep(ref Curl,ref curlV,action==Pose.Sleep ? 1 : 0,dt,action==Pose.Sleep ? 4.9 : 11+8*Startle,.88);
        }
    }
}
