using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;

namespace Dragon {
    // World-space attachment points on the hair beside each cheek, using this frame's rig.
    struct HeadPins {
        public PointF Left,Right;
        public HeadPins(Render rig,Rectangle pet){
            Left=Project(rig.Body(330,228),rig.p.rise,pet);
            Right=Project(rig.Body(579,228),rig.p.rise,pet);
        }
        static PointF Project(Pt point,double rise,Rectangle pet){
            double s=pet.Height/(double)Render.H;
            return new PointF((float)(pet.Left+(point.x+Render.X)*s),(float)(pet.Top+(point.y+Render.Y-rise)*s));
        }
    }

    struct PanelLayout {
        public const int Unit=352;
        public Rectangle Bounds;
        public PointF Tip,Center; // absolute desktop coordinates, including negative monitor origins
        public int Side,Diameter;
        static int Span(int d,int extra){
            return (int)Math.Ceiling(.59*d)+(int)Math.Ceiling(.605*d)+extra+10;
        }
        static int HeightFor(int d){return (int)Math.Ceiling(.61*d)+(int)Math.Ceiling(.68*d);}
        public static PanelLayout Place(Rectangle area,Rectangle pet,HeadPins head,int preferred,int diameter){
            var usable=Rectangle.Inflate(area,-6,-6);
            int side=preferred%2==0?-1:1;
            int row=preferred/2;
            int extra=(int)Math.Round(pet.Height*(row==0?.016:row==1?.038:.078));
            int l=(int)Math.Floor(head.Left.X)-usable.Left+10;
            int r=usable.Right-(int)Math.Ceiling(head.Right.X)+10;
            int want=Span(diameter,extra);
            if((side<0?l:r)<want && (side<0?r:l)>(side<0?l:r))side=-side;
            PointF tip=side<0?head.Left:head.Right;
            int room=side<0?l:r;
            int d=Math.Min(diameter,Math.Min((int)(usable.Height/1.29),(int)((room-extra-10)/1.195)));
            while(d>=80 && (Span(d,extra)>room||HeightFor(d)>usable.Height))d--;
            if(d<80)return new PanelLayout();
            int w=Span(d,extra),h=HeightFor(d);
            int top=(int)Math.Ceiling(.61*d);
            double y=tip.Y+(row-1)*(.32*d+.021*pet.Height);
            int x=side<0?(int)Math.Floor(tip.X)+10-w:(int)Math.Ceiling(tip.X)-10;
            var bounds=new Rectangle(
                Math.Max(usable.Left,Math.Min(usable.Right-w,x)),
                (int)Motion.Clamp(Math.Round(y)-top,usable.Top,usable.Bottom-h),w,h);
            // Reserve a stable surface. Only the tail changes length near a screen edge.
            int outer=(int)Math.Ceiling(.59*d);
            // A panel forced down by the top edge needs clearance for the shoulder.
            double baseY=pet.Top+.264*pet.Height+(row-1)*(.32*d+.021*pet.Height);
            int inset=Math.Min((int)Math.Round(.023*pet.Height),Math.Max(0,(int)((usable.Top+top-baseY)*.30)));
            int extension=Math.Min(inset,side<0?bounds.Left-usable.Left:usable.Right-bounds.Right);
            bounds.Width+=extension;
            if(side<0)bounds.X-=extension;
            float cx=side<0?bounds.Left+outer:bounds.Right-outer;
            float cy=bounds.Top+top;
            tip.Y=(float)Motion.Clamp(tip.Y,bounds.Top+7,bounds.Bottom-7);
            return new PanelLayout{Bounds=bounds,Center=new PointF(cx,cy),Tip=tip,Side=side,Diameter=d};
        }
    }

    sealed class PortraitStyle:IDisposable {
        readonly Bitmap faces,neutral,disgust;
        readonly Color ink=Color.FromArgb(48,37,68);
        readonly Font font=new Font("KaiTi",25,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly StringFormat center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        static Bitmap Load(string id){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(id))
            using(var bitmap=new Bitmap(stream))return new Bitmap(bitmap);
        }
        public PortraitStyle(){faces=Load("expressions");disgust=Load("disgust");neutral=Load("main");}
        public void Dispose(){faces.Dispose();disgust.Dispose();neutral.Dispose();font.Dispose();center.Dispose();}
        void Face(Graphics g,Pose p){
            var state=g.Save();
            using(var clip=new GraphicsPath()){
                clip.AddEllipse(-160,-160,320,320);
                g.SetClip(clip);
                g.RotateTransform((float)p.tilt);
                if(p.face==0){
                    g.DrawImage(neutral,new RectangleF(-194,-192,388,388),new RectangleF(357,136,192,177),GraphicsUnit.Pixel);
                }else if(p.face==Motion.DisgustFace){
                    g.DrawImage(disgust,new RectangleF(-194,-192,388,388));
                }else{
                    int i=p.face-1;
                    float cell=faces.Width/4f;
                    g.DrawImage(faces,new RectangleF(-194,-192,388,388),
                        new RectangleF(i%4*cell,i/4*cell,cell,cell),GraphicsUnit.Pixel);
                }
                if(p.lid>0){
                    using(var fade=new ImageAttributes()){
                        var matrix=new ColorMatrix();matrix.Matrix33=(float)p.lid;fade.SetColorMatrix(matrix);
                        g.DrawImage(faces,new Rectangle(-194,-192,388,388),0,0,313,313,GraphicsUnit.Pixel,fade);
                    }
                }
            }
            g.Restore(state);
        }
        static void Spark(Graphics g,float x,float y,float size,Color tone){
            using(var b=new SolidBrush(tone))
            using(var path=new GraphicsPath()){
                path.AddBezier(x,y-size,x+1,y-2,x+2,y-1,x+size*.75f,y);
                path.AddBezier(x+size*.75f,y,x+2,y+1,x+1,y+2,x,y+size);
                path.AddBezier(x,y+size,x-1,y+2,x-2,y+1,x-size*.75f,y);
                path.AddBezier(x-size*.75f,y,x-2,y-1,x-1,y-2,x,y-size);
                g.FillPath(b,path);
            }
        }
        public void Paint(Graphics g,PanelLayout layout,Pose pose,string text,double scale){
            g.Clear(Color.Transparent);
            if(scale<.015)return;
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int side=layout.Side;
            float ratio=layout.Diameter/(float)PanelLayout.Unit;
            double dx=layout.Tip.X-layout.Center.X,dy=layout.Tip.Y-layout.Center.Y;
            float angle=(float)(Math.Atan2(dy,dx)*180/Math.PI);
            float reach=(float)(Math.Sqrt(dx*dx+dy*dy)/ratio);
            // Grow from the attachment point so it never drifts off the actor during a pop.
            float x=(float)(layout.Tip.X-layout.Bounds.Left-scale*dx);
            float y=(float)(layout.Tip.Y-layout.Bounds.Top-scale*dy);
            g.TranslateTransform(x,y);
            g.ScaleTransform(ratio*(float)scale,ratio*(float)scale);
            Color accent=pose.face==6||pose.face==9?Color.FromArgb(255,152,182):
                pose.face==11||pose.face==1||pose.face==12?Color.FromArgb(153,202,255):Color.FromArgb(210,177,255);
            using(var edge=new Pen(ink,4.5f){LineJoin=LineJoin.Round})
            using(var white=new Pen(Color.White,10){LineJoin=LineJoin.Round})
            using(var path=new GraphicsPath()){
                var rot=g.Save();
                g.RotateTransform(angle);
                float length=reach-169.4f;
                path.AddArc(-172,-172,344,344,10,340);
                path.AddBezier(169.4f,-29.9f,169.4f+length*.33f,-23,reach-length*.32f,-7,reach,0);
                path.AddBezier(reach,0,reach-length*.38f,5,169.4f+length*.19f,20,169.4f,29.9f);
                path.CloseFigure();
                g.DrawPath(white,path);g.FillPath(Brushes.White,path);g.DrawPath(edge,path);
                g.Restore(rot);
                Face(g,pose);
                using(var thin=new Pen(ink,2.5f))g.DrawEllipse(thin,-160,-160,320,320);
                var accents=g.Save();
                if(side<0)g.ScaleTransform(-1,1);
                Spark(g,-162,107,15,Color.White);Spark(g,-177,128,7,accent);
                g.TranslateTransform(122,-120);g.RotateTransform(-8);
                for(int j=0;j<3;j++){
                    using(var fill=new SolidBrush(accent))
                    using(var spike=new GraphicsPath()){
                        spike.AddPolygon(new[]{new Point(3,-9),new Point(15,-43-(j==1?11:0)),new Point(29,-37-(j==1?11:0))});
                        g.DrawPath(white,spike);g.FillPath(fill,spike);g.DrawPath(edge,spike);
                    }
                    g.RotateTransform(26);
                }
                g.Restore(accents);
                if(!String.IsNullOrEmpty(text)){
                    using(var caption=new GraphicsPath())
                    using(var brush=new SolidBrush(ink)){
                        caption.AddArc(-166,152,62,62,90,180);caption.AddArc(104,152,62,62,-90,180);caption.CloseFigure();
                        g.DrawPath(white,caption);g.FillPath(Brushes.White,caption);g.DrawPath(edge,caption);
                        g.DrawString(text,font,brush,new RectangleF(-164,154,328,62),center);
                    }
                }
            }
            g.Restore(state);
        }
    }

    // A separate owned, click-through layered window avoids clipping to the pet window.
    sealed class PortraitWindow:Form {
        protected override CreateParams CreateParams {
            get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80|0x08000000|0x20;return cp;}
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        readonly PortraitStyle art=new PortraitStyle();
        Surface surface;
        Size allocated;
        public int Presents;
        public PortraitWindow(){
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
        }
        public void Display(Form owner,PanelLayout panel,Pose pose,string caption,double scale){
            if(panel.Bounds.Size!=allocated){
                if(surface!=null)surface.Dispose();
                allocated=panel.Bounds.Size;surface=new Surface(allocated.Width,allocated.Height,false);
            }
            using(var g=surface.GraphicsForPanel())art.Paint(g,panel,pose,caption,scale);
            if(TopMost!=owner.TopMost)TopMost=owner.TopMost;
            if(!Visible){Bounds=panel.Bounds;Show(owner);}
            surface.Present(Handle,panel.Bounds.Location);Presents++;
        }
        protected override void Dispose(bool disposing){
            if(disposing&&art!=null&&!IsDisposed){if(surface!=null)surface.Dispose();art.Dispose();}
            base.Dispose(disposing);
        }
    }

    sealed class Portrait:IDisposable {
        public static readonly string[] Anchors={"左上方","右上方","左侧","右侧","左下方","右下方"};
        public const int DefaultSize=248;
        public bool Enabled=true;
        public int Size=DefaultSize,Anchor;
        PortraitWindow window;
        double start=-10,until,action=-1;
        int face=-1;
        public int Presents{get{return window==null?0:window.Presents;}}
        public void Dismiss(){if(window!=null&&window.Visible)window.Hide();}
        public void Reset(){Dismiss();face=-1;action=-1;until=0;}
        public void Dispose(){if(window!=null){window.Dispose();window=null;}}
        public bool Update(Form owner,Rectangle work,Motion motion,Render rig,Pose p,double now,bool talk){
            if(!Enabled||motion.Current==Move.Rest||p.pivot>.1){Reset();return false;}
            var layout=PanelLayout.Place(work,owner.Bounds,new HeadPins(rig,owner.Bounds),Anchor,Size);
            if(layout.Diameter==0){Dismiss();return false;}
            bool explicitNeutral=motion.Current==Move.Pose&&motion.chosen==0;
            if(p.face==0&&!explicitNeutral){Dismiss();return true;}
            if(action!=motion.start||face!=p.face){
                if(action!=motion.start||now>until)start=now;
                action=motion.start;face=p.face;
                double end=action+Motion.Times[(int)motion.Current]*.92;
                until=Math.Min(now+2.85,end);
            }
            double u=(now-start)/.29;
            double scale=u<1?1+1.9*Math.Pow(u-1,3)+.9*Math.Pow(u-1,2):1;
            scale*=Motion.Smooth((until-now)/.19);
            if(scale<.015){Dismiss();return true;}
            if(window==null)window=new PortraitWindow();
            window.Display(owner,layout,p,talk&&now<motion.speakUntil?motion.speech:"",scale);
            return true;
        }
    }
}
