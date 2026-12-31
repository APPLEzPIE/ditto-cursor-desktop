using System;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        private void BuildA(int species)
        {
            Body();
            if (species == 1) APika();
            if (species == 5) AEevee();
            if (species == 6) APuff();
            Body();
        }

        // The foot travels back against the ground and lifts only on the return arc.
        private void AStep(int side, out double swing, out double lift)
        {
            double swingPhase = side * Math.Sin(Beat);
            double rising = Math.Max(0, side * Math.Cos(Beat));
            swing = Walk * swingPhase;
            lift = Walk * rising * rising * (3 - 2 * rising);
        }

        // Work in the ground plane as the torso tips forward. The hind feet
        // stay under the hips, while the hands reach ahead before taking weight.
        private void PlacePaw(int side,bool rear,double pad,ref double x,ref double y,ref double z)
        {
            double blend=gallop+prone;
            if(blend<=0) return;
            double phase=PawPhase(side,rear);
            double lift=Math.Max(0,Math.Cos(phase));
            double drive=Walk*gallop;
            double step=drive*Math.Sin(phase)*(id==4 ? 4.7 : 5.6);
            double span=(rear ? -1 : 1)*(8.3+1.4*strideFlex);
            if(!rear) step+=(2.6-step)*plant;
            double height=pad+(rear ? .15 : 1.55)*prone+drive*lift*lift*3.6*(rear ? 1 : 1-plant);
            double reach=span+step+(rear ? -1.6 : 5.2)*prone;
            double angle=1.15*gallop+1.54*prone;
            double c=Math.Cos(angle),s=Math.Sin(angle);
            double h=height-15+(1.5+.7*strideFlex)*gallop+5.6*prone;
            // Interpolate above the floor, not along an arc through the belly.
            double forward=rear ? blend : Ease(blend);
            x+=(side*(rear ? 5.8 : 5.1+1.6*prone)-x)*blend;
            h=(y-15)*(1-forward)+h*forward;
            reach=z*(1-blend)+reach*blend;
            y=15+h*c+reach*s;
            z=-h*s+reach*c;
        }

        // Counter the body pitch around the joint so toes stay level and the flame rises.
        private void LevelJoint(double x,double y,double z)
        {
            double angle=1.15*gallop+1.54*prone;
            if(angle==0) return;
            Vec pivot=Project(x,y,z);
            oy=baseY*Math.Cos(angle)-baseZ*Math.Sin(angle);
            oz=baseY*Math.Sin(angle)+baseZ*Math.Cos(angle);
            origin=pivot-ox*x-oy*y-oz*z;
        }

        private void APika()
        {
            const int sun = 0xFFDA42, cocoa = 0xA55832, ink = 0x452E39, ruby = 0xFF4E52;
            double wag = (1-Curl)*(1-Walk)*2.65+4.9*tailSide+.85*Walk*Math.Sin(Beat-.32);
            double rootWag=.84*Math.Sin(Time*2.7)*(1-Curl)+Walk*Math.Sin(Beat)-Turn;
            double drop = Flop * 1.9 - 3 * Run - 5 * Curl-16*prone;
            double sweep = -11 + 15*prone - 5.3*Walk*(1-gallop) - 3 * Run + 5*gallop - Spring * 1.2;

            // The brown root, thin elbow and broad lightning blade lag at different rates.
            drop-=gallop*(19.5+1.6*SpineExtension(.55));
            // Lift in the vertical plane as the spine tips from walking to running.
            drop+=5.4*tailUp*Math.Cos(1.15*gallop);
            sweep-=5.4*tailUp*Math.Sin(1.15*gallop)+1.9*tailSide;
            double elbow=sweep-4.4*gallop+1.6*tailSide;
            Limb(cocoa, 2, 6, -5, 1.5, 8 + rootWag * .7, 7.7, -9, 1.4);
            Limb(cocoa, 8 + rootWag * .7, 7.7, -9, 1.4, 6 + rootWag, 10, -10, 1.2);
            Limb(sun, 6 + rootWag, 10, -10, 1.5, 13 + wag * .6, 12 + drop * .28, elbow, 1.9);
            Limb(sun, 13 + wag * .6, 12 + drop * .28, elbow, 1.9,
                10 + wag * .7, 15 + drop * .48, sweep+1.7*gallop, 2.25);
            Limb(sun, 10 + wag * .7, 15 + drop * .48, sweep+1.7*gallop, 2.35,
                16 + wag, 20.2 + drop, sweep - 1, 3.1);
            Limb(sun, 15.8 + wag, 20 + drop, sweep - 1, 3,
                16.5 + wag, 24 + drop, sweep - 1.5, .65);
            Limb(sun, 14 + wag, 18.5 + drop, sweep - 1, 2.7,
                18.7 + wag, 17.6 + drop, sweep - 1, .65);

            Ball(sun, 0, 9, -.5+1.85*prone, 10.1, 8.85, 8.65+.65*prone, 2.1);
            Ball(sun, 0, 13.2, .35, 9.1, 8.4, 7.9, 2);
            for (int stripe = 0; stripe < 2; stripe++)
                Ball(cocoa, 0, 9.1 + stripe * 3.8, -8.53 + stripe * .98, 5.6, 1.05, 1.02, .25);

            for (int s = -1; s <= 1; s += 2)
            {
                double step, up;
                AStep(s, out step, out up);
                double footY = 1.9 - rise + up * (3.6 + 1.6 * Run) + Lift * (1.7 - s * .7);
                double footZ = 2.5 + .95*prone + (4.2 + 2.2 * Run) * step + 2.3 * Lift;
                double fx = s * (7.1 + Lift * 1.5);
                PlacePaw(s,true,1.9,ref fx,ref footY,ref footZ);
                Limb(sun, s * 6, 6.5, -.1, 3.55, fx, footY + .3, footZ, 1.8, 1.7);
                LevelJoint(fx,footY,footZ);
                Ball(sun, fx, footY, footZ + .4, 3.6, 1.88, 3.95);
                for (int k = -1; k <= 1; k++)
                    Ball(sun, fx + s * (k * 1.32 + .6), footY - .25, footZ + 3.55 - k * k * .36,
                        .93, .84, 1.1, .38);

                Body();
                // A broad open stance relaxes into a running arm swing.
                double wave = Math.Sin(Time * 3.1 + s * .87);
                double palmY = 15.8 + 1.05 * wave + 6.8 * Lift - stand * 5.2 - step * 2.7 - 6 * Curl;
                double palmX = s * (14.85 - stand * 3.65 + .6 * wave - 7 * Curl);
                palmY+=14.2*prone;
                palmX+=s*1.4*prone;
                double palmZ = 3.4 + 5 * Curl + 2*prone - step * (5.5 + 2.4 * Run) - .7 * Lift;
                if(s>0)
                {
                    palmX+=(8-palmX)*special;
                    palmY+=(20+1.4*Math.Sin(Time*13)-palmY)*special;
                    palmZ+=(9-palmZ)*special;
                }
                PlacePaw(s,false,2.2,ref palmX,ref palmY,ref palmZ);
                if(s==pawSide) Reach(ref palmX,ref palmY,ref palmZ,12);
                Limb(sun, s * 7.3, 11.8+5*gallop, 1.5, 3.05, palmX, palmY, palmZ, 2.1, 1.6);
                if(gallop>.45) Ball(sun,palmX,palmY,palmZ,2.65*gallop,3.15*gallop,2.15*gallop);
                for (int k = -1; k <= 1; k++)
                    Limb(sun, palmX + s * k * .93, palmY + .7, palmZ, .9,
                        palmX + s * (k * 1.26 + .5), palmY + 2.21 - k * k * .45 - stand,
                        palmZ + .13 - step, .51, .38);
            }

            root+=baseY*(gallop*(4.8+strideFlex))-baseZ*(2.5*gallop);
            Head(15+7.3*prone+5.2*gallop, 1.3+.2*(prone+gallop));
            Ball(sun, 0, 20.2, 1.5, 10.95, 8.75, 9.5, 2.3);
            Ball(sun, 0, 18.6, 2, 11.45, 6.5, 9.3, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                double bend = special*3*Math.Sin(Time*14+s*1.7)+s*earLag*2.3 + Flop * 1.85 + .43 * Math.Sin(2.3 * Time + s) - Run * 1.3 - Curl * 5;
                bend+=1.2*twitch*s+2.4*prone;
                double tx = s * (13.5 - bend * .52 - 1.3 * Lift) - Turn * 2.3;
                double ty = 36 + bend + s * Turn * 1.1 - (s<0 ? 2 : -2)*prone;
                double tz = -1 - Run * 6.7 - 2.8*gallop + s * Flop * 1.4 + .8 * Math.Sin(Time * 2 + s);
                double mx = .63 * tx + s * 2.33;
                double my = 26 + (ty - 26) * .56;
                Limb(sun, s * 5.7, 25, 1, 2.14, mx, my, .56 * tz, 2.27, 1.2);
                Limb(ink, mx + .24 * s, my + .31, .56 * tz, 2.16, tx, ty, tz, .47, .32);
                Ball(ruby, s * 8.25, 19.1, 7.73, 2.28, 2.35, 1.8, .2);
            }
            Face(0, 21.8, 10.85, 4.62, 12.9);
        }

        private double PawPhase(int side, bool rear)
        {
            // Longer support than swing at a walk. At speed, gather each pair
            // with a small lead instead of landing both feet on the same frame.
            double phase=Beat+(rear ? PI+.83-.64*Run : 0)
                +(side<0 ? PI*(1-Run)+.62*Run : 0);
            return phase+(.31-.49*Run)*Math.Sin(phase);
        }

        // Signed separation of the fore and hind pairs, using the same timing as the paws.
        private double SpineExtension(double lag = 0)
        {
            double front = Math.Sin(PawPhase(1, false) - lag) + Math.Sin(PawPhase(-1, false) - lag);
            double rear = Math.Sin(PawPhase(1, true) - lag) + Math.Sin(PawPhase(-1, true) - lag);
            return .25 * stand * Ease(Run) * (front - rear);
        }

        private void AEevee()
        {
            const int honey = 0xD68B52, chocolate = 0x714032, milk = 0xFFF0CA, chestnut = 0xBC693B;
            double wag = 4.6*tailSide + Walk*1.1*Math.Sin(Beat-.51) - .85*Turn;
            double raised = 4.2*tailUp + .92 * Flop - Run * 3.5 + Lift - Curl * 5;
            double stretchBack = SpineExtension();
            double gather = Math.Max(0, -stretchBack);
            double back = stand * (2.7 + .35 * Run) + 1.24 * stretchBack;
            double chest = stand * (2.12 + .42 * Run) + .94 * stretchBack;
            double tail = SpineExtension(.57);
            double x = 11.3 + wag - 3 * stand, y = Math.Max(5.6, 13.4 + raised + 2.4 * stand - tail);
            double z = -12.8 - 3 * Run - 1.7 * back + 1.4 * (stretchBack - tail);
            // Wrap the brush around the flank as the chin comes to rest.
            x+=3.1*Curl;
            y-=3.6*Curl;
            z+=11*Curl;
            Limb(honey, .8, 7, -6.7 - back, 2.12, x, y, z, 5.5, 1.75);
            Limb(honey, x, y, z, 5.35, x + 2.75-3*Curl, y + 4-4*Curl, z - 1+7*Curl, 4.13, 1.65);
            Limb(milk, x + 2.7-3*Curl, y + 4.45-4*Curl, z - 1+7*Curl, 4.3, x + 4-11*tuckHead+2.1*tailSide, y + 10-11*Curl+1.8*tailUp, z - 2.4+17*tuckHead+2.6*tailUp, .52, 1);
            Limb(milk, x + 2.2-3*Curl, y + 4.2-4*Curl, z + 1.6+5*Curl, 2.65, x + 1.4-3*Curl, y + 1, z + 2.17+7*Curl, .56);
            Ball(honey, 0, 8.2 + 1.18 * gather - .27 * stretchBack, -2.6 - .4 * back, 8.35, 7.6 - 1.03 * stand, 9.15 + back, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                // Stagger contacts at a walk, gather the paws at a gallop.
                for (int pair = -1; pair <= 1; pair += 2)
                {
                    double pace = PawPhase(s, pair < 0);
                    double swing = Math.Sin(pace) * Walk;
                    double rising = Math.Max(0, Math.Cos(pace));
                    double lift = Walk * rising * rising;
                    double reach = (pair > 0 ? 5.25 + chest : -3.8 - 2.7 * stand - back) + swing * (3.35 + Run * 1.75 - 1.1 * gather);
                    double wrist = 1.96 - rise + lift * (2.55 + .45 * Run) + (pair > 0 ? 6.2 : .75) * Lift;
                    double paw = s * (pair > 0 ? 4.1 + Lift * 2.7 : 7.8 - stand * 2.35);
                    if (pair > 0)
                    {
                        reach+=(7.7+chest-reach)*plant;
                        wrist+=(1.96-rise-wrist)*plant;
                        reach += Lift * 5 + Curl * 5.5;
                        if(s==pawSide) Reach(ref paw,ref wrist,ref reach,19);
                        Limb(honey, s * 4.9, 10.35, 4 + chest, 3.02, paw, wrist + .53, reach, 2.46, .92);
                    }
                    else
                    {
                        Ball(honey, s * 5.8, 5.3 + lift, -4.35 - stand - back, 4.45 - .52 * stand, 4.45, 5.26 - stand, 1.5);
                        double hock = -5 - back - stand * (3.2 - swing * 1.7);
                        double hockX = s * 6.2 + (paw - s * 6.2) * stand;
                        double ankle = 5.3 + lift - stand * (3.3 - lift - .68 * gather);
                        Limb(honey, s * 6.2, 5.3 + lift, -5 - back, 3.02, hockX, ankle, hock, 3.02 - .51 * stand, 1);
                        Limb(honey, hockX, ankle, hock, 3.02 - .51 * stand, paw, wrist + .59, reach, 2.55, 1);
                    }
                    Ball(honey, paw, wrist, reach + .65, 2.9, 1.94, 3.32);
                }
            }
            // Carry the ruff and head forward together as the back unfolds.
            root += baseZ * (chest+3.9*tuckHead) - baseY * (6.55*tuckHead+.46*Walk*Math.Cos(Beat*2-.65));
            Body();
            // Overlapping ruff tufts wrap all the way round the neck.
            Ball(milk, 0, 12.45, .85, 10.4, 4.8, 10.3, 1.55);
            for (int k = 0; k < 9; ++k)
            {
                double angle = k * 2 * Math.PI / 9, a = Math.Sin(angle), b = Math.Cos(angle);
                double f = .6 * Math.Sin(Time * 3 + k * .9) + Flop * .58;
                Limb(milk, 7.25 * a, 12.2 - b + f, 1.3 + 7.55 * b, 3.32,
                    11.3 * a, 10.2 - 3.3 * b + f, 1.2 + 9.4 * b, .8, 1.2);
            }

            Head(13.6, 2.1);
            Ball(honey, 0, 21, 2.5, 10.85, 8.55, 9.15, 1.72);
            Ball(honey, 0, 19, 2.76, 11.4, 6.7, 9.1, 1.86);
            for (int s = -1; s <= 1; s += 2)
            {
                double fold = special*3.4*Math.Sin(Time*12+s*1.4)+s*earLag*2.6 + 1.6 * Flop + .58 * Math.Sin(Time * 2.4 + s * 1.8) - 4.9 * Curl - 2.5 * Run;
                fold+=s*twitch*1.7+alert*3.3+prepare*s*pawSide*1.75+1.14*Run*Math.Sin(Beat-.83);
                double ex = s * (15.5 - fold * .4) - Turn * 1.85;
                double ey = 36.6 + fold - Turn * s * 1.5;
                double ez = -.8 - 5.7 * Run - s * Turn * 2.25 - .8 * Spring;
                double mx = ex * .55 + s * 3, my = (ey + 23.8) * .5, mz = .5 * ez + .9;
                Limb(honey, s * 6.1, 23.8, 1.6, 2.42, mx, my, mz, 3.85, 1.6);
                Limb(honey, mx, my, mz, 3.85, ex, ey, ez, .52, 1.18);
                Limb(chocolate, s * 7.27, 25.43, 3.85, 1.24, mx, my, mz + 2.35, 2.32, .57);
                Limb(chocolate, mx, my, mz + 2.35, 2.32, ex * .85 + .15 * mx, ey * .85 + my * .15,
                    ez + 1.25, .33, .42);
            }
            for (int k=-1; k<=1; k++)
                Limb(honey, k * 2.3, 27.4, 5.2, 1.7, k * 2.9 + .9 - Turn, 30.6 - k * k + .5 * Flop, 4, .41, 1);
            Ball(chestnut, 0, 28.25, 3, 1.9, .91, 1.1);
            Face(0, 21.58, 11.76, 4.8, 13);
            root -= baseZ * chest;
        }

        private void APuff()
        {
            const int pink = 0xFFABC9, blush = 0xFF82AB, curl = 0xFFB9D5, inner = 0x623A56;
            Ball(pink, 0, 15.56, 0, 14.42, 13.65, 13.47, 1.8);
            for (int s = -1; s <= 1; s += 2)
            {
                double step, lift;
                AStep(s,out step,out lift);
                double footY = 1.85 - rise + (3.5 + 1.8 * Run) * lift + Lift * (2.3 - s);
                double footZ = 2.65 + step * (4.1 + 2 * Run) + Lift * 3.2;
                footY+=(.85-s*1.7)*sideRest;
                footZ-=.7*sideRest;
                double footX = s * (6.9 + Lift * 2.2 - .46 * step - .35*sideRest)+2*sideRest;
                Limb(pink, s * 5.9, 6.8, 1.6, 2.65,
                    footX, footY + .37, footZ, 1.46, 1.15);
                Ball(pink, footX, footY, footZ, 3.55, 1.85, 4.34, 1.3);
                double sway = .53 * Math.Sin(Time * 3.1 + s) - step * 2.5;
                double px=s*(12.3+Lift*3.8-Curl*4.4-2*sideRest);
                double py=10.63+sway+Lift*10.2+Curl+1.8*sideRest-s*3.2*sideRest;
                double pz=7.84-step*3.7+Curl*2.9+1.6*sideRest;
                if(s==pawSide) Reach(ref px,ref py,ref pz,13);
                Limb(pink, s * 11.65, 14 + sway * .35, 5.9, 2.43, px,py,pz,1.7,.59);
            }

            Head(15.56);
            for (int s = -1; s <= 1; s += 2)
            {
                double tipX = s * (13.3 + .36 * Flop + Curl * .55) - .7 * Turn;
                double tipY = 30.7 + .61 * Flop + s * Turn - 2.8 * Curl;
                double tipZ = .9 - 2.9 * Run;
                Limb(pink, s * 8.76, 24.38, .45, 4.65, tipX, tipY, tipZ, .9, 1.44);
                Limb(inner, s * 9.8, 25.7, 3.28, 2.14, tipX * .91, tipY - 1.61, tipZ + 1.44, .45, .25);
                Ball(blush, s * 8.5, 15.9, 10.63, 1.66, .73, .85, .38);
            }
            // A single tapered lock curls forward. The tip follows the crown with a small lag.
            double wave = .22 * Math.Sin(Time * 2.62) + .65 * Flop;
            double bend = -.45 * Turn;
            Limb(curl, 2.9, 27.25, 4.2, 3.12, -.6 + bend, 30.52 + wave, 6.4, 3.4, 1.1);
            Limb(curl, -.6 + bend, 30.52 + wave, 6.4, 3.4, -4.46 + bend, 28.31 + wave, 8.3, 3.08, .91);
            Limb(curl, -4.46 + bend, 28.31 + wave, 8.3, 3.08, -4 + bend, 25.21 + wave, 10.7, 2.63, .91);
            Limb(curl, -4 + bend, 25.21 + wave, 10.7, 2.63, -.94 + bend, 23.95 + wave, 11.69, 2.17, .88);
            Limb(curl, -.94 + bend, 23.95 + wave, 11.69, 2.17, 1.63 + bend, 25.14 + wave, 12.27, 1.54, .63);
            Limb(curl, 1.63 + bend, 25.14 + wave, 12.27, 1.54, 1.9 + bend, 27.25 + wave, 12.4, 1.16, .55);
            Limb(curl, 1.9 + bend, 27.25 + wave, 12.4, 1.16, .3 + bend, 27.57 + wave, 12.3, .54, .44);
            Face(0, 17.54, 13.34, 5.53, 15.3);
        }
    }
}
