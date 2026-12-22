using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.IO;
using System.Runtime.CompilerServices;
namespace Dragon {
public sealed class Tex {
    public int w,h; public uint[] data;
    public Tex(int w,int h) {this.w=w;this.h=h;data=new uint[w*h];}
    public static Tex Load(string id){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(id))
        using(var im=new Bitmap(s)){
            var t=new Tex(im.Width,im.Height);
            var bits=im.LockBits(new Rectangle(0,0,t.w,t.h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            unsafe {fixed(uint* dest=t.data) Buffer.MemoryCopy((void*)bits.Scan0,dest,t.w*t.h*4,t.w*t.h*4);}
            im.UnlockBits(bits);return t;
        }
    }
    public Tex Copy(){var t=new Tex(w,h);data.CopyTo(t.data,0);return t;}
    public void Cut(params int[] xy){
        var pts=new Point[xy.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new Point(xy[2*i],xy[2*i+1]);
        using(var m=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(m))g.FillPolygon(Brushes.White,pts);
            var bits=m.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            unsafe {var p=(uint*)bits.Scan0;for(int i=0;i<w*h;i++)if(p[i]!=0)data[i]=0;}
            m.UnlockBits(bits);
        }
    }
}
public struct Pt {
    public double x,y;
    public Pt(double x,double y){this.x=x;this.y=y;}
    public static Pt operator+(Pt a,Pt b){return new Pt(a.x+b.x,a.y+b.y);}
    public static Pt operator-(Pt a,Pt b){return new Pt(a.x-b.x,a.y-b.y);}
    public static Pt operator*(Pt a,double v){return new Pt(a.x*v,a.y*v);}
}
struct V { public double x,y,u,v; }
public unsafe partial class Render {
    public const int W=1320,H=2040,X=210,Y=310;
    public double scale;
    int width,height;
    uint* dst;
    public Pose p;
    Tex body=Tex.Load("main"),wingL,wingR,left,right,tip,limbs=Tex.Load("limbs"),tail=Tex.Load("tail");
    uint[][] expressions=new uint[Motion.Faces.Length][];
    double sin,cos;
    int prevFace,curFace;double fadeAt=-99;
    const double Rad=Math.PI/180;
    static double S(double a){return Math.Sin(a);}
    static double C(double a){return Math.Cos(a);}
    static double B(double a){return a<0?0:a>1?1:a*a*(3-2*a);}
    static double Mix(double a,double b,double q){return a+(b-a)*q;}
    Tex Split(params int[] path){
        var t=body.Copy();body.Cut(path);
        for(int i=0;i<t.data.Length;i++)if(body.data[i]!=0)t.data[i]=0;
        return t;
    }
    public Render(){
        // Rig masks are in the coordinates of the approved artwork.
        wingL=Split(0,428,174,428,200,448,232,432,243,455,236,480,239,501,248,511,272,517,237,555,215,555,180,599,177,637,103,652,93,808,0,809);
        wingR=Split(940,420,737,420,707,451,682,431,660,451,670,480,667,501,659,511,633,517,668,555,691,555,711,587,741,604,766,632,813,670,821,802,940,802);
        left=Split(211,650,235,607,242,604,243,620,251,656,238,674,216,704,211,713,212,727,187,753,184,791,160,820,100,818,89,769,142,734,179,702,190,680);
        right=Split(697,650,674,607,666,604,665,620,659,656,672,674,693,704,696,714,695,726,719,753,724,791,752,820,820,818,827,769,765,734,727,702,717,680);
        tip=Split(0,1435,89,1435,97,1447,133,1470,137,1487,112,1500,143,1534,158,1550,170,1550,145,1583,60,1600,0,1600);
        // Round sleeve endpoints in joint space to keep the overlap inside the cuff.
        // Fade only the shoulder cap into the continuous shoulder drawing.
        for(int y=40;y<181;y++)for(int x=0;x<620;x++){
            int n=y*limbs.w+x;
            limbs.data[n]=Lerp(0,limbs.data[n],(int)(256*B((y-89)/92.0)));
        }
        Tex sheet=Tex.Load("expressions");
        Tex disgust=Tex.Load("disgust");
        for(int n=0;n<Motion.Faces.Length;n++){
            var arr=expressions[n]=new uint[160*132];
            int tile=n==Motion.DisgustFace?1:n;
            int cx=tile==0?0:new[]{160,474,788,1101}[(tile-1)%4],cy=tile==0?0:new[]{147,461,775,1088}[(tile-1)/4];
            for(int y=0;y<132;y++)for(int x=0;x<160;x++){
                int dx=x-80,dy=y-53;
                uint orig=body.data[(y+165)*940+x+373];int j=y*160+x;
                double mask=B((1-(dx*dx/5050.0+(dy-6)*(dy-6)/3690.0))*3.4);
                if(n==0||mask==0){arr[j]=orig;continue;}
                int sx=cx+(int)(dx*1.60),sy=cy+(int)((dy+dx*.046)*1.86);
                if(n==Motion.DisgustFace){
                    int px=634+(int)(dx*6.32),py=601+(int)((dy+dx*.046)*7.03);
                    arr[j]=Lerp(orig,disgust.data[py*disgust.w+px],(int)(mask*256));
                }else arr[j]=Lerp(orig,sheet.data[sy*sheet.w+sx],(int)(mask*256));
            }
        }
        foreach(Tex t in new[]{turn,limbs,tail,body,wingL,wingR,left,right,tip})
            for(int i=0;i<t.data.Length;i++)if(t.data[i]<(8u<<24))t.data[i]=0;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Lerp(uint a,uint b,int f){
        uint k=(uint)f,j=256-k;
        return ((((a&0x00ff00ff)*j+(b&0x00ff00ff)*k)>>8)&0x00ff00ff)|((((a>>8&0x00ff00ff)*j+(b>>8&0x00ff00ff)*k))&0xff00ff00);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Over(uint a,uint b){
        uint k=256-(b>>24);
        return b+((((a&0x00ff00ff)*k)>>8)&0x00ff00ff)+(((a>>8&0x00ff00ff)*k)&0xff00ff00);
    }
    void Face(){
        if(curFace!=p.face){prevFace=curFace;curFace=p.face;fadeAt=p.t;}
        var a=expressions[p.face];var b=expressions[1];int f=(int)(256*p.lid);
        int progress=(int)(256*B((p.t-fadeAt)/.09));
        if(p.t==0||p.still)progress=256;
        for(int y=0;y<132;y++){
            int j=(y+165)*940+373;
            for(int x=0;x<160;x++){
                int i=y*160+x;
                uint color=a[i];
                if((p.face==0||p.face==2||p.face==4||p.face==14)&&y>37&&y<71){
                    double dx=x<80?x-44:x-116;
                    double z=B((18-Math.Abs(dx))/7)*B((12-Math.Abs(y-53+dx*.05))/4);
                    double u=x-Motion.Clamp(p.eyesX,-1,1)*4.2*z,v=y-Motion.Clamp(p.eyesY,-1,1)*2.6*z;
                    int at=(int)v*160+(int)u;
                    if(z>0){int mix=(int)((u-(int)u)*256);
                        color=Lerp(Lerp(a[at],a[at+1],mix),Lerp(a[at+160],a[at+161],mix),(int)((v-(int)v)*256));}
                }
                if(progress<256)color=Lerp(expressions[prevFace][i],color,progress);
                body.data[j+x]=f==0?color:Lerp(color,b[i],f);
            }
        }
    }
    // Subpixel triangle scan conversion. Shared edges use the same half-open rule.
    void Tri(uint* map,int tw,int th,V a,V b,V c,int opacity){
        if(a.y>b.y){V t=a;a=b;b=t;} if(b.y>c.y){V t=b;b=c;c=t;} if(a.y>b.y){V t=a;a=b;b=t;}
        int y0=Math.Max(0,(int)Math.Ceiling(a.y)),y2=Math.Min(height,(int)Math.Ceiling(c.y));
        if(y2<=y0)return;
        double dx=b.x-a.x,dy=b.y-a.y, ex=c.x-a.x,ey=c.y-a.y,det=dx*ey-ex*dy;
        if(Math.Abs(det)<.000001)return;
        double du=((b.u-a.u)*ey-(c.u-a.u)*dy)/det,dv=((b.v-a.v)*ey-(c.v-a.v)*dy)/det;
        double mu=((c.u-a.u)*dx-(b.u-a.u)*ex)/det,mv=((c.v-a.v)*dx-(b.v-a.v)*ex)/det;
        int iu=(int)(du*65536),iv=(int)(dv*65536);
        for(int y=y0;y<y2;y++){
            double d=y-a.y,s=a.x+ex*d/ey,t=y<b.y?a.x+dx*d/dy:b.x+(c.x-b.x)*(y-b.y)/(c.y-b.y);
            int l=Math.Max(0,(int)Math.Ceiling(Math.Min(s,t))),r=Math.Min(width,(int)Math.Ceiling(Math.Max(s,t)));
            int u=(int)((a.u+du*(l-a.x)+mu*d)*65536),v=(int)((a.v+dv*(l-a.x)+mv*d)*65536);
            uint* outp=dst+width*y+l;
            for(int x=l;x<r;x++,u+=iu,v+=iv,outp++){
                if(clipTail && u>31457280 || tailFront && u<=31457280)continue;
                int i=u>>16,j=v>>16;
                if((uint)i>=(uint)(tw-1)||(uint)j>=(uint)(th-1))continue;
                uint* z=map+j*tw+i;
                if((z[0]|z[1]|z[tw]|z[tw+1])==0)continue;
                int f=(u>>8)&255,g=(v>>8)&255;
                uint src=Lerp(Lerp(z[0],z[1],f),Lerp(z[tw],z[tw+1],f),g);
                if(opacity<256)src=Lerp(0,src,opacity);
                *outp=src>=0xff000000?src:Over(*outp,src);
            }
        }
    }
    delegate Pt Transform(double x,double y);
    V[] row=new V[160];
    void Mesh(Tex tex,int x,int y,int w,int h,int nx,int ny,Transform fn,double alpha=1){
        if(alpha<.004)return;
        int opacity=(int)(256*alpha);
        fixed(uint* map=tex.data){
            for(int j=0;j<=ny;j++){
                V last=new V(),prev=new V();
                for(int i=0;i<=nx;i++){
                    double u=x+w*i/(double)nx,v=y+h*j/(double)ny;
                    Pt pt=fn(u,v);
                    V vert=new V{x=(pt.x+X)*scale-.5,y=(pt.y+Y-p.rise)*scale-.5,u=u,v=v};
                    V above=row[i];
                    if(i>0&&j>0){
                        Tri(map,tex.w,tex.h,prev,above,vert,opacity);
                        Tri(map,tex.w,tex.h,prev,vert,last,opacity);
                    }
                    row[i]=vert;prev=above;last=vert;
                }
            }
        }
    }
    public Pt Body(double x,double y){
        double chest=B((804-y)/482),head=B((429-y)/139),side=B((Math.Abs(x-453)-75)/155);
        double baseWeight=B((1564-y)/760),neck=B((575-y)/310);
        double xx=x-453,yy=y-290;
        double ax=xx*(cos-1)-yy*sin,ay=xx*sin+yy*(cos-1);
        double face=B((123-Math.Abs(xx))/64)*B((100-Math.Abs(y-221))/58);
        double dx=p.lean*chest+p.hip*(1-chest)*baseWeight+head*(ax+p.turn*(.46+face*.58));
        double dy=B((1460-y)/780)*p.bend+head*(ay+p.nod*(.45+face*.77));
        // Rotate shoulder and pelvic girdles in opposition, keeping the face rigid.
        double girdle=B((720-y)/270)*B((y-255)/93);
        dy+=girdle*(p.shoulders+xx*S(p.roll*Rad));
        dx-=girdle*(y-370)*S(p.roll*Rad)*.47;
        dy-=(1-chest)*baseWeight*xx*S(.43*p.roll*Rad);
        if(p.stance>0){
            double step=B((y-720)/690);
            // Translate the planted shoe as a unit. Spread the train outside the feet.
            double offset=-56*B((636-x)/176)+47*B((x-610)/200);
            dx+=step*p.stance*offset;
        }
        double knee=B((y-740)/267)*B((1460-y)/378);
        dx-=knee*p.leg*(.9-.53*side);
        dy+=knee*p.leg*(.13+.17*side);
        if(y>1010){
            double foot=B((y-1070)/395)*B((160-Math.Abs(x-397))/75);
            dy-=foot*p.leg*.57*B(p.rise/62);
            dx+=foot*p.leg*.25*B(p.rise/62);
        }
        
        if(y<85)dx+=B((83-y)/55)*B((68-Math.Abs(xx))/33)*(8*S(p.t*3)+p.fringe);
        if(y>230&&y<740){
            double hair=side*B((y-230)/160)*B((740-y)/190);
            dx+=hair*(p.wind*13+6*S(p.t*2-y*.006)+p.lockHair);
            dy+=hair*(p.wind*5+p.lean*.12);
        }
        double armStrength=p.arm[x<453?0:1];
        if(armStrength>.02 && y>325 && y<755){
            double follow=B((y-325)/103)*B((755-y)/227)*B((Math.Abs(xx)-85)/49)*armStrength;
            dy-=follow*B((p.upper[x<453?0:1]-12)/98)*54;
            dx+=(x<453?1:-1)*follow*12;
        }
        if(y>650){
            double train=side*B((y-650)/630);
            dx+=train*(8*S(p.t*1.9-y*.006)+p.wind*21+p.train);
            dy-=train*(.19*p.rise+.22*Math.Abs(p.train));
            if(x>660&&y<1480){
                double tailWeight=B((x-665)/112)*B((y-765)/250)*B((1480-y)/240);
                double sweep=Mix(p.tail,p.tipLag,B((y-815)/545));
                dx+=tailWeight*55*sweep;dy+=tailWeight*(28*sweep+10*S(p.t*2));
            }
            if(y<940)dx+=B((y-650)/160)*B((940-y)/110)*B((65-Math.Abs(x-565))/22)*(S(p.t*2.4)*7+p.pendant);
        }
        return new Pt(x+dx,y+dy);
    }
    void Wing(int s){
        double x0=s<0?267:642;Pt root=Body(x0,503);
        Mesh(s<0?wingL:wingR,s<0?0:614,408,320,418,13,13,delegate(double x,double y){
            double dx=x-x0,dy=y-503;
            double distal=B((Math.Abs(dx)-5)/205);
            double a=-s*(p.wing*(.78+.22*distal)+distal*(p.wingLag*.45+3*S(p.t*2.1))+s*p.roll*.67)*Rad;
            double fold=C((Math.Min(0,p.wing)*2.1)*Rad);
            return root+new Pt((dx*C(a)-dy*S(a))*fold,dx*S(a)+dy*C(a));
        });
    }
    static Pt Dir(double a,int side){return new Pt(side*S(a*Rad),C(a*Rad));}
    public struct Bones {
        public Pt shoulder,elbow,wrist,finger;
        public double upper,forearm,hand;
    }
    static double Angle(Pt v,int side,double near){
        double a=Math.Atan2(v.x*side,v.y)/Rad;
        return a+360*Math.Round((near-a)/360);
    }
    public Bones Joints(int i){
        int s=i*2-1;
        double a=p.upper[i],b=p.lower[i],c=p.hand[i];
        Pt shoulder=Body(i==0?354:552,366);
        Pt elbow=shoulder+Dir(a,s)*(190*p.length[i]);
        Pt wrist=elbow+Dir(b,s)*(161*p.reach[i]);
        if(p.aim[i]>0){
            // The elbow is free to move forward in depth. Solve its projection from
            // the wrist target, limiting extension to the length of both bones.
            Pt face=Body(453,218);
            Pt to=face+new Pt(p.targetX[i],p.targetY[i])-shoulder;
            double len=Math.Sqrt(to.x*to.x+to.y*to.y);
            if(len>345)to=to*(345/len);
            double ex=s*(94+Math.Min(68,Math.Abs(to.x)*.25));
            double ey=Math.Min(163,Math.Max(56,to.y+140));
            Pt e=new Pt(ex,ey);
            for(int j=0;j<4;j++){
                double r=Math.Sqrt(e.x*e.x+e.y*e.y);
                if(r>187)e=e*(187/r);
                Pt v=to-e;double m=Math.Sqrt(v.x*v.x+v.y*v.y);
                if(m>161)e=to-v*(161/m);
            }
            elbow=elbow+(shoulder+e-elbow)*p.aim[i];
            wrist=wrist+(shoulder+to-wrist)*p.aim[i];
            a=Angle(elbow-shoulder,s,a);b=Angle(wrist-elbow,s,b);
        }
        return new Bones{shoulder=shoulder,elbow=elbow,wrist=wrist,finger=wrist+Dir(c,s)*112,upper=a,forearm=b,hand=c};
    }
    void Arm(int index){
        int side=index==0?-1:1;
        double q=p.arm[index],opacity=B(q/.148);
        var bones=Joints(index);
        Pt joint=bones.shoulder,elbow=bones.elbow,wrist=bones.wrist;
        double a=bones.upper,b=bones.forearm,c=bones.hand;
        // Keep the painted resting hand on the same wrist during the takeoff.
        // Fading a stationary hand while the replacement moves produced a double image.
        if(q<.176){
            Pt pin=Body(index==0?214:694,674);
            Pt shift=wrist-pin;
            double rad=-side*(c-36)*Rad;
            Mesh(index==0?left:right,index==0?70:630,580,202,260,11,14,delegate(double x,double y){
                Pt v=Body(x,y)-pin;
                return pin+shift*B(q/.12)+new Pt(v.x*C(rad)-v.y*S(rad),v.x*S(rad)+v.y*C(rad));
            },1-B((q-.104)/.072));
        }
        if(q<.001)return;
        int cx=index==0?155:467;
        Mesh(limbs,cx-130,37,260,595,9,15,delegate(double x,double y){
            double dy=Math.Max(0,y-535);
            y-=dy*B((Math.Abs(x-cx)-15)/77);
            double f=(y-146)/452;
            Pt n=Dir(90+a,side)*side;
            return joint+(elbow-joint)*f+n*((x-cx)*(.434-.058*B((342-y)/160)));
        },opacity);
        double open=B((p.palm[index]-.42)/.51);
        if(open<.999)Forearm(index,cx,1,bones,opacity*(1-open*open));
        if(open>.001)Forearm(index,765,-side,bones,opacity*B(open*1.4));
    }
    void Forearm(int index,int cx,int flip,Bones bones,double opacity){
        int side=index*2-1;
        bool open=cx==765;
        Pt elbow=bones.elbow,wrist=bones.wrist;
        double b=bones.forearm,c=bones.hand;
        Mesh(limbs,cx-130,538,260,687,open?22:10,open?32:23,delegate(double x,double y){
            double cut=Math.Max(0,645-y);y+=cut*B((Math.Abs(x-cx)-14)/78);
            double z=B((y-858)/101),d=Mix(b,c,z);
            double lateral=(x-cx)*.433*flip;
            double along=(y-914)*.41;
            if(open&&y>988){
                double fold=1-p.spread[index];
                double knuckle=B((y-994)/98);
                double flex=fold*knuckle;
                lateral*=1-.52*flex;
                along-=Math.Max(0,y-1017)*.41*(1-C(1.53*flex));
            }
            Pt pt=y<914?elbow+(wrist-elbow)*((y-598)/316):wrist+Dir(c,side)*along;
            return pt+Dir(90+d,side)*(side*lateral);
        },opacity);
    }
    bool clipTail,tailFront;
    void Curl(){
        double q=p.curl;
        if(q<.005)return;
        // Cubic centre line, projected from behind the skirt to the foreground.
        Pt a=Body(142,1494-252*q),b=new Pt(-149,1450-314*q),c=new Pt(140,1760-275*q),d=new Pt(148+558*q,1550-380*q+15*S(p.t*2));
        Mesh(tail,2,260,2168,204,66,3,delegate(double x,double y){
            double t=x/2170,h=1-t;
            Pt pt=a*(h*h*h)+b*(3*h*h*t)+c*(3*t*t*h)+d*(t*t*t);
            Pt n=(b-a)*(h*h)+(c-b)*(2*h*t)+(d-c)*(t*t);
            double len=Math.Max(1,Math.Sqrt(n.x*n.x+n.y*n.y));
            return pt+new Pt(-n.y,n.x)*((y-374)*(.49+q*.24)/len);
        },B(q*4));
    }
    public void SetPose(Pose pose){
        p=pose;sin=S(p.tilt*Rad);cos=C(p.tilt*Rad);
    }
    public void Draw(IntPtr surface,int w,int h,Pose pose){
        dst=(uint*)surface;width=w;height=h;scale=h/(double)H;SetPose(pose);
        int key=(int)Math.Round(4*p.pivot);
        if(key>0){TurnBody(key);DrawBall(key);return;}
        Face(); Wing(-1);Wing(1);
        clipTail=true;Curl();clipTail=false;
        Mesh(tip,0,1420,182,195,9,8,delegate(double x,double y){
            return Body(x,y)+new Pt(-35*p.tipLag,18*S(p.t*1.9)+13*p.tipLag)*B((140-x)/90);
        },1-B(p.curl*4));
        Mesh(body,0,0,939,1671,34,64,Body);
        if(p.ball>0)DrawBall(0);
        Arm(0);Arm(1);tailFront=true;Curl();tailFront=false;
    }
}
}
