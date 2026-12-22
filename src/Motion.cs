using System;
using System.Collections.Generic;
namespace Dragon {
public enum Move { Rest, Tilt, Hair, Stretch, Yawn, Wings, LookBack, Curl, Skirt, Knot, Rock, Fold, Wave, Search, Float, Doze, Pet, Blush, Horn, Cheek, WingTouch, TailTouch, Jump, Sulk, Drag, Land, Sleep, Wake, Pose, Walk, Greet, Nap, Dance, Basketball, Disgust }
public class Pose {
    public double tilt, nod, turn, bend, lean, rise, wing, tail, curl, wind, eyesX, eyesY, lid, t;
    public int face;
    public double[] arm=new double[2], upper=new double[2], lower=new double[2], hand=new double[2];
    public double ball,gameTime,pivot,stance;
    public double hip,roll,shoulders,leg,train,lockHair,fringe,pendant,tipLag,wingLag;
    public double[] reach={1,1},length={1,1},palm=new double[2],spread=new double[2];
    public double[] aim=new double[2],targetX=new double[2],targetY=new double[2];
    public bool still;
    public Pose(){for(int i=0;i<2;i++){upper[i]=22;lower[i]=34;hand[i]=36;spread[i]=1;}}

}
public partial class Motion {
    public const string GameName="篮球舞", DisgustName="嫌弃摆手";
    public const int DisgustFace=17;
    public const string DanceName="双手律动";
    public static readonly string[] Names={"日常","歪头看你","拂过发梢","舒展双臂","打哈欠","舒展双翼","回望龙尾","尾巴绕身","低头理裙","轻触发饰","拢袖轻晃","抱臂养神","挥手招呼","左右张望","振翅悬浮","瞌睡惊醒"};
    public static readonly string[] Faces={"平静","安睡","浅笑","开怀","好奇","疑惑","害羞","傲娇","不满","鼓脸","惊讶","委屈","困倦","哈欠","专注","得意","满足","嫌弃脸"};
    public static readonly double[] Times={0,3.2,4.3,5,4.1,5.8,4.1,6.2,4.2,3.6,5.4,7,3.2,4.5,5.8,8.4,2.3,3.3,2.7,2.7,2.6,3.3,1.58,4.3,86400,.62,86400,2.6,4.5,4.2,3.0,5,4.85,8.80,3.65};
    public Move Current;
    public double start, next=28, lastInput, nextBlink=2, blink=-1, lastPet=-20, lastTouch=-20, affection=0;
    public int chosen, streak, petCount;
    public bool auto=true, sleep=true, walk=false;
    public int pace=1;
    public string speech="";
    public double speakUntil;
    public int direction=1;
    readonly Random rand;
    readonly Queue<int> recent=new Queue<int>();
    double gx,gy;
    Pose last,from;
    double crossAt=-100;
    static double L(double a,double b,double q){return a+(b-a)*q;}
    static void Cross(Pose a,Pose b,double q){
        b.bend=L(a.bend,b.bend,q);b.tilt=L(a.tilt,b.tilt,q);b.nod=L(a.nod,b.nod,q);
        b.lean=L(a.lean,b.lean,q);b.turn=L(a.turn,b.turn,q);b.wing=L(a.wing,b.wing,q);
        b.tail=L(a.tail,b.tail,q);b.curl=L(a.curl,b.curl,q);b.rise=L(a.rise,b.rise,q);
        b.wind=L(a.wind,b.wind,q);b.hip=L(a.hip,b.hip,q);b.roll=L(a.roll,b.roll,q);
        b.ball=L(a.ball,b.ball,q);b.pivot=L(a.pivot,b.pivot,q);b.stance=L(a.stance,b.stance,q);
        if(a.ball>0 && b.gameTime==0)b.gameTime=a.gameTime;
        b.leg=L(a.leg,b.leg,q);b.shoulders=L(a.shoulders,b.shoulders,q);
        for(int i=0;i<2;i++){
            b.upper[i]=L(a.upper[i],b.upper[i],q);b.lower[i]=L(a.lower[i],b.lower[i],q);
            b.hand[i]=L(a.hand[i],b.hand[i],q);b.arm[i]=L(a.arm[i],b.arm[i],q);
            b.reach[i]=L(a.reach[i],b.reach[i],q);b.length[i]=L(a.length[i],b.length[i],q);
            b.palm[i]=L(a.palm[i],b.palm[i],q);b.spread[i]=L(a.spread[i],b.spread[i],q);
            b.aim[i]=L(a.aim[i],b.aim[i],q);
            if(a.aim[i]>0&&b.aim[i]>0){
                if(b.targetX[i]==0&&b.targetY[i]==0){b.targetX[i]=a.targetX[i];b.targetY[i]=a.targetY[i];}
                b.targetX[i]=L(a.targetX[i],b.targetX[i],q);b.targetY[i]=L(a.targetY[i],b.targetY[i],q);
            }
        }
    }
    public Motion(int seed) { rand=new Random(seed); Schedule(0); }
    public static double Clamp(double v,double a,double b){return Math.Max(a,Math.Min(v,b));}
    public static double Smooth(double v){v=Clamp(v,0,1);return v*v*(3-2*v);}
    static double S(double v){return Math.Sin(v);}
    static double Bell(double u,double edge){return Smooth(u/edge)*Smooth((1-u)/edge);}
    public void Schedule(double t){next=t+(20+40*rand.NextDouble())*(pace==0?.32:pace==2?2.5:1);}
    public int Pick(){
        int i; do {i=rand.Next(1,19);if(i>=16)i=(int)Move.Dance+i-16;} while(recent.Contains(i)||((i==3||i==14||i==7||i==(int)Move.Basketball||i==(int)Move.Disgust)&&rand.Next(3)!=0));
        recent.Enqueue(i);if(recent.Count>3)recent.Dequeue();return i;
    }
    public void Play(Move m,double t,string text=""){
        if(last!=null&&last.t<=t){from=last;crossAt=t;}else from=null;
        Current=m;start=t;speech=text;speakUntil=t+Math.Min(Times[(int)m]+.4,3.25);
        if(m==Move.Walk) direction=rand.Next(2)==0?-1:1;
        Schedule(t+(m==Move.Rest?0:Times[(int)m]));
    }
    public bool Approach(double t){
        var away=t-lastInput;lastInput=t;
        if(Current==Move.Sleep||Current==Move.Nap){Play(Move.Wake,t,"唔……你回来啦。");return true;}
        if(away>=90&&Current!=Move.Drag){Play(Move.Greet,t,affection>5?"刚才有点想你。":"欢迎回来。");return true;}
        return false;
    }
    public void Touch(string part,double t){
        if(Approach(t))return;
        streak=t-lastTouch<1.35?streak+1:1;lastTouch=t;
        if(part=="头发"){
            petCount=t-lastPet<4?petCount+1:1;lastPet=t;
            affection=Math.Min(30,affection+1);
            if(petCount>=3)Play(Move.Blush,t,"再摸下去，头发要乱了。");
            else Play(Move.Pet,t,affection>6?"再待一会儿吧。":"嗯……");
        }else if(streak>=4){
            affection=Math.Max(-10,affection-2);Play(Move.Sulk,t,"哼，先不理你了。");
        }else switch(part){
            case "龙角":Play(Move.Horn,t,"别碰角呀。");break;
            case "脸颊":Play(Move.Cheek,t,"又在捉弄我。");break;
            case "翅膀":Play(Move.WingTouch,t,"有点痒……");break;
            case "龙尾":Play(Move.TailTouch,t,"尾巴也算哦。");break;
            case "发饰":Play(Move.Knot,t,"喜欢这个结吗？");break;
            case "裙摆":Play(Move.Skirt,t,"裙摆沾到灰了吗？");break;
            case "手":Play(Move.Wave,t,"我在。");break;
            default:Play(Move.Tilt,t,"怎么啦？");break;
        }
    }
    public void Update(double t){
        if(Current!=Move.Rest && Current!=Move.Sleep && Current!=Move.Drag && t-start>=Times[(int)Current]){Current=Move.Rest;start=t;}
        if(Current!=Move.Rest)return;
        if(sleep && t-lastInput>=900){Play(Move.Sleep,t);return;}
        if(t>=next && auto){
            if(sleep && t-lastInput>=300 && rand.Next(2)==0)Play(Move.Nap,t);
            else if(walk&&rand.Next(4)==0)Play(Move.Walk,t);
            else {int i=Pick(); Play((Move)i,t,i==12&&rand.Next(2)==0?"休息一下眼睛吧。":"");}
        }
    }
}
}
