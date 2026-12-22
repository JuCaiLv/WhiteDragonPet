using System;
using System.IO;
using System.Drawing;
namespace Dragon {
static class RoutineChecks {
    public static void Run(Render r){
        Directory.CreateDirectory("preview/v14");
        var m=new Motion(75);
        m.Play(Move.Basketball,0);
        int floors=0,contacts=0;
        Pt last=new Pt();
        double largest=0;
        // Sample at 100 Hz to include exact contact and floor times.
        for(int j=0;j<=880;j++){
            Pose p=m.Sample(j*.01,.01,0,0);r.SetPose(p);
            int key=(int)Math.Round(p.pivot*4);double squash;
            Pt at=r.BallPosition(key,out squash);
            if(j>=64&&j<=784){
                if((j-64)%60==30){
                    if(Math.Abs(at.y+111*(1-squash)-1653)>.01)throw new Exception("Missed bounce");
                    floors++;
                }
                if((j-64)%60==0){
                    if(key==0){
                        var hand=r.Joints(Motion.Hands[(j-64)/60]);
                        var palm=hand.wrist*.49+hand.finger*.51;
                        if(Math.Abs(at.x-palm.x)>8||Math.Abs(at.y-palm.y-94)>1)throw new Exception("Lost contact "+j);
                    }else if(key!=4)throw new Exception("Caught during pivot");
                    contacts++;
                }
                if(at.x-111*(1+squash)<-210 || at.x+111*(1+squash)>1110)throw new Exception("Ball clipped");
                double dx=at.x-last.x,dy=at.y-last.y;
                largest=Math.Max(largest,Math.Sqrt(dx*dx+dy*dy));
            }
            last=at;
        }
        if(largest>70||floors!=12||contacts!=13)throw new Exception("Ball travel "+largest);
        File.AppendAllText("preview/test.txt",String.Format("PASS {0} bounces, {1} contact beats, max ball step at 100 Hz {2:F2}px at default size.\r\n",floors,contacts,largest*.25));
        using(var image=new Bitmap(730,674))
        using(var g=Graphics.FromImage(image))
        using(var art=new PortraitStyle())
        using(var scene=new Surface(436,674)){
            m=new Motion(32);m.Play(Move.Disgust,0);
            Pose p=null;
            for(int j=0;j<=69;j++)p=m.Sample(j/60.0,1.0/60,0,0);
            if(p.face!=Motion.DisgustFace)throw new Exception("Wrong expression");
            var pet=new Rectangle(52,0,436,674);
            g.Clear(Color.FromArgb(46,43,60));p.still=true;
            scene.RenderFrame(r,p);scene.CopyTo(g,pet.Left,pet.Top);
            var box=PanelLayout.Place(new Rectangle(0,0,image.Width,image.Height),pet,new HeadPins(r,pet),3,268);
            using(var bubble=new Surface(box.Bounds.Width,box.Bounds.Height,false)){
                using(var clip=bubble.GraphicsForPanel())art.Paint(clip,box,p,"",1);
                bubble.CopyTo(g,box.Bounds.Left,box.Bounds.Top);
            }
            image.Save("preview/v14/reaction.png");
        }
    }
}
}
