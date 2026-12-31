using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DittoDesktop
{
    // Character space uses +Y up and +Z forward. The head has its own
    // orientation and pitch. The camera looks down on the ground plane.
    internal sealed partial class Rig : IDisposable
    {
        const double PI=Math.PI;
        const int Lilac=0xd391f4;
        private readonly Volume volume = new Volume();
        internal bool Sticker=true;
        private double tailSide, tailUp, earLag, plant, special;
        private bool dropping;
        private double gallop, strideFlex, stand, rise, prepare, swat, swatX, swatY;
        private int pawSide;
        private Vec contact;
        private double Time,Beat,Walk,Run,Lift,Curl,Spring,Flop,Turn;
        private double tuckHead, twitch, alert, prone, supine, sideRest;
        private double yaw, headAngle, pitch, roll, stretch, widen, squash, bob, jump, flatten;
        private double yawn, shrink, p, gaze, expression, wink;
        private int id;
        private Pose pose;
        private Vec ox,oy,oz,origin,baseX,baseY,baseZ,root;
        private Vec faceX,faceY,faceZ,faceTop;
        private double separation, curve;
        private bool hasFace;
        static double Clamp(double a){ return Math.Max(0,Math.Min(1,a)); }
        static double Ease(double t){t=Clamp(t);return t*t*(3-2*t);}
        static double Pulse(double x,double t,double width)
        {
            double q=(x-t)/width; return Math.Exp(-q*q);
        }
        private Vec Rotate(double x,double y,double z)
        {
            double v=y*Math.Cos(pitch)-z*Math.Sin(pitch);
            double u=y*Math.Sin(pitch)+z*Math.Cos(pitch);
            double a=x*Math.Cos(yaw)+u*Math.Sin(yaw);
            double b=-x*Math.Sin(yaw)+u*Math.Cos(yaw);
            double h=v*Math.Cos(.20)-b*Math.Sin(.20);
            double d=v*Math.Sin(.20)+b*Math.Cos(.20);
            return new Vec(a*Math.Cos(roll)+h*Math.Sin(roll),(-h*Math.Cos(roll)+a*Math.Sin(roll))*(1-.28*sideRest),d);
        }
        private void Body(){ox=baseX;oy=baseY;oz=baseZ;origin=root;}
        private void Head(double pivotY,double pivotZ=0)
        {
            double lie=prone+supine+gallop;
            double a=headAngle*(1-lie), c=Math.Cos(a),s=Math.Sin(a);
            double look=gaze-.36*(pose==Pose.Spin ? pitch-2*PI*p : pitch);
            // Recline the whole bear and keep the chin aligned with the chest.
            look+=(.06*prone-pitch-look)*prone+(.37-look)*supine;
            look+=(-pitch-.04+.06*Math.Cos(Beat)-look)*gallop;
            ox=baseX*c-baseZ*s;
            Vec front=baseX*s+baseZ*c;
            oy=baseY*Math.Cos(look)+front*Math.Sin(look);
            oz=front*Math.Cos(look)-baseY*Math.Sin(look);
            if(prone>0)
            {
                double turn=.78*prone;
                Vec right=ox;
                ox=right*Math.Cos(turn)-oz*Math.Sin(turn);
                oz=right*Math.Sin(turn)+oz*Math.Cos(turn);
                double tilt=-.17*prone;
                right=ox;
                ox=right*Math.Cos(tilt)+oy*Math.Sin(tilt);
                oy=oy*Math.Cos(tilt)-right*Math.Sin(tilt);
            }
            origin=root+(baseY-oy)*pivotY+(baseZ-oz)*pivotZ;
            if(prone>0) origin+=new Vec(0,-prone*(id==1 ? 3.4 : 5.4),0);
        }
        private Vec Project(double x,double y,double z) {return origin+ox*x+oy*y+oz*z;}
        // Offset the end of an attached limb in screen space as the body turns.
        private void Reach(ref double x,ref double y,ref double z,double limit)
        {
            if(prepare+swat<=0) return;
            bool forepaw=id==2 || id==5 || id==9;
            // Raise the front paw clear of the chest before reaching out.
            // The tongue winds up sideways, without the wrist's lifting motion.
            if(id==10) y+=1.1*prepare;
            else y+=4.4*prepare+4*swat*(1-swat)+(forepaw ? 4*swat : 0);
            x+=pawSide*1.4*prepare;
            z+=(forepaw ? 9 : 4)*swat+1.6*prepare;
            Vec tip=Project(x,y,z);
            // A dot crossing the face mid-swing must not pull the arm through the body.
            double aimX=id==10 ? swatX : pawSide*Math.Max(5,pawSide*swatX);
            if(id==10)
            {
                // Sweep around the cheek when the dot is directly overhead.
                double above=Ease((-swatY-2)/12)*(1-Ease(Math.Abs(swatX)/14));
                aimX+=pawSide*above*(4+14*(1-swat));
            }
            double dx=aimX-tip.X, dy=swatY-tip.Y;
            double reach=swat*Math.Min(1,.74*limit/Math.Max(1,Math.Sqrt(dx*dx+dy*dy)));
            // Undo the pose scale as well as rotation, including squash on impact.
            x+=reach*(dx*ox.X+dy*ox.Y)/(widen*widen);
            y+=reach*(dx*oy.X+dy*oy.Y)/(stretch*stretch);
            z+=reach*(dx*oz.X+dy*oz.Y)/widen;
            contact=Project(x,y,z);
        }
        private void Ball(int color,double x,double y,double z,double rx,double ry,double rz,double softness=1.0)
        {
            volume.Egg(color,Project(x,y,z),ox*rx,oy*ry,oz*rz,softness*shrink);
        }
        private void Limb(int color,double x,double y,double z,double r1,double ex,double ey,double ez,double r2,double softness=.8)
        {
            double k=shrink*Math.Min(1,stretch+.12);
            volume.Tube(color,Project(x,y,z),r1*k,Project(ex,ey,ez),r2*k,softness*k);
        }
        private void Face(double x,double eyeY,double frontZ,double halfGap=5,double curveRadius=12)
        {
            faceTop=Project(x,eyeY,frontZ);faceX=ox;faceY=oy;faceZ=oz;
            separation=halfGap;curve=curveRadius;hasFace=true;
        }
        private Vec Skin(double x,double y)
        {
            double curvature=curve-Math.Sqrt(Math.Max(.01,curve*curve-x*x-y*y*.73));
            return faceTop+faceX*x+faceY*y-faceZ*curvature;
        }
        private void Stroke(int color,double x,double y,double x1,double y1,double r,double a=1)
        {
            double side=(x1+x)*.5/curve;
            double facing=faceZ.Z+faceX.Z*side+faceY.Z*(y+y1)*.5/curve;
            if(facing<-.05*shrink) return;
            double fade=Clamp(.38+2.2*facing/shrink);
            double radius=r*shrink*fade;
            volume.Mark(color,Skin(x,y),Skin(x1,y1),radius,a*(.86+.14*stretch),(id==0?5.2:2.4)*shrink);
        }
        private void Expression()
        {
            if(!hasFace) return;
            int ink=id==10?0xfff3ff:Sticker?(id==9?0xffd66b:0x221c27):0x2f183b;
            double g=separation, r=Sticker?1.08:id==0?1.03:1.06;
            double lid=Math.Max(wink,Math.Max(Curl,flatten));
            double happy=expression;
            for(int s=-1;s<=1;s+=2)
            {
                double x=s*g;
                if(pose==Pose.Dizzy && p<.83)
                {
                    for(int k=0;k<13;k++)
                    {
                        double t=k*.615,a=k*.12;
                        Stroke(ink,x+a*Math.Cos(t),a*Math.Sin(t),x+(a+.12)*Math.Cos(t+.615),(a+.12)*Math.Sin(t+.615),.43);
                    }
                }
                else if(lid>.58||happy>.53)
                {
                    double h=happy>.53?.92:-.54;
                    Stroke(ink,x-1.48,-.04,x,h,.63);
                    Stroke(ink,x,h,x+1.48,-.04,.63);
                }
                else
                {
                    Stroke(ink,x,0,x,0,r,(Sticker?1.05:1.16)-.94*lid);
                    if (lid<.25&&!Sticker) Stroke(0xfff6fe,x-.32,.4,x-.32,.4,.275);
                }
                if((id==0||id==6)&&!Sticker)
                    Stroke(0xff8bba,x+s*1.18,-1.86,x+s*3.25,-1.86,.69,.93);
            }
            if(pose==Pose.Bubble&&p<.84)
            {
                Stroke(ink,0,-3.2,0,-3.2,1.37);Stroke(0xff8fad,0,-3.2,0,-3.2,.67);return;
            }
            if (yawn>.16)
            {
                Stroke(ink,0,-3.6,0,-3.6,1.1+.56*yawn,.48+1.17*yawn);
                Stroke(0xff869a,-.54,-4.1-yawn*.7,.54,-4.1-yawn*.7,.44);
                return;
            }
            if(happy>.35)
            {
                for(int k=0;k<10;k++)
                {
                    double t=k/9.0, w=(1-t*t)*g*.86;
                    Stroke(ink,-w,-2.4-t*3.25,w,-2.4-t*3.25,.59);
                }
                Stroke(0xff869a,-1.62,-4.38,1.62,-4.38,.75);
            }
            else
            {
                double rest=prone+supine+sideRest;
                g*=1-.53*rest;
                double arc=pose==Pose.Dizzy?-1:1.26-Curl*.54-.34*rest;
                for(int k=-6;k<6;k++)
                {
                    double a=k/6.0,b=(k+1)/6.0;
                    double down=(Sticker?4.03:3.72)+flatten*2.1+.65*Curl-1.48*rest;
                    Stroke(ink,g*1.09*a,-down+arc*a*a,g*1.09*b,-down+arc*b*b,Sticker?.58:.62);
                }
            }
        }

        private void Ditto()
        {
            double stride=Math.Sin(Beat), swing=Math.Cos(Beat);
            double heave=Walk*(.83+.53*Run);
            double ripple=Math.Sin(Time*3.1)*.34+.53*Walk*Math.Cos(Beat-.5);
            double sink=flatten*2+Curl*2.6;
            // The belly and foot pads settle first. Their support alternates left/right.
            Ball(Lilac,0,11.1,0,14.15,10.9,11.65,6);
            Ball(Lilac,-.4,5.9,1,14.78,5.8,10.75+Run*1.8,5);
            for(int s=-1;s<=1;s+=2)
            {
                double step=s*stride*heave;
                double up=Math.Max(0,s*swing)*heave;
                Ball(Lilac,s*(11.75+flatten*2+step*.45),4.55+up*2.65+Lift*1.55,
                    -.65+step*4.25-Lift,6.3,4.56,7.15,5.6);
                Ball(Lilac,s*7.2,4.2+up,.75-step*3.1,6.65,4.18,8.2,5.6);
            }
            Ball(Lilac,-.6,4.11+.22*ripple,7.08,7.65,4.54,5.21,4.6);
            // Head lobes ripple out of phase with the base. The contour is purposefully asymmetric.
            double crown=20.1+special*1.6*Math.Sin(Time*11)+Flop*.65+heave*.22-sink-1.45*tuckHead+1.24*alert;
            double sway=.65*Turn+1.87*Walk*Math.Sin(Beat-.44)+(Sticker?.65*Math.Sin(Time*1.9):0);
            Ball(Lilac,sway*.4,14.1,0,13.55,10.85,9.8,7.5);
            Head(12);
            Ball(Lilac,sway,crown-.8,.13,12.35,8.05,9.58,6.4);
            Ball(Lilac,sway-3.36,crown+3.06+ripple,-.46,6.6,6.15,7.43,4.75);
            Ball(Lilac,sway+5.43,crown+1.8-ripple,-.4,6.15,5.81,7.45,4.22);
            Face(sway,crown+.3,10.5,5.36,14.4);
            Body();
            for(int s=-1;s<=1;s+=2)
            {
                double wave=Math.Sin(Time*2.85+s*1.46);
                double beat=heave*s*stride;
                double up=Lift*(1+.12*s)+.06*wave;
                double ex=s*(14.01+1.45*Walk+.58*wave+1.07*up-1.46*Curl);
                double ey=16.35-1.94*s+8.8*up+1.8*beat+1.4*Flop-6.6*Curl-4*flatten;
                if(Sticker)ey+=.68*wave-1.22*s+beat*.78;
                double ez=1.54-beat*5.15+2.2*up-2.3*Run+3.6*Curl;
                if(s==pawSide) Reach(ref ex,ref ey,ref ez,14);
                double width=4.55-.24*s;
                Limb(Lilac,s*8.5,14.5,0,6.45,ex,ey,ez,width,5.0);
                Ball(Lilac,ex,ey,ez,width,4.46+.36*Flop,5.26,1.8);
            }
        }

        private void Shape(double scale,double dx,double dy,double rotation)
        {
            hasFace=false;shrink=scale;
            double save=yaw;
            yaw+=rotation;
            baseX=Rotate(widen*scale*(1+.09*supine-.08*sideRest),0,0);
            baseY=Rotate(0,stretch*scale,0);
            baseZ=Rotate(0,0,Math.Sqrt(widen)*scale*(1-.19*supine-.12*prone));
            // Place feet on the ground while standing and rotate through the centre during a roll.
            double anchor=14.6-dy-jump-bob-15*stretch*scale;
            if(pose==Pose.Drag || dropping) anchor+=15*(stretch-1)*(dropping ? 1-Ease(p/.24) : 1);
            anchor+=prone*5.6+supine*4.1+sideRest*4.2;
            // As the legs fold, transfer weight onto the forearms before the chin lands.
            anchor+=gallop*(1.5+.7*strideFlex)-4*prone*(1-prone)-6*supine*(1-supine)-2*sideRest*(1-sideRest);
            root=new Vec(dx,anchor,0)-baseY*(15-rise);
            Body();
            if(id==0) Ditto();
            else if(id==1||id==5||id==6) BuildA(id);
            else if(id>=2&&id<=4) BuildB(id);
            else if(id==10) Shellder();
            else BuildC(id);
            Expression();
            yaw=save;
        }

        private void PoseFor(Motion m)
        {
            id=m.RenderForm;pose=m.Animation;p=m.Phase;dropping=m.Dropping;
            Time=m.Time;Beat=m.Beat;
            special=pose==Pose.Idle ? m.Signature : 0;
            double strideWeight=1-m.FootPlant;
            Walk=Clamp(m.Walk)*strideWeight;
            Run=Clamp(m.Run)*strideWeight;
            Spring=m.Spring;Flop=m.Flop;Turn=m.Turn;Curl=Clamp(m.Curl);
            yaw=m.Yaw;headAngle=m.HeadYaw-m.Yaw;
            pitch=m.Pitch+.04*Curl;roll=.22*Turn+.085*Walk*Math.Sin(Beat);
            // The body settles before the chin. An occasional ear flick breaks the breathing cycle.
            tuckHead=Ease((Curl-.22)/.78);
            twitch=tuckHead*(Pulse(Time%5.8,2.06,.086)+.58*Pulse(Time%5.8,2.32,.09));
            alert=m.Wake*(1-Walk)*(1-m.Air);
            double breath=(1-Curl)*(.5*Math.Sin(Time*3.23)+.5*Math.Sin(Time*2.59+.38))
                +Curl*(Math.Sin(Time*1.92)+.16*Math.Sin(Time*3.84));
            gaze=-.055+.041*breath+.035*Math.Cos(Time*1.93);
            wink=Pulse(Time%4.17,.87,.062)+Pulse(Time%7.29,4.3,.056);
            double drive=Walk*(.45+.55*Run);
            double hop=Math.Pow(.5+.5*Math.Cos(Beat*2),2);
            jump=0;bob=(id==0?4.4:3.6)*drive*hop + .18*Walk;
            if(id==0)
            {
                // Keep the face and the opposing arm swings visible in profile.
                double side=Clamp(m.Walk)*Math.Sin(yaw);
                yaw-=.61*side;
                headAngle-=.15*side;
                pitch+=.12*Run*Math.Sin(Beat*2-.6);
                roll+=.055*Walk*Math.Sin(Beat-.6);
            }
            // Lift the torso independently of planted feet.
            bool moving=pose==Pose.Idle || pose==Pose.Left || pose==Pose.Right;
            stand=moving && !m.Dropping ? Ease(m.Walk*1.65)*(1-Curl) : 0;
            rise=0;
            if(id==10) bob=Walk*(2.5+2.25*Run)*(.5-.5*Math.Cos(Beat*2));
            if(stand>0 && id!=0 && id!=10)
            {
                bool four=id==2 || id==5 || id==9;
                pitch-=Walk*(four || id==8 ? .085+.16*Run : .055+.085*Run);
                if(id==5 || id==9)
                {
                    // One flight per bound, with the head leading the shoulders.
                    double fly=Math.Max(0,SpineExtension(-.36));
                    bob=4.6*fly*fly;
                    pitch+=Run*(.11*Math.Cos(Beat+.24)-.04);
                    gaze-=.09*Run*Math.Cos(Beat-.12);
                }
                roll-=.055*Walk*Math.Sin(Beat);
                if(id!=5 && id!=9) bob*=Run*(id==8 ? .35 : four ? .65 : 1);
                double height=id==8 ? 7.6 : id==9 ? 4.35 : id==5 ? 3.25 :
                    id==2 ? 2.1 : id==7 ? 1.7 : id==6 ? 2.2 : 3.1;
                double weight=(id>=2 && id<=4 ? -1 : 1)*Math.Cos(2*Beat);
                if(id==5 || id==9) weight=weight*(1-Run)-Run*Math.Sin(Beat);
                rise=stand*(height*(1-.16*Run)+strideWeight*weight*(id==8 ? .69 : .58));
            }
            bool fox=id==5 || id==9;
            squash=.094*Spring+(.038+.024*Curl)*breath-(id==0?.35:fox?.18:.27)*Curl;
            if(id==0) squash+=Walk*(.055+.044*Run)*Math.Cos(2*Beat-.44);
            flatten=expression=Lift=0;
            pitch+=(fox?.035:.21)*Curl-.16*alert;
            roll-=(fox?.06:.14)*Curl;
            headAngle-=.27*tuckHead;
            gaze+=(fox?.12:.18)*tuckHead-.13*alert;
            squash+=.13*alert;
            // Fold the limbs first, then lower the shoulder line. Reverse on waking.
            double settle=Ease((Curl-.06)/.90);
            prone=m.CanGallop ? settle : 0;
            gallop=m.CanGallop && moving ? Run*(1-prone) : 0;
            plant=moving && !m.Down ? Clamp(m.Brake)*Walk : 0;
            earLag=m.EarLag*m.Energy;
            tailSide=Math.Tanh(m.TailSide)*(1-Curl);
            tailUp=Math.Tanh(m.TailUp)*(1-Curl);
            strideFlex=0;
            if(gallop>0)
            {
                strideFlex=SpineExtension();
                double flight=Math.Max(0,SpineExtension(-.36));
                bob+=(4.6*flight*flight-bob)*gallop;
                pitch+=(1.15+.10*Math.Cos(Beat+.24)-pitch)*gallop;
                rise*=1-gallop;
                squash*=1-.74*gallop;
                roll*=1-.62*gallop;
            }
            supine=id==8 ? settle : 0;
            sideRest=(id==6 || id==7) ? settle : 0;
            double lie=prone+supine;
            if(lie+sideRest>0)
            {
                squash+=(.01+.018*breath-squash)*lie;
                squash+=(-.02+.018*breath-squash)*sideRest;
                yaw+=(prone*(-1.15-yaw)+supine*(1.04-yaw)+sideRest*(-.15-yaw));
                pitch+=prone*(1.54-pitch)+supine*(-1.57-pitch)+sideRest*(-.14-pitch);
                roll+=lie*(0-roll)+sideRest*((id==6 ? -1.0 : -.92)-roll);
                headAngle*=1-sideRest;
                gaze-=sideRest*.11;
            }
            yawn=pose==Pose.Idle ? Clamp(m.Yawn) : 0;
            if (pose==Pose.Idle || pose==Pose.Left || pose==Pose.Right)
            {
                jump+=14*m.Air+14.2*m.TapCarry;
                squash+=m.Squish+.15*yawn;
                roll+=.24*Math.Sin(yaw)*m.Air;
                wink=Math.Max(wink,Math.Max(yawn,-m.Squish*2.3));
                Lift=.9*m.Air+.85*m.TapCarry;
                double weight=id==8 ? 1.26 : fox ? .82 : 1;
                double brace=m.Brake*weight;
                pitch+=(.17-.11*gallop)*brace-.09*m.Gather;
                squash-=(id==0 ? .21 : .12)*(brace+m.Gather);
                bob*=1-.52*brace;
                headAngle+=.19*m.Curiosity*m.LookX;
                roll+=.09*m.Curiosity*m.LookX;
                squash-=.075*m.Curiosity+.08*m.Prepare;
                gaze+=.12*m.Gather;
                gaze+=.45*m.LookY;
                jump+=4*m.Wake*m.Startle;
                pitch+=.10*m.Curiosity;
                headAngle+=.10*m.LookX;
            }
            prepare=moving ? m.Prepare : 0;
            swat=moving ? m.Swat : 0;
            // A tentative paw lift is not a strike and never triggers a miss.
            if(moving && id!=10 && m.Miss<.01 && m.Swat<.01 && m.Prepare<.01 && m.Curiosity>.01)
                prepare=.33*m.Curiosity;
            pawSide=prepare>m.Prepare ? (m.LookX<0 ? -1 : 1) : m.PawSide;
            swatX=m.ReachX;
            swatY=m.ReachY;
            if(moving && m.Miss>0)
            {
                // One last effort, then a puzzled head tilt. Feet stay put.
                double effort=swat*m.Miss;
                roll+=pawSide*(.16*effort-.17*m.Miss*(1-swat));
                pitch+=.11*m.Miss;
                headAngle+=pawSide*.25*m.Miss;
                wink=Math.Max(wink,.86*effort);
                squash-=.09*effort;
                gaze-=.14*m.Miss;
            }
            if(moving && swat>0)
            {
                yaw*=1-.48*swat;
                headAngle*=1-.32*swat;
            }
            if (pose==Pose.Idle)
            {
                roll+=.096*m.LookX+pawSide*(.13*swat-.08*prepare);
                squash+=.052*prepare-.078*swat;
                gaze+=.105*swat;
                Lift+=.15*prepare;
                jump+=12*m.IdleHop;
                switch(id)
                {
                    case 0: squash-=.30*special; roll+=.09*special*Math.Sin(Time*10); break;
                    case 1: headAngle-=.22*special; break;
                    case 3: headAngle+=.87*special; yaw+=.52*special; gaze-=.12*special; break;
                    case 5: pitch+=.21*special; gaze+=.14*special*Math.Sin(Time*15); headAngle+=.33*special; break;
                    case 6: jump+=5*special; squash+=.14*special; break;
                    case 7: jump+=5*special; pitch+=.25*special; headAngle-=.38*special; break;
                    case 8: yawn=Math.Max(yawn,.7*special); break;
                    case 9: headAngle+=.30*special*Math.Sin(Time*4); break;
                }
                roll+=.41*m.IdleLean;
                headAngle+=.45*m.IdleLean;
                squash+=.25*m.IdleStretch;
                Lift=Clamp(Lift+m.IdleStretch+.8*m.IdleHop);
                expression=Lift;
                wink=Math.Max(wink,Clamp(-m.IdleStretch*1.55));
            }
            if (pose==Pose.Drag || m.Dropping)
            {
                double hold=m.Dropping ? 1-Ease(p/.42) : Ease(p/.155);
                double land=m.Dropping ? Pulse(p,.345,.078) : 0;
                double bounce=m.Dropping ? Pulse(p,.56,.12) : 0;
                double flutter=Math.Sin(Time*14);
                Walk=Run=bob=0;
                double sway=Math.Sin(m.DragAngle);
                yaw=yaw*(1-hold)+.26*sway;
                headAngle=-.42*sway;
                roll=m.DragAngle+.045*hold*flutter;
                pitch=-.17*hold+.14*land;
                gaze=-.19*hold;
                Lift=hold*(.57+.24*flutter);
                Flop+=hold*(.38*flutter-.67*sway);
                squash=.13*hold+m.DragStretch-.32*land+.16*bounce;
                jump=6.8*bounce;
                wink=Math.Max(wink,land);
                expression=.85*bounce;
            }
            else if (pose==Pose.Tap)
            {
                double flight=Clamp((p-.13)/.60);
                double up=4*flight*(1-flight);
                double energy=m.Rebound?.68:1;
                jump=energy*up*14.2+1.75*Pulse(p,.885,.059);
                squash+=energy*(-.22*Pulse(p,.094,.069)+.13*Pulse(p,.21,.075)-.18*Pulse(p,.753,.057)+.065*Pulse(p,.86,.057));
                Lift=Ease((p-.1)/.19)*(1-Ease((p-.57)/.24));
                expression=Lift;gaze-=Lift*.15;
                roll+=.13*Math.Sin(p*PI*2)*up;
            }
            else if(pose==Pose.Hold)
            {
                flatten=Ease(p/.18);squash-=flatten*(.45+.02*Math.Sin(p*11));pitch*=.26;
            }
            else if(pose==Pose.Spin)
            {
                // Curl around the body centre and roll over the crown, close to the ground.
                double tuck=m.Tuck, angle=2*PI*p;
                yaw+=(1.05-yaw)*tuck;
                headAngle*=1-tuck;
                pitch=pitch*(1-tuck)+angle;
                roll*=1-tuck;
                bob*=1-tuck;
                double contact=Math.Pow(.5+.5*Math.Cos(angle-2.25),2);
                squash=squash*(1-tuck)-tuck*(.085+.105*contact);
                jump=tuck*(1.5+2.1*contact);
                Lift=tuck;
                wink=Math.Max(wink,contact*tuck);
            }
            else if(pose==Pose.Dizzy)
            {
                roll+=.32*Math.Sin(p*PI*7)*(1-p*.74);
                yaw+=.65*Math.Sin(p*PI*5);
                headAngle+=.31*Math.Cos(p*PI*6);
                squash-=.21*Pulse(p,.64,.16);
            }
            else if(pose==Pose.Bubble)
            {
                Lift=.38*Math.Sin(PI*p);jump=9*Math.Sin(PI*p);
                roll+=.22*Math.Sin(PI*2*p);squash-=.07*Math.Sin(p*PI);
            }
            else if(pose==Pose.Morph)
            {
                squash-=.32*Pulse(p,.28,.1);squash+=.16*Pulse(p,.67,.08)-.14*Pulse(p,.84,.07);
                yaw+=PI*2*Ease((p-.2)/.57);
                jump=7.7*Pulse(p,.55,.19); Lift=.58*Pulse(p,.63,.25);
            }
            stretch=Math.Max(.4,1+squash);
            if(id==1||id==5||id==9) stretch=Math.Min(stretch,pose==Pose.Drag || m.Dropping ? 1.58 : (55-jump-bob)/(41.0+rise));
            widen=Math.Min(1.33,1/Math.Sqrt(stretch))+(id==6 ? .21*special : 0);
        }

        internal void Draw(Graphics g,Motion m,int size,bool effects)
        {
            PoseFor(m);
            double split=pose==Pose.Copy?Ease(Math.Min(p,1-p)/.285):0;
            double melt=pose==Pose.Morph?Pulse(p,.46,.115):0;
            double bubble=pose==Pose.Bubble?Ease(Math.Min(p,1-p)/.2):0;
            double scale=1-.39*split-.76*melt-.24*bubble;
            double copies=pose==Pose.Copy ? Math.Max(1,m.SplitCount) : 1;
            double extra=Clamp((copies-2)/4);
            double separationX=split*(13.5+6*extra+3*m.SplitKick)*Ease(copies-1);
            scale*=1-.35*extra;
            volume.Begin(Sticker?Math.Min(616,Math.Max(232,(int)(size*5.4))):Math.Min(528,Math.Max(176,(int)(size*4.5))));
            if (split>.01)
            {
                // A new body grows from its neighbour while the ring fans out.
                double count=Math.Max(2,copies);
                for(int i=0;i<Math.Ceiling(count);i++)
                {
                    double a=i*2*PI/count;
                    double growth=i==0 ? 1 : Ease(copies-i);
                    if(growth<.02) continue;
                    double spread=separationX*growth;
                    double lift=spread*Math.Sin(a)+split*(1.5+2*Math.Sin(7*m.Time+a));
                    Shape(scale*growth,spread*Math.Cos(a),lift,.4*split*Math.Cos(a));
                }
            }
            else Shape(scale,swat*5.4*Math.Tanh(swatX/18),-swat*4.7*Math.Tanh(swatY/18),0);
            if(id==0) volume.Settle(1.85*scale);
            bool grounded=pose!=Pose.Drag && (!m.Dropping || p>.24);
            Bitmap image=Sticker?volume.PaperFinish(id,grounded):volume.Finish();
            GraphicsState state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.ScaleTransform(size/36f,size/36f);
            if(!Sticker && grounded)
            {
                if(split<=.01) Shadow(g,0,scale,jump+bob);
                else for(int i=0;i<Math.Ceiling(copies);i++)
                {
                    double a=i*2*PI/Math.Max(2,copies);
                    double growth=Ease(copies-i);
                    if(growth>.02) Shadow(g,separationX*Math.Cos(a)*growth,scale*growth,Math.Max(0,separationX*Math.Sin(a)));
                }
            }
            if(pose==Pose.Drag && effects)
            {
                double dx=(m.Grip.X-m.Center.X)*36.0/m.ScaleSize;
                double dy=(m.Grip.Y-m.Center.Y)*36.0/m.ScaleSize;
                double distance=Math.Sqrt(dx*dx+dy*dy);
                double alpha=Ease(p/.14)*Ease((distance-18)/12)*(1-Ease((distance-74)/18));
                if(alpha>.02)
                {
                    float ex=(float)(dx*(1-7/distance)),ey=(float)(dy*(1-7/distance));
                    using(Pen rim=new Pen(Color.FromArgb((int)(223*alpha),255,255,255),3.6f))
                    using(Pen cord=new Pen(Color.FromArgb((int)(245*alpha),155,103,196),1.65f))
                    using(Brush bead=new SolidBrush(Color.FromArgb((int)(255*alpha),248,186,64)))
                    {
                        float bend=(float)(6*Math.Sin(m.DragAngle));
                        foreach(Pen pen in new[]{rim,cord})
                            g.DrawBezier(pen,0,0,ex*.36f+bend,ey*.33f,ex*.8f+bend,ey*.75f,ex,ey);
                        g.DrawEllipse(rim,ex-2,ey-2,4,4);
                        g.FillEllipse(bead,ex-2.7f,ey-2.7f,5.4f,5.4f);
                    }
                }
            }
            g.DrawImage(image,new Rectangle(-44,-44,88,88),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
            Accents(g,effects,bubble,melt);
            if(id==10 && effects && m.Miss>.02) SweatDrop(g,m.Miss);
            if(swat>.84 && m.Miss==0 && m.TouchesPointer(contact.X,contact.Y) && effects)
            {
                double flash=Ease((swat-.84)/.16);
                Star(g,contact.X+3*pawSide,contact.Y-4,3.2*flash,Color.Gold);
                Star(g,contact.X-2*pawSide,contact.Y-5,1.7*flash,Color.White);
            }
            g.Restore(state);
        }
        internal void Preview(Graphics g,int species, double heading, int width, double step=0, double speed=0)
        {
            Options options=new Options {FormIndex=species};
            Motion m=new Motion(options);
            m.Yaw=m.HeadYaw=heading;
            m.Beat=step; m.Walk=speed; m.Run=speed*.6;
            m.Time=2; Draw(g,m,width,true);
        }
        public void Dispose(){volume.Dispose();}
    }
}
