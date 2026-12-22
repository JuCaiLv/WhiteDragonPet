using System;
namespace Dragon {
public partial class Motion {
    const double Tau=2*Math.PI;
    static double C(double x){return Math.Cos(x);}
    static double Peak(double t,double center,double width){return Smooth(1-Math.Abs(t-center)/width);}
    static double Arc(double u){return S(Math.PI*Clamp(u,0,1));}
    static double Gate(double time,double duration,double attack,double release,double lag=0){
        return Smooth((time-lag)/attack)*Smooth((duration-time+Math.Min(0,lag))/release);
    }
    // Integrate the lighter appendages separately from the load-bearing spine.
    struct Spring {
        double value,velocity;
        public double Track(double input,double dt,double w,double damping){
            if(dt>.2){value=input;velocity=0;return value;}
            int steps=Math.Max(1,(int)Math.Ceiling(dt*180));double h=dt/steps;
            for(int i=0;i<steps;i++){
                velocity+=h*(w*w*(input-value)-2*damping*w*velocity);
                value+=velocity*h;
            }
            return value;
        }
    }
    Spring hair,fringe,gown,jewel,tip,flight;
    void Follow(Pose p,double dt){
        double head=p.lean+p.tilt*2;
        double locks=hair.Track(head,dt,16,.60);
        p.lockHair=Clamp((locks-head)*.47,-42,42);
        p.fringe=Clamp((fringe.Track(head,dt,22,.55)-head)*.4,-30,30);
        p.train=Clamp((gown.Track(p.hip,dt,10,.62)-p.hip)*.76,-58,58);
        p.pendant=Clamp((jewel.Track(p.hip+p.lean*.22,dt,17,.43)-p.hip-p.lean*.22)*.48,-28,28);
        p.tipLag=Clamp(tip.Track(p.tail*.9-p.hip*.007,dt,9,.65),-1.4,1.4);
        p.wingLag=Clamp(flight.Track(p.wing,dt,25,.64)-p.wing,-25,25);
    }
    // Angles are measured from the hanging arm, positive towards the outside.
    static void Arm(Pose p,int i,double weight,double shoulder,double elbow,double wrist,
                    double reach=1,double upper=1,double palm=0,double spread=1){
        double v=Clamp(weight,0,1);
        double lower=v-.11*S(v*Math.PI),hand=v-.17*S(v*Math.PI);
        p.arm[i]=v;
        p.upper[i]=L(22,shoulder,v)+10*Arc(v)*Smooth((elbow-90)/90);
        p.lower[i]=L(34,elbow,lower);
        p.hand[i]=L(36,wrist,hand);
        p.length[i]=L(1,upper,v);
        p.reach[i]=L(1,reach,v)-.29*Arc(v)*Smooth(Math.Abs(elbow-34)/118);
        p.palm[i]=palm*Smooth((v-.20)/.30);p.spread[i]=spread;
    }
    // Hand targets follow the animated face rather than a fixed point in the window.
    static void NearFace(Pose p,int i,double weight,double x,double y,double hand,double palm=0,double spread=1){
        Arm(p,i,weight,38,194,hand,.97,.76,palm,spread);
        p.aim[i]=Smooth((weight-.28)/.72);
        p.targetX[i]=x;p.targetY[i]=y;
    }
    static void Shift(Pose p,double q,double hip,double chest,double roll,double compress){
        p.hip+=hip*q;p.lean+=chest*q;p.roll+=roll*q;p.bend+=compress*q;
    }
    static void Dance(Pose p,double l,double d){
        // One 0.70 s cycle. The lower body leads the ribcage and the wrists follow.
        double beat=Tau*(l-.57)/.70;
        double q=Gate(l,d,.75,.81);
        double bounce=.5-.5*C(2*beat-.36);
        Shift(p,q,65*C(beat+.52),-25*C(beat-.33),5.3*C(beat-.14),36*bounce-12);
        p.tilt+=q*(6.4*C(beat-.95)-3);
        p.turn-=q*9*S(beat-.4);p.nod+=q*5*S(2*beat-.65);
        p.shoulders-=q*(18+9*C(beat*2-.31));p.leg+=q*12*bounce;
        p.wing+=q*(13+10*S(beat-.9)+6*C(beat*2-.64));
        p.tail-=q*.81*C(beat-1.48);
        p.wind+=q*.88*S(beat-.46);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            double hold=Gate(l,d,.57,.68,i*.06+.035);
            double b=beat-.12*i,flair=.5+.5*C(2*b+.82);
            NearFace(p,i,hold,side*(158+18*flair+side*10*S(b)),72+22*S(2*b-.6)+side*12*C(b),
                     175-17*flair+side*8*S(b),1,.10+.90*flair);
        }
    }
    public Pose Sample(double t,double dt,double x,double y,double drag=0){
        Update(t);
        double k=1-Math.Exp(-dt*8);gx+=(x-gx)*k;gy+=(y-gy)*k;
        if(t>nextBlink){blink=t;nextBlink=t+2.6+rand.NextDouble()*4.3;}
        var p=new Pose{t=t,lid=Bell((t-blink)/.205,.39)};
        double l=t-start,d=Times[(int)Current],u=Clamp(l/Math.Max(.1,d),0,1);
        double q=Gate(l,d,Math.Min(.60,d*.26),Math.Min(.68,d*.27));
        double pulse=Tau*u, sway=S(pulse), swing=S(pulse*2), breath=S(t*2.04);
        double prep=Peak(u,.085,.085),settle=Peak(u,.89,.11);
        p.eyesX=gx;p.eyesY=gy;p.turn=gx*9;p.nod=gy*5;
        p.tilt=gx*3.3+1.45*S(t*1.52);p.bend=breath*7;
        p.lean=7*S(t*1.38)+gx*12;p.hip=-9*S(t*1.38+.6);
        p.roll=1.1*S(t*1.38-.45);p.shoulders=2.8*S(t*2.04-.3);
        p.wing=4.4*S(t*2.04-.86);p.tail=.46*S(t*1.65);p.wind=.39*S(t*1.43);
        int f=0;
        switch(Current){
            case Move.Rest:
                if(t-lastPet<14&&affection>2)f=2;else if(sleep&&t-lastInput>300)f=12;break;
            case Move.Basketball:
                Basketball(p,l,d);f=l>6.5?15:14;break;
            case Move.Disgust:
                Recoil(p,l,d);f=DisgustFace;break;
            case Move.Dance:
                Dance(p,l,d);f=u<.33?2:u<.54?15:u<.80?3:2;break;
            case Move.Tilt:
                double peek=q*(.83+.25*S(2*pulse-1))-prep*.4-settle*.18;
                Shift(p,peek,-29,91,5.3,39);p.tilt+=18*peek;p.turn+=9*peek;
                p.wing+=q*(10+8*swing);p.tail+=.74*swing*q;f=4;break;
            case Move.Hair:case Move.Knot:
                bool knot=Current==Move.Knot;
                int side=knot?1:-1;
                double comb=Gate(l,d,.69,.81,.08);
                Shift(p,q,-side*39,side*(36+18*swing),side*4,14*S(pulse-.7));
                p.tilt+=side*q*(9+5*swing);p.turn-=side*8*q;
                NearFace(p,knot?1:0,comb,side*(139+19*S(pulse*2)),(knot?69:92)+(knot?23:55)*C(pulse*2-.36),192+12*swing);
                p.wind-=side*q*S(2*pulse-.4);p.wing+=8*q*(1+sway);f=2;break;
            case Move.Stretch:
                double stretch=Gate(l,d,1.11,1.02,.09);
                Shift(p,q,-46*sway,67*sway,7*sway,42*prep-28*stretch+12*swing);
                for(int i=0;i<2;i++){
                    double lift=Gate(l,d,1.01,.93,i*.13);
                    Arm(p,i,lift,142+(i==0?-9:9)*sway+7*swing,192+8*swing,202+10*swing);
                }
                p.shoulders-=26*stretch;p.wing+=stretch*(32+10*swing);p.nod-=14*stretch;p.tilt+=q*11*sway;f=16;break;
            case Move.Yawn:
                double yawn=Gate(l,d,1.15,1.35);
                NearFace(p,1,Gate(l,d,.67,.78),32,122+15*swing,202+10*swing);
                Shift(p,q,-26,41*sway,4*sway,-32*yawn+24*swing);
                p.nod-=17*yawn;p.tilt+=10*q*C(pulse);p.wing+=q*(9+14*sway);
                f=u<.29||u>.73?12:13;break;
            case Move.Wings:
                double wide=q*(34-17*C(pulse*2)+5*S(pulse*4));
                p.wing+=wide;p.wind+=q*1.45*S(2*pulse-.6);
                Shift(p,q,28*sway,-42*sway,-4*sway,24*C(pulse*2+.66));
                p.nod-=wide*.27;p.tail+=q*.62*swing;
                for(int i=0;i<2;i++)Arm(p,i,q,46-16*C(2*pulse),65-20*C(pulse*2-.45),71-25*C(pulse*2-.75));
                f=2;break;
            case Move.LookBack:case Move.TailTouch:
                double look=q*(.89+.22*S(2*pulse-1))-prep*.33;
                Shift(p,look,-39,95,7,38+17*swing);
                p.turn+=21*look;p.tilt+=15*look;p.nod+=15*look;p.eyesX+=q;p.eyesY+=q;
                p.tail+=q*(Current==Move.LookBack?.96*S(pulse*1.5):1.46*S(2*pulse+.4));
                p.wing+=q*(10+11*C(2*pulse));Arm(p,1,q,37+14*swing,60+15*swing,53+19*swing);
                f=Current==Move.LookBack?5:11;break;
            case Move.Curl:
                p.curl=Bell(u,.38);p.tail+=.68*q*swing;
                Shift(p,q,46*sway,-55*sway,5*sway,31-15*C(2*pulse));
                p.tilt-=q*(6+8*sway);p.nod+=q*(10+7*swing);p.wing-=8*q;
                Arm(p,0,q,4,-25+6*sway,-32);Arm(p,1,q,3,-12-8*swing,-26);f=16;break;
            case Move.Skirt:
                Arm(p,0,q,18+9*swing,-23+19*swing,-19+15*swing);
                Arm(p,1,q,18-9*swing,-26-19*swing,-24-15*swing);
                Shift(p,q,-45*sway,70*sway,6*sway,64-17*C(pulse*2));
                p.nod+=q*18;p.tilt+=q*9*sway;p.leg+=q*32;p.eyesY+=q;p.wind+=q*swing;f=14;break;
            case Move.Rock:
                Shift(p,q,76*S(2*pulse+.9),-87*swing,-7*swing,19*C(4*pulse));
                p.tilt+=q*13*S(2*pulse-.6);p.tail-=q*swing;p.wind+=q*C(2*pulse-.2);
                Arm(p,0,q,10,-31+13*swing,-27);Arm(p,1,q,10,-21-13*swing,-20);f=15;break;
            case Move.Fold:case Move.Sulk:
                bool mad=Current==Move.Sulk;
                double hump=Peak(l,.75,.25)+.69*Peak(l,1.34,.23);
                Arm(p,0,Gate(l,d,.64,.62),11+6*sway,-109+5*swing,-107);
                Arm(p,1,Gate(l,d,.63,.59,.14),17-4*sway,-92+6*swing,-98);
                Shift(p,q,41-18*swing,-52+17*sway,-4+4*sway,mad?43*hump-9:16*S(pulse*2));
                p.nod-=q*(7+6*sway);p.turn-=17*q;p.tilt-=q*(8+5*sway);
                p.tail+=q*(mad?1.17:.63)*swing;p.wing+=q*(mad?23*hump:6*sway);
                if(mad){p.leg+=q*36*hump;p.shoulders-=q*13*hump;}f=mad?7:1;break;
            case Move.Wave:case Move.Greet:
                double beat=l*Tau/.79;
                double hello=Gate(l,d,.59,.62,.055);
                Shift(p,q,43+13*S(beat),-58+26*S(beat-.34),-5+2*S(beat),22+17*C(beat));
                p.tilt+=q*(-10+5*S(beat-.7));p.shoulders-=15*hello;
                Arm(p,0,hello,61+9*S(beat),165+22*S(beat-.55),165+42*S(beat-1),1,.88,1,.86+.14*C(beat));
                Arm(p,1,q,23+7*swing,28+13*swing,39+8*swing);
                p.wing+=q*(14+10*C(beat-.85));p.tail+=q*.7*S(beat*.52);
                f=Current==Move.Wave?2:3;break;
            case Move.Search:
                double scan=S(pulse+.43*S(pulse*2));
                Shift(p,q,-36*scan,108*scan,7*scan,23-26*C(pulse*2+.35));
                p.turn+=q*20*scan;p.eyesX+=q*2*S(pulse+.27);p.tilt+=q*12*scan;
                p.wing+=q*(13-10*C(2*pulse));f=4;break;
            case Move.Float:case Move.Walk:
                double flap=l*(Current==Move.Float?9:8);
                double airborne=Gate(l,d,.78,.84,.18);
                p.rise=airborne*(Current==Move.Float?180+32*S(flap):71+22*S(flap));
                p.wing+=q*(26+25*S(flap+1.61));p.wind+=q*1.45*C(flap-.78);
                Shift(p,q,-34*sway,Current==Move.Float?44*sway:direction*59,4*sway,54*(prep+settle)+13*S(flap+.63));
                p.turn+=Current==Move.Walk?q*direction*13:0;p.leg+=airborne*(62+18*swing);p.tail-=q*C(pulse);
                for(int i=0;i<2;i++)Arm(p,i,q,49+14*S(flap+.4),59+17*S(flap),53+20*S(flap-.52));
                f=Current==Move.Float?3:2;break;
            case Move.Doze:case Move.Nap:case Move.Sleep:
                bool wake=Current==Move.Doze&&u>.765;
                double sag=Current==Move.Sleep?Smooth(l*.55):q*(.85+.26*S(2*pulse-1));
                double startle=wake?Gate(l-d*.765,d*.235,.19,.96):0;
                if(Current==Move.Sleep)p.curl=q;
                Shift(p,sag,-27,48+13*S(l*2),4,62+10*S(l*2));
                p.nod+=sag*16-startle*27;p.tilt+=sag*15-startle*25;p.bend-=startle*84;
                p.wing+=startle*42-sag*10;p.leg+=sag*37;f=wake?10:l<.91?12:1;break;
            case Move.Pet:case Move.Blush:
                bool shy=Current==Move.Blush;
                Shift(p,q,shy?38:24*sway,shy?-56+17*swing:55*sway,shy?-5:4*sway,31+15*swing);
                p.nod+=q*(11-6*C(2*pulse));p.tilt+=q*(shy?-12+5*sway:11*S(pulse-.65));
                if(shy){
                    p.turn-=9*q;
                    for(int i=0;i<2;i++)NearFace(p,i,Gate(l,d,.67,.74,i*.105),(i*2-1)*(57+20*C(2*pulse)),112+12*swing,202+8*sway);
                }
                p.wing+=q*((shy?-5:9)+10*swing);p.tail+=q*swing;f=shy?6:16;break;
            case Move.Horn:case Move.Cheek:
                bool horn=Current==Move.Horn;
                double recoil=q*(.82+.22*C(pulse*2))+.57*Peak(u,.17,.135);
                Shift(p,recoil,36,-74,-6,horn?-31:17);
                p.wing+=q*(horn?22+17*swing:11+10*swing);
                p.tilt+=q*(horn?11*S(3*pulse):-13+5*swing);p.turn-=q*12;p.tail+=q*S(2*pulse);
                NearFace(p,1,Gate(l,d,.6,.55),horn?148:96,horn?31:113,200+9*swing);
                f=horn?(u<.34?10:8):9;break;
            case Move.WingTouch:
                p.wing+=q*(-16+52*Smooth((u-.25)*4)+14*S(pulse*2));
                Shift(p,q,32*sway,-71*sway,-7*sway,34*swing);p.tilt+=q*13*sway;p.wind+=q*swing;f=5;break;
            case Move.Jump:
                // Ballistic flight between the crouch and the compression on contact.
                double v=Clamp((u-.2)/.55,0,1);
                double air=4*v*(1-v);
                double armPhase=Gate(l,d,.54,.59,.016);
                double liftArm=S(Math.PI*armPhase*.5);
                double crouch=Peak(u,.15,.15)+.92*Peak(u,.82,.14);
                p.rise=air*226;p.leg+=air*98+crouch*44;
                p.bend+=crouch*82-air*15;p.nod+=crouch*12-air*9;
                p.wing+=liftArm*48-crouch*7;p.wind+=liftArm*1.4;p.tail+=q*sway;
                for(int i=0;i<2;i++)Arm(p,i,liftArm,95+8*S(pulse+.17*i),116+9*sway,123+10*sway);
                p.tilt+=q*8*sway;f=3;break;
            case Move.Drag:
                q=Smooth(l*5);p.tilt+=drag*14;p.lean+=drag*93;p.hip+=drag*41;
                p.wing+=q*(33+16*S(l*8));p.tail-=drag;p.wind-=drag;p.leg+=q*43;
                for(int i=0;i<2;i++)Arm(p,i,q,51+9*S(l*8),58+10*S(l*8-.6),50);
                f=10;break;
            case Move.Land:
                p.bend+=72*Peak(u,.31,.31)-14*Peak(u,.66,.31);p.wing+=27*(1-u);p.leg+=29*q;p.tilt+=8*q;f=16;break;
            case Move.Wake:
                p.wing+=q*(25+9*swing);p.nod-=q*10;p.bend+=q*29*swing;p.tilt+=q*12*sway;f=u<.25?12:2;break;
            case Move.Pose:f=chosen;break;
        }
        p.face=(Current==Move.Rest||q>.26)?f:0;
        if(p.face!=0&&p.face!=2&&p.face!=14&&p.face!=4)p.lid=0;
        if(from!=null){double w=Smooth((t-crossAt)/(Current==Move.Land?.15:.34));if(w>=1)from=null;else Cross(from,p,w);}
        Follow(p,dt);
        last=p;return p;
    }
}
}
