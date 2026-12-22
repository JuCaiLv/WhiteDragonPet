using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
namespace Dragon {
class Checks {
    static void Require(bool valid,string name){if(!valid)throw new InvalidDataException(name);}
    static void Logic(){
        var m=new Motion(214);var seen=new HashSet<int>();var last=new Queue<int>();
        for(int i=0;i<500;i++){
            m.Schedule(0);Require(m.next>=20&&m.next<=60,"random delay");
            int n=m.Pick();Require(!last.Contains(n),"idle repeat");last.Enqueue(n);if(last.Count>3)last.Dequeue();seen.Add(n);
        }
        Require(seen.Count==18,"all 18 idles");
        m.Update(m.next+.1);Require(m.Current!=Move.Rest,"scheduler");
        m=new Motion(78);m.auto=false;m.Update(901);Require(m.Current==Move.Sleep,"sleep");
        m.Approach(910);Require(m.Current==Move.Wake,"wake");
        m.Touch("头发",912);m.Touch("头发",912.7);m.Touch("头发",913.5);Require(m.Current==Move.Blush,"pet");
        var zones=new[]{new Point(340,77),new Point(454,142),new Point(538,169),new Point(425,234),new Point(118,553),new Point(750,736),new Point(842,1220),new Point(554,1380),new Point(470,600)};
        var expected=new[]{Move.Horn,Move.Pet,Move.Knot,Move.Cheek,Move.WingTouch,Move.Wave,Move.TailTouch,Move.Skirt,Move.Tilt};
        for(int i=0;i<zones.Length;i++){
            string name=Desktop.Zone(zones[i].X,zones[i].Y);m.Touch(name,930+5*i);Require(m.Current==expected[i],name);
        }
        m=new Motion(81);for(int i=0;i<4;i++)m.Touch("龙角",i*.55);
        Require(m.Current==Move.Sulk,"sulk");
        foreach(Move move in Enum.GetValues(typeof(Move))){
            m=new Motion(43);m.Play(move,0);m.auto=false;
            var duration=Math.Min(10,Motion.Times[(int)move]);
            for(int k=0;k<=120;k++){
                Pose p=m.Sample(duration*k/120,.016,.25,-.25);
                Require(p.face>=0 && p.face<Motion.Faces.Length && !double.IsNaN(p.rise+p.wing+p.tilt),move.ToString());
            }
            if(move!=Move.Sleep&&move!=Move.Drag)Require(m.Current==Move.Rest,"return "+move);
        }
        File.WriteAllText("preview/test.txt","PASS 500 schedules, 18 non-repeating idles, 9 hit zones, sleep/wake, repeated taps, all motion states.\r\n");
    }
    static void PanelChecks(){
        int count=0;
        var renderer=new Render();
        using(var tiny=new Surface(330,510))tiny.RenderFrame(renderer,new Pose());
        foreach(var work in new[]{new Rectangle(0,0,1920,1080),new Rectangle(-1280,40,1280,680),new Rectangle(45,-1024,1024,978),new Rectangle(0,0,800,560)}){
            foreach(int height in new[]{280,510,860,1090,1420}){
                int h=Math.Min(height,(int)(work.Height*1.07)),w=(int)Math.Ceiling(h*Render.W/(double)Render.H);
                foreach(double dx in new[]{-.05,.0,.28,.5,.95,1.0})
                foreach(double dy in new[]{-.05,.0,.5,1.0})
                for(int i=0;i<6;i++)foreach(int size in new[]{144,192,248,304,352,400,448}){
                    var pet=new Rectangle(work.Left+(int)((work.Width-w)*dx),work.Top+(int)((work.Height-h)*dy),w,h);
                    var pins=new HeadPins(renderer,pet);
                    var box=PanelLayout.Place(work,pet,pins,i,size);
                    Require(box.Diameter>0&&box.Diameter<=size&&work.Contains(box.Bounds),"work bounds "+box.Bounds);
                    PointF attach=box.Side==-1?pins.Left:pins.Right;
                    Require(Math.Abs(attach.X-box.Tip.X)<.01&&Math.Abs(attach.Y-box.Tip.Y)<.01,"detached tip");
                    Require((box.Center.X-box.Tip.X)*box.Side>box.Diameter*.54,"covers face");
                    count++;
                }
            }
        }
        var large=new Rectangle(0,0,1920,1080);var middle=new Rectangle(795,280,330,510);
        var centerPins=new HeadPins(renderer,middle);
        for(int j=0;j<6;j++){
            var q=PanelLayout.Place(large,middle,centerPins,j,248);
            Require(q.Side==(j%2==0?-1:1)&&q.Diameter==248,"preference");
            if(j>=2)Require(q.Bounds.Y>PanelLayout.Place(large,middle,centerPins,j-2,248).Bounds.Y,"row");
        }
        var leftEdge=new Rectangle(0,-47,557,860);var rightEdge=new Rectangle(1570,570,330,510);
        Require(PanelLayout.Place(large,leftEdge,new HeadPins(renderer,leftEdge),0,248).Side==1,"left edge flip");
        Require(PanelLayout.Place(large,rightEdge,new HeadPins(renderer,rightEdge),1,248).Side==-1,"right edge flip");
        using(var art=new PortraitStyle())
        using(var rimg=new Bitmap(830,640))
        using(var g=Graphics.FromImage(rimg))
        using(var petSurface=new Surface(396,612)){
            for(int i=0;i<2;i++){
                var pet=new Rectangle(i==0?405:15,4,396,612);
                var work=new Rectangle(0,0,830,640);
                
                using(var bg=new System.Drawing.Drawing2D.LinearGradientBrush(work,Color.FromArgb(46,47,75),Color.FromArgb(112,101,147),50))
                    g.FillRectangle(bg,work);
                var m=new Motion(99);m.Play(i==0?Move.Blush:Move.Horn,0);
                var pose=m.Sample(i==0?1.36:.73,.016,0,0);pose.still=true;
                petSurface.RenderFrame(renderer,pose);petSurface.CopyTo(g,pet.Left,pet.Top);
                var box=PanelLayout.Place(work,pet,new HeadPins(renderer,pet),0,274);
                using(var plate=new Surface(box.Bounds.Width,box.Bounds.Height,false)){
                    using(var p=plate.GraphicsForPanel())art.Paint(p,box,pose,i==0?"再摸下去，头发要乱了。":"别碰角呀。",1);
                    plate.CopyTo(g,box.Bounds.Left,box.Bounds.Top);
                }
                rimg.Save("preview/portrait-"+(i==0?"left":"flip")+".png",ImageFormat.Png);
            }
            using(var pic=new Bitmap(860,890))
            using(var ctx=Graphics.FromImage(pic))
            using(var frame=new Surface(557,860)){
                var rect=new Rectangle(0,0,pic.Width,pic.Height);
                for(int n=0;n<3;n++){
                    var pet=n==0?new Rectangle(23,-47,557,860):new Rectangle(290,25,557,860);
                    var m=new Motion(6);m.Play(n==2?Move.Jump:Move.Blush,0);
                    var pose=m.Sample(n==2?.66:1.2,.016,0,0);pose.still=true;
                    ctx.Clear(Color.FromArgb(72,69,104));
                    frame.RenderFrame(renderer,pose);frame.CopyTo(ctx,pet.Left,pet.Top);
                    var layout=PanelLayout.Place(rect,pet,new HeadPins(renderer,pet),n==0?5:0,248);
                    using(var plate=new Surface(layout.Bounds.Width,layout.Bounds.Height,false)){
                        using(var p=plate.GraphicsForPanel())art.Paint(p,layout,pose,n==2?"":"再摸下去，头发要乱了。",1);
                        plate.CopyTo(ctx,layout.Bounds.Left,layout.Bounds.Top);
                    }
                    pic.Save("preview/head-"+n+".png",ImageFormat.Png);
                }
            }
            // A motion frame and its panel must share a transformed cheek attachment
            // throughout the pop animation, not just at the resting scale.
            foreach(Move move in new[]{Move.Tilt,Move.Blush,Move.Jump,Move.Float,Move.Drag,Move.Dance,Move.Disgust,Move.Basketball}){
                var m=new Motion(27);m.Play(move,0);
                foreach(double time in new[]{.3,.65,1.0}){
                    var pose=m.Sample(time,1.0/60,.7,-.6,.8);
                    petSurface.RenderFrame(renderer,pose);
                    var pet=new Rectangle(740,240,396,612);
                    var pins=new HeadPins(renderer,pet);
                    for(int pos=0;pos<6;pos++){
                        var layout=PanelLayout.Place(large,pet,pins,pos,248);
                        var pin=layout.Side<0?pins.Left:pins.Right;
                        var joint=new Point((int)Math.Round(pin.X)-layout.Bounds.Left,(int)Math.Round(pin.Y)-layout.Bounds.Top);
                        using(var layer=new Surface(layout.Bounds.Width,layout.Bounds.Height,false)){
                            foreach(double scale in new[]{.43,1.03,1.0}){
                                using(var p=layer.GraphicsForPanel())art.Paint(p,layout,pose,"",scale);
                                Require(layer.Inside(joint),"tail detached "+move+" "+pos+" "+scale);
                            }
                        }
                    }
                }
            }
            for(int i=0;i<Motion.Faces.Length;i++){
                foreach(int anchor in new[]{0,1,4,5}){
                    var box=PanelLayout.Place(large,middle,centerPins,anchor,248);
                    using(var plate=new Surface(box.Bounds.Width,box.Bounds.Height,false)){
                        using(var p=plate.GraphicsForPanel())art.Paint(p,box,new Pose{face=i,tilt=-7},"再摸下去，头发要乱了。",1.03);
                        for(int x=0;x<box.Bounds.Width;x++)
                            Require(!plate.Inside(new Point(x,0))&&!plate.Inside(new Point(x,box.Bounds.Height-1)),"vertical clipping");
                        for(int y=0;y<box.Bounds.Height;y++)
                            Require(!plate.Inside(new Point(0,y))&&!plate.Inside(new Point(box.Bounds.Width-1,y)),"horizontal clipping");
                    }
                }
            }
        }
        File.AppendAllText("preview/test.txt","PASS "+count+" screen placement cases, 432 animated tip checks, 18 face tiles, edge checks at peak scale.\r\n");
    }
    public static void Check(){
        Logic();PanelChecks();var r=new Render();Rhythm.Test(r);RoutineChecks.Run(r);
        const int w=330,h=510;
        using(var sheet=new Bitmap(w*4,h*4))
        using(var g=Graphics.FromImage(sheet))
        using(var frame=new Surface(w,h))
        using(var font=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel)){
            g.Clear(Color.FromArgb(48,45,62));
            for(int i=0;i<16;i++){
                var m=new Motion(145);m.Play((Move)i,0);m.nextBlink=800;
                var p=m.Sample(Motion.Times[i]*(i==10?.61:.52),.1,0,0);
                p.still=true;frame.RenderFrame(r,p);int x=i%4*w,y=i/4*h;frame.CopyTo(g,x,y);
                g.DrawString(Motion.Names[i],font,Brushes.Lavender,x+14,y+12);
            }
            sheet.Save("preview/moves.png");
        }
        using(var faces=new Bitmap(4*260,4*240))
        using(var g=Graphics.FromImage(faces))
        using(var frame=new Surface(1320,2040))
        using(var font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel)){
            g.Clear(Color.FromArgb(48,45,62));
            for(int i=0;i<16;i++){
                var p=new Pose{face=i+1,t=0};
                p.still=true;frame.RenderFrame(r,p);
                int x=i%4*260,y=i/4*240;
                g.SetClip(new Rectangle(x+3,y+3,254,206));
                frame.CopyTo(g,x+130-453-210,y-96-310);
                g.ResetClip();g.DrawString(Motion.Faces[i+1],font,Brushes.Lavender,x+115,y+211);
            }
            faces.Save("preview/faces.png");
        }
    }
    // Frames are written to stdout only for the local preview exporter.
    public static void Video(bool additions){
        const int w=528,h=816;
        var r=new Render();var m=new Motion(10);m.auto=false;
        using(var stdout=Console.OpenStandardOutput())
        using(var frame=new Surface(w,h))
        using(var scene=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
        using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Regular,GraphicsUnit.Pixel)){
            byte[] buf=new byte[w*h*4];double t=0;
            foreach(int i in additions?new[]{(int)Move.Basketball,(int)Move.Disgust}:new[]{(int)Move.Basketball,(int)Move.Disgust,(int)Move.Dance,12,(int)Move.Jump,(int)Move.Blush,14,1,5,7,3,2,4,6,8,9,10,11,13,15}){
                m.Play((Move)i,t);m.nextBlink=t+2.5;
                for(int j=0;j<(int)(Motion.Times[i]*60);j++){
                    var p=m.Sample(t,1.0/60,.32*Math.Sin(t*1.5),-.2);frame.RenderFrame(r,p);
                    using(var g=Graphics.FromImage(scene)){
                        g.Clear(Color.FromArgb(46,43,60));frame.CopyTo(g,0,0);
                        string name=i==(int)Move.Basketball?Motion.GameName:i==(int)Move.Disgust?Motion.DisgustName:i==(int)Move.Dance?Motion.DanceName:i==(int)Move.Jump?"开心跳跃":i==(int)Move.Blush?"害羞":Motion.Names[i];
                        g.DrawString(name,font,Brushes.Lavender,21,20);
                    }
                    var bits=scene.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                    Marshal.Copy(bits.Scan0,buf,0,buf.Length);scene.UnlockBits(bits);
                    stdout.Write(buf,0,buf.Length);t+=1.0/60;
                }
            }
        }
    }
}
}
