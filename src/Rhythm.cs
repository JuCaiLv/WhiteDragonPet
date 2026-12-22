using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
namespace Dragon {
class Rhythm {
    static double Distance(Pt x,Pt y){
        double a=x.x-y.x,b=x.y-y.y;return Math.Sqrt(a*a+b*b);
    }
    static void CheckMovement(Render r){
        double maxStep=0,maxDance=0,maxAcceleration=0;
        string worst="",abrupt="";
        double minX=1000,maxX=-1000,minY=1000,maxY=-1000;
        {
            foreach(Move move in Enum.GetValues(typeof(Move))){
                var m=new Motion(42);m.auto=false;m.Play(move,0);
                int frames=(int)(Math.Min(10,Motion.Times[(int)move])*60)+10;
                Pt[] prev=new Pt[3],delta=new Pt[3];
                for(int n=0;n<=frames;n++){
                    var p=m.Sample(n/60.0,1/60.0,.17,-.05);
                    r.SetPose(p);
                    Pt[] points={r.Joints(0).finger,r.Joints(1).finger,r.Body(453,218)};
                    if(move==Move.Dance && n>=63 && n<147){
                        Pt hip=r.Body(453,720);
                        minX=Math.Min(minX,hip.x);maxX=Math.Max(maxX,hip.x);
                        minY=Math.Min(minY,points[2].y);maxY=Math.Max(maxY,points[2].y);
                    }
                    for(int i=0;i<3;i++){
                        Pt pos=points[i]-new Pt(0,p.rise);
                        Pt speed=pos-prev[i];
                        if(n>0){
                            double step=Distance(pos,prev[i]);
                            if(double.IsNaN(step))throw new Exception("NaN "+move);
                            if(step>maxStep){maxStep=step;worst=move+" frame "+n;}
                            if(move==Move.Dance)maxDance=Math.Max(maxDance,step);
                            double change=Distance(speed,delta[i]);
                            if(n>1&&change>maxAcceleration){maxAcceleration=change;abrupt=move+" frame "+n;}
                        }
                        delta[i]=speed;prev[i]=pos;
                    }
                }
            }
        }
        int checks=0;
        foreach(Move a in new[]{Move.Dance,Move.Jump,Move.Wave,Move.Blush,Move.Float,Move.Fold,Move.Stretch,Move.Basketball,Move.Disgust})
        foreach(Move b in new[]{Move.Drag,Move.Pet,Move.Horn,Move.Cheek,Move.Jump,Move.Dance,Move.Disgust,Move.Basketball}){
            var m=new Motion(44);m.auto=false;m.Play(a,0);
            for(int j=0;j<53;j++)r.SetPose(m.Sample(j/60.0,1.0/60,0,0));
            var start=r.Joints(0).finger;
            // Compare the two poses at the same instant. Springs advance even with no new input.
            m.Play(b,52/60.0);
            r.SetPose(m.Sample(52/60.0,0,0,0));
            double gap=Distance(start,r.Joints(0).finger);
            if(gap>.01)throw new Exception("Interrupted "+a+" to "+b+" gap "+gap);
            for(int j=53;j<90;j++){
                var before=r.Joints(0).finger;
                r.SetPose(m.Sample(j/60.0,1.0/60,0,0));
                double distance=Distance(before,r.Joints(0).finger);
                if(double.IsNaN(distance)||distance>140)throw new Exception("Discontinuity "+a+" to "+b);
            }
            checks++;
        }
        File.AppendAllText("preview/test.txt","PASS "+checks+" interrupted motion transitions."+Environment.NewLine);
        File.AppendAllText("preview/test.txt",String.Format("60 Hz rig, default size. Max fingertip/head travel {0:F2}px ({1}), delta {2:F2}px ({3}). Dance max step {4:F2}px, hip span {5:F2}px, head travel Y {6:F2}px.\r\n",maxStep/4,worst,maxAcceleration/4,abrupt,maxDance/4,(maxX-minX)/4,(maxY-minY)/4));
        if(maxDance>56||maxAcceleration>36)throw new Exception("Discontinuous movement");
        if(maxX-minX<82||maxY-minY<26)throw new Exception("Lost dance cadence");
    }
    public static void Test(Render r){
        CheckMovement(r);
        using(var stage=new Bitmap(770,510))
        using(var g=Graphics.FromImage(stage))
        using(var art=new PortraitStyle())
        using(var scene=new Surface(330,510)){
            var m=new Motion(15);m.Play(Move.Dance,0);
            Pose p=null;
            for(int n=0;n<=62;n++)p=m.Sample(n/60.0,1.0/60,0,0);
            var pet=new Rectangle(195,0,330,510);
            g.Clear(Color.FromArgb(48,45,62));p.still=true;
            scene.RenderFrame(r,p);scene.CopyTo(g,pet.Left,pet.Top);
            var panel=PanelLayout.Place(new Rectangle(0,0,770,510),pet,new HeadPins(r,pet),3,192);
            using(var surface=new Surface(panel.Bounds.Width,panel.Bounds.Height,false)){
                using(var clip=surface.GraphicsForPanel())art.Paint(clip,panel,p,"",1);
                surface.CopyTo(g,panel.Bounds.Left,panel.Bounds.Top);
            }
            stage.Save("preview/v13/reaction.png");
        }
        using(var sheet=new Bitmap(1350,1320))
        using(var g=Graphics.FromImage(sheet))
        using(var frame=new Surface(396,612)){
            g.Clear(Color.FromArgb(48,45,62));
            var m=new Motion(12);m.auto=false;m.Play(Move.Dance,0);
            for(int j=0;j<288;j++){
                var p=m.Sample(j/60.0,1.0/60,0,0);
                int i=Array.IndexOf(new[]{7,13,19,24,30,54,59,64,69,74,79,84,89,94,99,255,261,268,274,282},j);
                if(i<0)continue;
                frame.RenderFrame(r,p);
                int x=i%5*270,y=i/5*330;
                g.SetClip(new Rectangle(x,y,270,328));frame.CopyTo(g,x-63,y-65);g.ResetClip();
            }
            sheet.Save("preview/rhythm.png");
        }
    }
}
}
