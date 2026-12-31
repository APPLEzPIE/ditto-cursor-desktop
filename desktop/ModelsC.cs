using System;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        private void BuildC(int species)
        {
            Body();
            if (species == 7) CGhost();
            if (species == 8) CBear();
            if (species == 9) CMoon();
        }

        // Short, airy steps; the crown floats up a fraction after the feet tuck.
        private static Vec TonguePoint(Vec start,Vec span,Vec arc,double t)
        {
            return start+span*t+arc*(4*t*(1-t));
        }

        // Two valves pivot at the back. The tongue trails the opening lid.
        private void Shellder()
        {
            const int shell=0x978ad6, rim=0x7165ac, light=0xb6a9ee, skin=0x37284e;
            double hop=Walk*(.5-.5*Math.Cos(Beat*2));
            double shut=Math.Max(Clamp(special*1.6),Math.Max(Curl,Lift*(pose==Pose.Spin ? 1 : 0)));
            double open=(1-shut)*(.36*Math.Sin(Time*2.6)+1.85*hop+1.8*prepare+2.1*swat+Lift+2*yawn);
            double lid=22.9+open-7.4*shut;
            Ball(rim,0,5.1,-1,15,5.2,13.4,1.3);
            Ball(0x52416d,0,7,1,14.1,4.05,12.5);
            for(int s=-1;s<=1;s+=2)
            {
                Limb(rim,s*9,5,-3,4.2,s*18.7,3.9,-5,.74,1.2);
                Ball(shell,s*8,4.4,5,7.35,3.4,8.1,1.25);
            }
            Ball(shell,0,4,6.6,7.5,3.6,8.6);
            Ball(skin,0,13.6,2.5,13.76,10.4,11.7,1.1);
            if(shut<.68) Face(0,15.75,14.24,5.12,13.4);

            Ball(rim,0,16,-6.9,14,10.25,8);
            Ball(shell,0,lid-1,-1,15.35,8.05,14.4,1.45);
            for(int s=-1;s<=1;s+=2)
            {
                Limb(rim,s*10,19,-6,3.6,s*17.7,22.4,-12,.6);
                Limb(shell,s*10,lid+.65,-.3,4.8,s*18.2,lid+7.1,2,.68,1.1);
                Ball(shell,s*10,lid-1.5,5,6.1,6.5,10.15,1.25);
                Ball(0xa297e0,s*5.8,lid+.35,4,6.8,7.8,11.5,.8);
            }
            Ball(light,0,lid+1.2,3.5,6,7.8,12.5,.75);
            if(shut>.94) return;
            double length=1-Ease((shut-.15)/.79);
            double x=(1.35*Math.Sin(Time*2.6-.7)+2.3*Walk*Math.Sin(Beat)-2.4*Turn)*length;
            double y=9.4-length*(7.6+5*special+.68*Math.Sin(Time*3.1)+.8*hop);
            double z=12+length*6.2;
            Reach(ref x,ref y,ref z,30);
            // Bow perpendicular to the reach so even a short tongue cannot fold
            // back on itself. Keep both endpoints fixed throughout the stroke.
            Vec start=Project(0,9.5,12.6), span=Project(x,y,z)-start;
            double bend=pawSide*swat*(.16+.15*Ease(-span.Y/16));
            Vec arc=new Vec(-span.Y*bend,span.X*bend,1.1*length*shrink);
            double width=length*shrink*(1-.18*swat);
            Vec prev=start;
            double radius=2.85*width;
            for(int i=1;i<=10;i++)
            {
                double t=i*.1;
                Vec next=TonguePoint(start,span,arc,t);
                double r=width*(2.85+1.26*Ease(t));
                volume.Tube(0xfa9bb2,prev,radius,next,r,.12*width);
                prev=next;
                radius=r;
            }
            // The crease follows the tongue near its root.
            if(length>.7 && span.Z>0)
            {
                for(int i=1;i<4;i++)
                    volume.Mark(0xd77191,TonguePoint(start,span,arc,.1*i),
                        TonguePoint(start,span,arc,.1*(i+1)),(.38-.055*i)*width,1,4.2*width);
            }
        }

        private void CGhost()
        {
            const int grape = 0x9372db;
            double wave = Math.Sin(2.32 * Time);
            double hover = (1-sideRest)*(.65 + wave * .52) + Walk * (.7 - .64 * Math.Cos(2 * Beat));
            double hip = 1.25 * Walk * Math.Cos(Beat) - 1.1 * Turn;
            double y = 14.4 + hover;
            double z = .45 + 1.15 * Run;
            Ball(grape, hip * .32, y - 2.5, 0, 12.5, 10.5, 10.45, 2.7);

            // The dorsal spines and little curved tail read in profile and from behind.
            double twist = 1.75 * Math.Sin(Time * 2.12 - .8) - 2.8 * Turn;
            Limb(grape, 3 + hip, 7 + hover, -5, 3.9,
                9.7 + twist * .4, 6.8 + hover, -10.7, 3.1, 1.9);
            Limb(grape, 9.7 + twist * .4, 6.8 + hover, -10.7, 3.1,
                16 + twist-14*sideRest, 7.7 + hover + Flop * 2.7 + wave-11*sideRest, -14.5, .47);
            for (int n = 0; n < 3; n++)
            {
                double sy = y + 8 - 5.1 * n;
                Limb(grape, 0, sy, -6.6, 3.65,
                    .9 - Turn, sy + 3.6, -13.2 - n * .5, .37, 1.5);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                double step = Walk * s * Math.Sin(Beat);
                double tuck = Walk * Math.Max(0, s * Math.Cos(Beat));
                double fx = 6.1 * s + hip, fy = 2.05 - rise + .42 * hover + tuck * (2.95 + Run);
                double fz = 1.7 + step * (4.6 + 1.9 * Run) + Lift * 3.7;
                fy+=(.5-s*1.2)*sideRest;
                fz-=2*sideRest;
                fx+=2.2*sideRest;
                Limb(grape, 5.5 * s + hip, y - 7.6, -.52, 3.55, fx, fy, fz, 2.08, 1.4);
                Ball(grape, fx, fy, fz, 3.4, 2.0, 3.5);
                for (int j = -1; j <= 1; ++j)
                    Limb(grape, fx + j * 1.5, fy, fz + 1.55, 1.32,
                        fx + j * 2.15, fy - 1.47, fz + 3.9 - .8 * j * j, .32, .6);

                // Swept-back elbows on the run; the three fingers fan out on a leap.
                double reach = Lift * (1 - .14 * s);
                double mx = s * (14.84 + .92 * Walk + 1.21 * reach - 4.3 * Curl);
                double my = y - 2.5 + reach * 10.6 + Run * 3 + Flop * 1.2 +
                    .86 * s * Math.Sin(2.32 * Time - .45) - step * 1.45;
                double mz = 3.4 - step * 4 - 7.4 * Run + 3.4 * reach + 4.5 * Curl;
                mx-=s*.8*sideRest;
                my-=(3+3*s)*sideRest;
                mz+=1.6*sideRest;
                if(s==pawSide) Reach(ref mx,ref my,ref mz,11);
                Limb(grape, 9.6 * s, y + .4, 1, 3.85,
                    mx - .55 * s, my + 1.08 - reach * 2, mz - .9, 2.75, 1.42);
                Ball(grape, mx, my, mz, 2.8, 2.75, 2.62);
                for (int j = -1; j <= 1; ++j)
                    Limb(grape, mx + j * 1.45, my, mz + .8, 1.24,
                        mx + j * (2.08 + .57 * reach) + s * .48,
                        my + (reach * 2 - 1) * (3.85 - .52 * j * j),
                        mz + 1.7 - Run * 3.8, .35, .55);
            }

            Head(y, z);
            Ball(grape, 0, y + 2.1, z, 12.95, 11.75, 11.1, 3.5);
            for (int s = -1; s <= 1; s += 2)
            {
                double lean = .75 * Flop + 1.1 * Run + s * Turn;
                Limb(grape, s * 8.15, y + 7.5, -.26, 4.85,
                    s * (13.56 + lean + 1.25 * Curl), y + 16.8 - lean - 3.3 * Curl,
                    -1.72 - Run * 3.1 + .6 * s * wave, .72, 1.76);
            }
            for (int n = -1; n <= 1; ++n)
                Limb(grape, n * 4.2, y + 11.45 - n * n, -.7, 2.64,
                    n * 4.15 + 1.33 - Turn, y + 16.4 - 1.8 * n * n + .65 * Flop,
                    -2.5 - 1.6 * Run, .34, 1.1);
            Face(0, y + 4.25, z + 10.95, 4.8, 13.5);
            Body();
        }

        // A low, seated centre of mass. Each foot rolls forward before the belly catches up.
        private void CBear()
        {
            const int blue = 0x438399, cream = 0xffe4a0, pad = 0xc37c5a, bone = 0xfff9e8;
            double slow = Math.Sin(Time * 1.64);
            double shift = -Walk * Math.Cos(Beat + .18) * (1.75 - .65 * Run);
            double sag = .31 * Spring + .45 * Walk * Math.Cos(Beat * 2 - .68);
            double breath = slow * .34 - sag;
            breath+=.60*supine*Math.Sin(Time*1.92);
            Ball(blue, shift, 12.42 + sag * .69, -.85, 14.7, 12.12 + .26 * sag, 11.8, 2.7);
            Ball(cream, shift, 13.2 + breath-4.9*supine, 5.45 + .42 * breath-.6*supine, 11.55, 9.65+1.1*supine, 7.33, 1.5);

            for (int s = -1; s <= 1; s += 2)
            {
                double kick = s * Walk * Math.Sin(Beat + .18);
                double lift = Walk * Math.Max(0, s * Math.Cos(Beat + .18));
                double fx = s * (10.8 - stand * 3.85 - Curl * .8) + .61 * shift;
                double fy = 4.65 - rise - stand + lift * (3.55 + Run * 1.85) + Lift * 1.65;
                double fz = 8.2 - stand * 6.7 + kick * (4.85 + Run * 2.1);
                fy-=6*supine;
                fz-=13.2*supine;
                Limb(blue, s * 8.4 + shift, 7.4, 1.6, 5, fx, fy+3*supine, fz - 1.5, 4.3, 1.35);
                // Rotate the whole foot, including its pad and claws, around the ankle.
                double angle = stand * (PI * .5 - .32 * lift)+1.27*supine;
                Vec pivot = Project(fx, fy, fz);
                oy = baseY * Math.Cos(angle) + baseZ * Math.Sin(angle);
                oz = baseZ * Math.Cos(angle) - baseY * Math.Sin(angle);
                origin = pivot - ox * fx - oy * fy - oz * fz;
                Ball(cream, fx, fy, fz, 5.13, 4.65, 3.55);
                Ball(pad, fx + .24 * s, fy - 1.03, fz + 3.08, 2.58, 1.97, .68, .35);
                for (int j = -1; j <= 1; j++)
                {
                    double tx = fx + j * 2.42;
                    double ty = fy + 3.5 - .79 * j * j - j * s * .5;
                    Limb(bone, tx, ty, fz + 1.1, 1.01,
                        tx + .62 * (s+j), ty + 1.89, fz + 1.84, .31, .45);
                }

                Body();
                double swing = s * Walk * Math.Sin(Beat - .28);
                double shoulder = 17.2 + sag;
                double mx = shift + s * (13.95 + .64 * slow - 3.78 * Curl - 1.6 * Lift);
                double my = shoulder + 2.64 - stand * 7.8 + slow * .71 + Lift * 5.14 - Curl * 5.77 -
                    swing * 2.15 + s * Flop * .86;
                double mz = 1.15 + 2.22 * Lift + 8.4 * Curl - (5.6 + 2 * Run) * swing;
                mx+=s*2.5*supine;
                my+=(s<0 ? 5 : -7)*supine;
                mz+=(-14+.45*breath)*supine;
                if(s>0)
                {
                    mx+=(5+1.8*Math.Sin(Time*9)-mx)*Clamp(special);
                    my+=(11+1.8*Math.Cos(Time*9)-my)*Clamp(special);
                    mz+=(14-mz)*Clamp(special);
                }
                if(s==pawSide) Reach(ref mx,ref my,ref mz,10);
                Limb(blue, shift + s * 10.85, shoulder - 3, -.15, 4.64, mx, my, mz, 3.88, 1.57);
                for (int j = -1; j <= 1; j++)
                    Limb(bone, mx + s * (1.2 + 1.65 * j), my + (2.62 - j) * (1 - 2 * stand - 2*supine), mz + .2, .78,
                        mx + s * (1.87 + 2.01 * j), my + (4.12 - 1.3 * j) * (1 - 2 * stand - 2*supine), mz + .77, .24, .3);
            }

            double headY = 24.5 + .52 * sag + .3 * slow - Curl * 1.3;
            double headZ = 1.56 + Curl * 1.68 - Run * .61;
            headY+=5*supine;
            headZ-=3.2*supine;
            Head(headY-3, headZ);
            Ball(blue, 0, headY, headZ, 10.61, 9.57, 9.15, 2.68);
            Ball(cream, 0, headY - .91, headZ + 5.93, 8.33, 4.67, 4.26, 1.67);
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(blue, 6.28 * s, headY + 5.04, headZ - 1, 3.27,
                    (9.09 + .54 * Flop) * s - .6 * Turn, headY + 9.2 + 2.8*supine - s * Turn * .6,
                    headZ - 1.8 - Run, .75, 1.15);
                // Two upward points in the cream mask leave the blue forehead visible.
                Limb(cream, 3.69 * s, headY + .95, headZ + 6.37, 3.37,
                    4.25 * s, headY + 5.19, headZ + 6.67, .93, 2.7);
            }
            Face(0, headY + 1.13, headZ + 9.85, 3.76, 11.65);
            Body();
        }

        // Tapered velvet ears with a gold band and individual delayed tip movement.
        private void CMoonEar(int s, double y, double z)
        {
            const int coat = 0x58618d;
            int gold=MoonGlow();
            double flick = Math.Pow(Math.Max(0, Math.Cos(Time * 2.77 + s * .9)), 22) * (1 - Curl);
            double bend = -special*2.5+s*earLag*2.3 + Flop * 1.26 + Run * 1.32 + Turn * s * 1.22 + Curl * 3 + flick * 1.64;
            bend+=s*twitch*1.55-2.45*alert-prepare*s*pawSide*1.38-.97*Run*Math.Sin(Beat-.88);
            double x1 = s * 5.8, y1 = y + 5.3, z1 = z - 1.11;
            double x2 = s * (9.65 + bend * .34), y2 = y + 11.25 - bend * .38;
            double z2 = z1 - 1.64 - Run * 2.4 - Spring * .68;
            double x3 = s * (11.62 + bend * .67), y3 = y + 14.36 - bend * .66;
            double z3 = z2 - .68 - Run * 1.45;
            double x4 = s * (14.86 + bend), y4 = y + 17.63 - (bend > 0 ? bend * 1.22 : bend * .61);
            double z4 = z3 - 1.06 - Run * 2.58 + flick * 1.85;
            Limb(coat, x1,y1,z1,2.54, x2,y2,z2,3.21, 1.36);
            Limb(gold, x2,y2,z2,3.18, x3,y3,z3,2.65, .53);
            Limb(coat, x3,y3,z3,2.7, x4,y4,z4,.34, .76);
        }

        private int MoonGlow()
        {
            double glow=Clamp(special*(.65+.35*Math.Cos(Time*6)));
            return 0xffd454+((int)(40*glow)<<8)+(int)(116*glow);
        }

        private void CMoon()
        {
            const int coat = 0x58618d;
            int gold=MoonGlow();
            double cat = Walk * Math.Sin(Beat - .22);
            double roll = .51 * cat;
            double headY = 19.76 + .28 * Math.Sin(Time * 2.31) - .52 * Walk * Math.Cos(Beat * 2) - 6.9 * tuckHead;
            double stretchBack = SpineExtension();
            double gather = Math.Max(0, -stretchBack);
            double back = stand * (3.76 + .38 * Run) + 1.36 * stretchBack;
            double chest = stand * (3.04 + .32 * Run) + 1.06 * stretchBack;
            double headZ = 3.34 + Run * 1.54 + tuckHead * 4.5 + chest;
            Ball(coat, roll, 8.63 + 1.32 * gather - .32 * stretchBack, -2.9 - .38 * back, 7.84, 7.61 - 1.38 * stand, 9.47 + back, 1.83);
            Limb(coat, roll, 8.8, 1 + chest, 6.34, 0, 15.75-6*tuckHead, headZ - 1.3, 5.99, 1.65);

            // The large plume curves independently from its root as the hips turn.
            double wag = 6.1*tailSide + 1.66*cat - Turn;
            double swish = 6.3*tailUp + .9*Flop;
            double tx = 10.17 + wag * .56 - Run * 3;
            double tail = SpineExtension(.66);
            double ty = 11.43 + stand * 1.6 + swish * .47 + 1.73 * Lift - 1.15 * tail;
            double tz = -9.96 - Run * 3.9 - 1.65 * back + 1.5 * (stretchBack - tail);
            tx+=3.3*Curl;
            ty-=6.7*Curl;
            tz+=9.5*Curl;
            Limb(coat, 2.27,7.6,-8-back,2.36, tx,ty,tz,3.78, 1.37);
            double bandX=tx+2.1, bandY=ty+1.65-1.9*Curl, bandZ=tz-.6+5.8*Curl;
            double tipX=tx+4.76-5*tuckHead, tipY=ty+4.2-4.6*Curl, tipZ=tz-1.5+10*Curl;
            Limb(coat, tx,ty,tz,3.78, bandX,bandY,bandZ,3.91);
            Limb(gold, bandX,bandY,bandZ,3.83, tipX,tipY,tipZ,3.12, .44);
            Limb(coat, tipX,tipY,tipZ,3.24, 18.41+wag*1.12-Run*5-14*tuckHead,
                20.92+swish+Lift*1.61-18*Curl-1.6*tail, tz-2.6-Run*3.22+16*tuckHead+1.9*tailUp, .44);
            for (int s = -1; s <= 1; s += 2)
            {
                double front = PawPhase(s, false), rear = PawPhase(s, true);
                double up = Math.Max(0, Math.Cos(front));
                double rearUp = Math.Max(0, Math.Cos(rear));
                double drive = Walk * Math.Sin(front);
                double stride = 3.95 + 1.95 * Run - 1.05 * gather;
                double hipX = s * (6.59 - Walk * 1.27) + roll;
                double ankleZ = -2.7 + Walk * Math.Sin(rear) * stride - stand * 4.35 - back;
                double ankleY = 1.89 - rise + rearUp * rearUp * Walk * (3.2 + .6 * Run);
                Ball(coat, hipX, 6.16, -3.31 - back - stand, 4.1, 4.47, 4.52, 1.16);
                double hock = -4.13 - back - stand * (4.1 - Walk * Math.Sin(rear) * 1.9);
                double joint = 6.28 - stand * (4.15 - Walk * rearUp * 1.7 - .8 * gather);
                if (stand > 0)
                    Limb(coat, hipX,6.28,-4.13-back-stand,2.94, hipX,joint,hock,2.94 - .73 * stand);
                Limb(coat, hipX,joint,hock,2.94 - .73 * stand, hipX,ankleY+.33,ankleZ,2.2);
                Ball(coat, hipX,ankleY,ankleZ+1,2.89,1.83,3.22);
                Ball(gold, hipX+s*3.54, 6.1, -3.37 - back - stand, .58, 2.65, 2.37, .4);
                Ball(coat, hipX+s*3.90, 6.1, -3.37 - back - stand, .43, 1.45, 1.24, .34);

                double ax = s * (3.29 + Lift * 3.38 + Walk * .89);
                double ay = 1.74 - rise + up * up * Walk * (3.35 + .55 * Run) + Lift * 7.1;
                double az = 5.56 + chest + drive * stride + Lift * 5.73+5*Curl;
                az+=(8+chest-az)*plant;
                ay+=(1.74-rise-ay)*plant;
                if(s==pawSide) Reach(ref ax,ref ay,ref az,19);
                Limb(coat, s*4.1,10.61,3.9+chest,3.14, ax,ay+.29,az,2.05, .88);
                Ball(coat, ax,ay,az+1,2.75,1.68,3.13);
                CMoonLegMark(s, ax, ay, az, chest);
            }
            Head(headY-3.48,headZ);
            Ball(coat, 0,headY,headZ,10.74,9.47,9.44,1.44);
            CMoonEar(-1,headY,headZ);
            CMoonEar(1,headY,headZ);
            // The oval follows the curvature of the forehead.
            double px = 0, py = 0, pz = 0;
            for (int k = 0; k <= 12; k++)
            {
                double alpha = Math.PI * k / 6;
                double x = 1.93 * Math.Sin(alpha), y = 4.98 + 2.67 * Math.Cos(alpha);
                double z = Math.Sqrt(1 - x*x/115.35 - y*y/89.68) * 9.44;
                if (k != 0) Limb(gold, px, headY+py, headZ+pz, .72,
                    x, headY+y, headZ+z, .72, .13);
                px = x; py = y; pz = z;
            }
            Face(0, headY-.22, headZ+9.44, 4.35, 11.97);
            Body();
        }

        private void CMoonLegMark(int side, double ax, double ay, double az, double chest)
        {
            double x = (.58 * side * 4.1 + .42 * ax) + 2.34 * side;
            double y = .58 * 10.61 + .42 * (ay + .29);
            double z = .58 * (3.9 + chest) + .42 * az;
            Ball(0xffd454, x,y,z+.53, .57,1.94,1.47,.4);
            Ball(0x58618d, x+side*.32,y,z+.53, .4,.96,.73,.3);
        }
    }
}
