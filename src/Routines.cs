using System;
namespace Dragon {
public partial class Motion {
    // Contact beats. A changing side sends the next bounce across the body.
    internal static readonly int[] Hands={0,0,1,0,1,0,0,0,0,0,0,1,0};
    internal static double Bounce(double t){return Clamp((t-.64)/.60,0,Hands.Length-1);}
    static void Basketball(Pose p,double l,double d){
        double z=Bounce(l),a=Tau*z;
        int n=Math.Min(Hands.Length-2,(int)z);
        double f=z-n,side=2*L(Hands[n],Hands[n+1],Smooth(f))-1;
        double q=Gate(l,d,.58,.78),down=.5-.5*C(a);
        p.gameTime=l;p.ball=Gate(l,d,.34,.48,.11);
        p.stance=Gate(l,d,.70,.77);
        p.pivot=Smooth((l-3.71)/.46)*Smooth((6.57-l)/.46);
        double crossover=Math.Abs(Hands[n+1]-Hands[n])*down;
        double spin=Peak(l,3.94,.55)-Peak(l,6.34,.55);
        double beat=Tau*(l-4.24)/1.2;
        double rock=S(beat-.45),back=p.pivot,finish=Peak(l,8.05,.56);
        Shift(p,q,L(-46*side+21*S(a+.21),75*rock,back),
              L(51*side-22*S(a+.33),-51*S(beat-.93),back)-34*spin,
              L(6*side+3*S(a),11*S(beat-.8),back),
              81+62*down+29*crossover-45*finish);
        p.tilt+=q*(5*side+4*S(a-.82)+11*spin-8*finish);
        p.turn+=q*(11*side-26*spin);p.nod+=q*(7-5*C(a-.48)-13*finish);
        p.shoulders-=q*(13*C(a-.42)+10+16*back*C(a-.34));
        p.leg+=q*(21*down+36*crossover);
        p.wind+=q*(.7*S(a*.5-1.2)-1.4*spin);
        p.wing+=q*(10+9*C(a-.87)+18*spin);
        p.tail+=q*(.63*S(beat-.64)+.47*side);
        for(int i=0;i<2;i++){
            double hit=i==0?(1-side)*.5:(1+side)*.5;
            double w=Gate(l,d,.54,.74,i*.04);
            double press=.5-.5*C(a+.48);
            double show=finish*(1-i);
            double tuck=Smooth((Math.Abs(spin)-.13)/.66);
            Arm(p,i,w,L(L(49+12*S(a-.44),28-13*press,hit)+6*show,12,tuck),
                L(L(98-13*C(a-.53),76-44*press,hit)+35*show,30,tuck),
                L(L(110-14*C(a-.71),87-45*down,hit)+19*show,70,tuck),
                1,.98,0);
        }
    }
    static void Recoil(Pose p,double l,double d){
        double q=Gate(l,d,.46,.72);
        double start=Peak(l,.51,.34),flinch=Peak(l,.19,.18);
        double flick=Peak(l,1.12,.35)+.87*Peak(l,1.86,.34);
        double wrist=Peak(l,1.19,.36)+.87*Peak(l,1.93,.35);
        double look=Gate(l,d,.34,.63,.06);
        Shift(p,q,-28+13*flick,74+28*start+16*flick,-7-3*start-3*flick,15+11*flick-22*start);
        p.lean-=23*flinch;p.tilt+=look*(11+5*start+3*flick-3*Peak(l,2.61,.41));
        p.nod-=look*(9+3*flick);p.turn+=look*(12+4*start);
        p.shoulders-=q*(20+20*start+7*flick);
        p.wing+=q*(-15+32*start-6*flick);p.wind-=q*(.32+.60*flick);
        p.tail+=q*(.62*S(6*l-.4)+.38*S(10*l-1));p.leg+=q*14;
        Arm(p,0,Gate(l,d,.61,.83,.09),47+23*flick,152-40*flick,
            180-54*wrist,1,.96,1,.71+.27*wrist);
        NearFace(p,1,Gate(l,d,.63,.70),83+10*flick,117+7*S(4*l),213+4*flick,0);
    }
}
public unsafe partial class Render {
    readonly Tex turn=Tex.Load("turn");
    static readonly int[] edges={0,548,1104,1633,2171};
    static readonly int[] centers={0,280,822,1356,1896};
    static readonly int[] palms={0,159,711,1246,1759};
    // Pivot poses have their own shoulder, hip, wing and wrist anchors.
    Pt TurnPoint(int key,double x,double y){
        double u=(x-centers[key])*2.1;
        double v=(y-708)*2.23+1654;
        double legs=B((688-y)/335),chest=B((338-y)/144),head=B((193-y)/56);
        double side=B((Math.Abs(u)-122)/145);
        double hand=side*B((101-Math.Abs(y-342))/54);
        double tip=side*B((y-359)/105);
        double air=side*B((296-y)/75)*B((y-87)/81);
        double thorax=chest*(1-head);
        double beat=Motion.Bounce(p.gameTime)*Math.PI*2;
        double shoulder=thorax*B((Math.Abs(u)-39)/100);
        double shift=Mix(p.hip,p.lean,chest)*legs;
        shift+=shoulder*13*S(beat-.53);
        double dx=shift+head*(p.tilt*1.8+(key==1?45:key==2?60:key==3?23:0))+air*p.lockHair*.55+tip*p.train*.49;
        dx+=hand*(p.lean-p.hip)*.55+(key==4?tip*p.tipLag*32:0);
        double dy=(p.bend-100)*legs+thorax*(p.shoulders+u*S(p.roll*Rad)*.77);
        dy+=shoulder*S(beat*.5-.6)*u*.08;
        dy+=head*(p.nod+p.shoulders*.53)+hand*(24-49*C(beat+.36)-u*.09*S(beat*.5));
        dy-=air*(p.wing+p.wingLag*.5)*1.9;
        return new Pt(453+u+dx,v+dy);
    }
    void TurnBody(int key){
        Mesh(turn,edges[key-1],0,edges[key]-edges[key-1],723,32,45,
            delegate(double x,double y){return TurnPoint(key,x,y);});
    }
    Pt Palm(int i){
        var b=Joints(i);
        return b.wrist*.49+b.finger*.51;
    }
    internal Pt BallPosition(int key,out double squash){
        double z=Motion.Bounce(p.gameTime);
        int n=Math.Min((int)z,Motion.Hands.Length-2);
        double f=z-n,half=2*Math.Min(f,1-f),fall=half*half;
        Pt a=Palm(Motion.Hands[n]),b=Palm(Motion.Hands[n+1]);
        Pt at=a+(b-a)*B(f);
        if(key>0){
            double k=4*p.pivot;
            int low=Math.Max(1,Math.Min(3,(int)k));
            Pt a0=TurnPoint(low,palms[low],346),a1=TurnPoint(low+1,palms[low+1],346);
            Pt pin=a0+(a1-a0)*B(k-low);
            // Hold the bounce in world space as the character rotates around it.
            at=at+(pin-at)*B((p.pivot-.125)/.75);
        }
        squash=.104*B((half-.84)/.16);
        double floor=1653-111*(1-squash);
        double center=at.x;
        if(Motion.Hands[n]==Motion.Hands[n+1])
            center=Mix(center,43+34*S(z*3.14159),B(half));
        return new Pt(Motion.Clamp(center,-80,978),Mix(at.y+94,floor,fall));
    }
    void DrawBall(int key){
        if(p.ball<.003)return;
        double squash;var pos=BallPosition(key,out squash);
        double t=p.gameTime,z=Motion.Bounce(t),rad=111*scale*(.7+.3*p.ball);
        double cx=(pos.x+X)*scale-.5,cy=(pos.y+Y-p.rise)*scale-.5;
        double rx=rad*(1+squash*.74),ry=rad*(1-squash);
        double cs=C(t*4.8),sn=S(t*4.8),tw=.36+.36*S(t*2.4);
        double ct=C(tw),st=S(tw),aa=1.0/rad;
        int left=Math.Max(0,(int)(cx-rx)),right=Math.Min(width,(int)(cx+rx)+1);
        for(int j=Math.Max(0,(int)(cy-ry));j<Math.Min(height,(int)(cy+ry)+1);j++){
            double y=(j-cy)/ry;
            for(int i=left;i<right;i++){
                double x=(i-cx)/rx,r=x*x+y*y;
                if(r>=1)continue;
                double h=Math.Sqrt(1-r),a=x*cs-y*sn,b=x*sn+y*cs;
                double u=ct*a-st*h,v=b*.91+.4146*(st*a+ct*h);
                double line=Math.Min(Math.Abs(u),Math.Min(Math.Abs(v),Math.Abs(Math.Abs(v)-.685+.19*u*u)));
                double light=B((.68*h-.48*x-.54*y+.51)*.68);
                uint orange=Lerp(0xff9f3528,0xffff9c44,(int)(256*light));
                double shine=B((.045-(x+.38)*(x+.38)-(y+.58)*(y+.58))/.044);
                orange=Lerp(orange,0xffffe7ab,(int)(160*shine));
                double leather=B((line-.03+.47*aa)/aa)*B((.924-r+aa)/(2*aa));
                uint src=Lerp(0xff34212e,orange,(int)(256*leather));
                int k=j*width+i;
                dst[k]=Over(dst[k],Lerp(0,src,(int)(256*p.ball*B((1-r)/(2*aa)))));
            }
        }
        // The near hand lies in front of the ball when it returns to the palm.
        if(key==4 && pos.y<1140){
            Transform follow=delegate(double x,double y){return TurnPoint(key,x,y);};
            Mesh(turn,1716,313,74,40,12,7,follow);
            Mesh(turn,1716,353,55,11,9,2,follow);
        }
        if(key==0 && ((z>=1&&z<2)||(z>=3&&z<4)||(z>=10&&z<11)))
            Mesh(body,278,864,157,806,10,32,Body);
    }
}
}
