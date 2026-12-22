using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Globalization;
namespace Dragon {
public class Surface:IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public int size,w,h;public short planes,bpp;public int compression,bytes,x,y,colors,important;}
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend {public byte op,flags,a,format;}
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header bmi,int use,out IntPtr pixels,IntPtr sec,int off);
    [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32")] static extern bool DeleteDC(IntPtr h);
    [DllImport("user32",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr wnd,IntPtr dest,ref Point pos,ref Size size,IntPtr source,ref Point zero,int key,ref Blend blend,int flags);
    [DllImport("kernel32",EntryPoint="RtlZeroMemory")] static extern void Zero(IntPtr ptr,UIntPtr len);
    IntPtr dc,dib,old,pixels,high;
    int w,h,ss;Bitmap image;
    public Graphics GraphicsForPanel(){return Graphics.FromImage(image);}
    public Surface(int width,int height,bool supersample=true){
        w=width;h=height;ss=supersample&&h<=740?2:1;
        dc=CreateCompatibleDC(IntPtr.Zero);
        var info=new Header {size=40,w=w,h=-h,planes=1,bpp=32};
        dib=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
        if(dib==IntPtr.Zero)throw new Exception("桌面画布初始化失败。");
        old=SelectObject(dc,dib);
        image=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,pixels);
        high=ss>1?Marshal.AllocHGlobal(w*h*16):pixels;
    }
    public unsafe void RenderFrame(Render engine,Pose pose){
        Zero(high,(UIntPtr)(uint)(w*h*ss*ss*4));
        engine.Draw(high,w*ss,h*ss,pose);
        if(ss==1)return;
        uint* inp=(uint*)high,output=(uint*)pixels;
        for(int y=0;y<h;y++){
            uint* a=inp+4*w*y;
            for(int x=0;x<w;x++,a+=2,output++){
                uint i=a[0],j=a[1],k=a[2*w],l=a[2*w+1];
                if((i|j|k|l)==0){*output=0;continue;}
                const uint mask=0x00ff00ff;
                *output=((((i&mask)+(j&mask)+(k&mask)+(l&mask)+0x20002)>>2)&mask)|
                    (((((i>>8)&mask)+((j>>8)&mask)+((k>>8)&mask)+((l>>8)&mask)+0x20002)<<6)&0xff00ff00);
            }
        }
    }
    public unsafe bool Inside(Point q){
        return q.X>=0&&q.X<w&&q.Y>=0&&q.Y<h&&((uint*)pixels)[q.Y*w+q.X]>=0x40000000;
    }
    public void Overlay(string text,double alpha,bool stat){
        if(String.IsNullOrEmpty(text)||alpha<=.01)return;
        int a=Math.Min(255,(int)(alpha*255));
        using(var g=Graphics.FromImage(image))
        using(var f=new Font("Microsoft YaHei UI",Math.Max(11,Math.Min(18,w/24f)),FontStyle.Regular,GraphicsUnit.Pixel))
        using(var path=new GraphicsPath())
        using(var brush=new SolidBrush(Color.FromArgb(a,251,249,255)))
        using(var ink=new SolidBrush(Color.FromArgb(a,64,48,90)))
        using(var edge=new Pen(Color.FromArgb(a,184,169,212),1.3f)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            int bw=Math.Min(w-6,(int)g.MeasureString(text,f).Width+28),bh=(int)f.GetHeight()+14;
            int x=(w-bw)/2,y=stat?h-bh-3:Math.Max(3,(h*3/20-bh)/2);
            var box=new Rectangle(x,y,bw,bh);
            path.AddArc(x,y,bh,bh,90,180);path.AddArc(x+bw-bh,y,bh,bh,-90,180);path.CloseFigure();
            g.FillPath(brush,path);g.DrawPath(edge,path);g.DrawString(text,f,ink,box,fmt);fmt.Dispose();
        }
    }
    public void CopyTo(Graphics g,int x,int y){g.DrawImageUnscaled(image,x,y);}
    public void Present(IntPtr handle,Point dest){
        Point zero=new Point();Size size=new Size(w,h);var blend=new Blend{a=255,format=1};
        if(!UpdateLayeredWindow(handle,IntPtr.Zero,ref dest,ref size,dc,ref zero,0,ref blend,2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Dispose(){
        image.Dispose();if(ss>1)Marshal.FreeHGlobal(high);
        SelectObject(dc,old);DeleteObject(dib);DeleteDC(dc);
    }
}
class Desktop:Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
    [DllImport("user32.dll")] static extern int MsgWaitForMultipleObjectsEx(uint count,IntPtr handles,uint ms,uint queue,uint flags);
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG msg,IntPtr hwnd,uint min,uint max,uint remove);
    [StructLayout(LayoutKind.Sequential)] struct MSG {public IntPtr hwnd;public uint msg;public IntPtr w,l;public uint time;public Point p;public uint priv;}
    protected override CreateParams CreateParams {
        get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80|0x08000000;return cp;}
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    public readonly Motion motion=new Motion(Environment.TickCount);
    readonly Render engine=new Render();
    Surface canvas;
    readonly Portrait portrait=new Portrait();
    Stopwatch clock=Stopwatch.StartNew();
    double now,prev,next,statTime,fps,dragV,hover=-1,lastHover=-30,walkCarry,stopAt,smokeStart;
    int frames,rate=60,total,realFrames;
    bool bubble=true,track=true,stats,paused,down,dragging,hovered,clickThrough,smoke;
    bool saved,closing,clickPending;
    double clickTime,stroke,lastBrush=-10,lastStroke=-10;int strokeDirection,turns;
    void BrushHair(double dx){
        if(now-lastBrush>.52){stroke=0;turns=0;strokeDirection=0;}
        if(dx==0)return;
        lastBrush=now;
        int d=Math.Sign(dx);
        if(d!=strokeDirection){
            if(stroke>=Width*.035)turns++;
            stroke=0;strokeDirection=d;
        }
        stroke+=Math.Abs(dx);
        if(turns>=2&&stroke>=Width*.022&&now-lastStroke>1.2){
            motion.Touch("头发",now);lastStroke=now;turns=0;saved=false;
        }
    }
    Point origin,press,oldCursor;
    string part;
    ContextMenuStrip options=new ContextMenuStrip();
    NotifyIcon tray;
    string config=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.ini");
    public Desktop(bool test){
        smoke=test;Text="霜璃 · 白龙桌宠";FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;
        var r=Screen.PrimaryScreen.WorkingArea;
        Size=new Size(330,510);Location=new Point(r.Right-325,r.Bottom-510);
        if(!test)ReadPrefs();
        ResizeTo(Height,false);
        if(test){if(Environment.GetCommandLineArgs().Length>2)ResizeTo(int.Parse(Environment.GetCommandLineArgs()[2]),false);
            Location=new Point(-12000,-12000);motion.auto=false;motion.Play(Dragon.Move.Wave,0);}
        else {
            tray=new NotifyIcon{Icon=ProgramIcon(),Text="霜璃  ·  右键设置与退出",Visible=true,ContextMenuStrip=options};
            tray.DoubleClick+=(s,e)=>{SetPass(false);paused=false;Home();};
            motion.Play(Dragon.Move.Greet,0,"你好，我是霜璃。");
        }
        options.Font=new Font("Microsoft YaHei UI",9.5f);options.ShowImageMargin=false;options.ShowCheckMargin=true;
        options.Opening+=(s,e)=>{BuildMenu();e.Cancel=false;};
        options.Items.Add("霜璃");
        oldCursor=Cursor.Position;
    }
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
    static Icon ProgramIcon(){
        using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("main"))
        using(var img=new Bitmap(stream))using(var small=new Bitmap(64,64)){
            using(var g=Graphics.FromImage(small)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(img,new Rectangle(0,0,64,64),new Rectangle(283,4,337,337),GraphicsUnit.Pixel);}
            IntPtr h=small.GetHicon();
            using(var ico=Icon.FromHandle(h)){Icon result=(Icon)ico.Clone();DestroyIcon(h);return result;}
        }
    }
    void ReadPrefs(){
        try{
            if(!File.Exists(config))return;
            foreach(string s in File.ReadAllLines(config)){
                var kv=s.Split('=');int n;if(kv.Length!=2||!int.TryParse(kv[1],out n))continue;
                bool b=n!=0;
                switch(kv[0]){
                    case "x":Left=(int)Motion.Clamp(n,-100000,100000);break;case "y":Top=(int)Motion.Clamp(n,-100000,100000);break;case "h":Height=Math.Max(280,Math.Min(1420,n));break;
                    case "top":TopMost=b;break;case "talk":bubble=b;break;case "follow":track=b;break;
                    case "auto":motion.auto=b;break;case "sleep":motion.sleep=b;break;case "walk":motion.walk=b;break;
                    case "fps":rate=n==30||n==45?n:60;break;case "pace":motion.pace=(int)Motion.Clamp(n,0,2);break;
                    case "portrait":portrait.Enabled=b;break;
                    case "diameter":portrait.Size=(int)Motion.Clamp(n,144,448);break;
                    case "anchor":portrait.Anchor=(int)Motion.Clamp(n,0,Portrait.Anchors.Length-1);break;
                    case "bond":motion.affection=Motion.Clamp(n,-10,30);break;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Save(){
        if(smoke)return;
        try{File.WriteAllLines(config,new[]{"x="+Left,"y="+Top,"h="+Height,"top="+(TopMost?1:0),"talk="+(bubble?1:0),"follow="+(track?1:0),"auto="+(motion.auto?1:0),"sleep="+(motion.sleep?1:0),"walk="+(motion.walk?1:0),"fps="+rate,"pace="+motion.pace,"portrait="+(portrait.Enabled?1:0),"diameter="+portrait.Size,"anchor="+portrait.Anchor,"bond="+(int)motion.affection});saved=true;}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Home(){
        var r=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(r.Right-325,r.Bottom-510);ResizeTo(510,false);Show();saved=false;
    }
    void KeepVisible(){
        var r=Screen.FromRectangle(Bounds).WorkingArea;
        Left=(int)Motion.Clamp(Left,r.Left-Width*.08,r.Right-Width*.92);
        Top=(int)Motion.Clamp(Top,r.Top-Height*.1,r.Bottom-Height*.98);
    }
    void ResizeTo(int ht,bool center){
        var area=Screen.FromRectangle(Bounds).WorkingArea;
        int h=(int)Motion.Clamp(ht,280,Math.Min(1420,area.Height*1.07));
        int w=(int)Math.Ceiling(h*Render.W/(double)Render.H);
        if(center)Location=new Point(Left+(Width-w)/2,Top+Height-h);
        Size=new Size(w,h);KeepVisible();if(canvas!=null)canvas.Dispose();canvas=new Surface(w,h);saved=false;
    }
    ToolStripMenuItem Add(ToolStripItemCollection items,string title,Action action,bool check=false){
        var item=new ToolStripMenuItem(title){Checked=check};
        if(action!=null)item.Click+=(s,e)=>{action();saved=false;};items.Add(item);return item;
    }
    void Perform(Move m){paused=false;motion.lastInput=now;motion.Play(m,now);}
    ToolStripItem FindItem(string prefix){
        foreach(ToolStripItem item in options.Items)if(item.Text!=null&&item.Text.StartsWith(prefix))return item;
        throw new Exception(prefix);
    }
    void PreviewPortrait(){
        portrait.Reset();
        if(!portrait.Enabled||paused||!Visible)return;
        motion.lastInput=now;
        motion.Play(Dragon.Move.Blush,now,"再摸下去，头发要乱了。");
    }
    void PortraitMenu(ToolStripItemCollection items){
        var panel=Add(items,"表情特写",null).DropDownItems;
        Add(panel,"开启表情气泡",()=>{portrait.Enabled=!portrait.Enabled;PreviewPortrait();},portrait.Enabled);
        var sizes=Add(panel,"气泡大小    "+portrait.Size+" px",null).DropDownItems;
        foreach(int size in new[]{144,192,248,304,352,400,448}){
            int d=size;
            Add(sizes,d+" px"+(d==Portrait.DefaultSize?"    默认":""),()=>{portrait.Size=d;PreviewPortrait();},d==portrait.Size);
        }
        var positions=Add(panel, "头部方位    "+Portrait.Anchors[portrait.Anchor],null).DropDownItems;
        for(int i=0;i<Portrait.Anchors.Length;i++){
            int pos=i;
            Add(positions,Portrait.Anchors[i]+(i==0?"    默认":""),()=>{portrait.Anchor=pos;PreviewPortrait();},i==portrait.Anchor);
        }
        Add(panel,"空间不足时自动避让",null).Enabled=false;
        panel.Add(new ToolStripSeparator());
        Add(panel,"预览害羞表情",PreviewPortrait).Enabled=portrait.Enabled&&!paused&&Visible;
        Add(panel,"恢复默认",()=>{portrait.Enabled=true;portrait.Anchor=0;portrait.Size=Portrait.DefaultSize;PreviewPortrait();});
    }
    void BuildMenu(){
        var items=options.Items;
        while(items.Count>0){var it=items[0];items.RemoveAt(0);it.Dispose();}
        var label=Add(items,"霜璃    ·    "+(paused?"暂停中":motion.Current==Dragon.Move.Sleep?"睡梦中":"白龙"),null);
        label.Enabled=false;
        var moves=Add(items,"动作",null).DropDownItems;
        for(int i=1;i<=15;i++){int j=i;Add(moves,Motion.Names[i],()=>Perform((Move)j));}
        Add(moves,Motion.DanceName,()=>Perform(Dragon.Move.Dance));
        Add(moves,Motion.GameName,()=>Perform(Dragon.Move.Basketball));
        Add(moves,Motion.DisgustName,()=>Perform(Dragon.Move.Disgust));
        Add(moves,"开心跳跃",()=>Perform(Dragon.Move.Jump));Add(moves,"进入睡眠",()=>Perform(Dragon.Move.Sleep));
        var faces=Add(items,"表情",null).DropDownItems;
        for(int i=0;i<Motion.Faces.Length;i++){int j=i;Add(faces,Motion.Faces[i],()=>{motion.chosen=j;Perform(Dragon.Move.Pose);});}
        PortraitMenu(items);
        Add(items,"随机待机",()=>{motion.auto=!motion.auto;motion.Schedule(now);},motion.auto);
        var speeds=Add(items,"待机间隔",null).DropDownItems;
        for(int i=0;i<3;i++){int j=i;Add(speeds,new[]{"活泼    6–19 秒","适中    20–60 秒","安静    50–150 秒"}[i],()=>{motion.pace=j;motion.Schedule(now);},motion.pace==j);}
        Add(items,"空闲时打盹",()=>{motion.sleep=!motion.sleep;if(!motion.sleep)Perform(Dragon.Move.Wake);},motion.sleep);
        Add(items,"允许随机飘动",()=>motion.walk=!motion.walk,motion.walk);
        items.Add(new ToolStripSeparator());
        Add(items,"视线跟随",()=>track=!track,track);
        Add(items,"显示台词",()=>bubble=!bubble,bubble);
        Add(items,"保持置顶",()=>TopMost=!TopMost,TopMost);
        Add(items,"鼠标穿透（托盘右键恢复）",()=>SetPass(!clickThrough),clickThrough);
        var rates=Add(items,"渲染帧率",null).DropDownItems;
        foreach(int n in new[]{30,45,60})Add(rates,n+" FPS",()=>rate=n,n==rate);
        Add(rates,"显示实测帧率",()=>stats=!stats,stats);
        var zoom=Add(items,"大小与位置",null).DropDownItems;
        foreach(int h in new[]{340,510,680,860,1090})Add(zoom,(int)(h*.815)+" 像素高",()=>ResizeTo(h,true));
        Add(zoom,"回到主屏幕",Home);
        items.Add(new ToolStripSeparator());
        Add(items,paused?"继续动画":"暂停动画",()=>paused=!paused);
        Add(items,Visible?"隐藏到托盘":"显示桌宠",()=>{if(Visible){portrait.Dismiss();Hide();}else Show();});
        Add(items,"退出霜璃",Close);
    }
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int val);
    void SetPass(bool b){
        clickThrough=b;
        int old=GetWindowLong(Handle,-20);
        SetWindowLong(Handle,-20,b?old|32:old&~32);
    }
    public static string Zone(double x,double y){
        if(y<155&&(x<383||x>524))return "龙角";
        if(x>513&&x<590&&y>139&&y<248)return "发饰";
        if(y>191&&y<288&&x>380&&x<523)return "脸颊";
        if(y<350)return "头发";
        if(y>670&&y<824&&(x<213||x>696)&&x>78&&x<830)return "手";
        if(y<772&&(x<242||x>667))return "翅膀";
        if((x>712&&y>785&&y<1456)||(x<156&&y>1430&&y<1594))return "龙尾";
        if(y>804)return "裙摆";
        return "衣袖";
    }
    string Part(Point pt){
        double sc=Height/(double)Render.H,x=pt.X/sc-Render.X,y=pt.Y/sc-Render.Y;
        var p=engine.p;
        if(p!=null){
            y+=p.rise;
            for(int i=0;i<2;i++){
                if(p.arm[i]<.3)continue;
                var bones=engine.Joints(i);
                Pt center=(bones.finger+bones.wrist)*.5;
                if(Math.Abs(x-center.x)<52&&Math.Abs(y-center.y)<65)return "手";
            }
            Pt head=engine.Body(453,218);
            if(y<head.y+135){
                double a=p.tilt*Math.PI/180,dx=x-head.x,dy=y-head.y;
                x=453+dx*Math.Cos(a)+dy*Math.Sin(a);y=218-dx*Math.Sin(a)+dy*Math.Cos(a);
            }else{x-=p.hip*Motion.Smooth((1564-y)/760);y-=p.bend*Motion.Smooth((1460-y)/780);}
        }
        return Zone(x,y);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Right){options.Show(Cursor.Position);return;}
        if(e.Button!=MouseButtons.Left||clickThrough)return;
        down=true;press=Cursor.Position;origin=Location;Capture=true;dragging=false;part=Part(e.Location);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(!down)return;
        Point q=Cursor.Position;int x=q.X-press.X,y=q.Y-press.Y;
        if(!dragging&&x*x+y*y>25){
            dragging=true;clickPending=false;if(!paused)Perform(Dragon.Move.Drag);
        }
        if(dragging){Location=new Point(origin.X+x,origin.Y+y);saved=false;}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(!down||e.Button!=MouseButtons.Left)return;
        down=false;Capture=false;
        if(dragging){dragging=false;KeepVisible();if(!paused)Perform(Dragon.Move.Land);return;}
        if(paused)return;
        if(clickPending && now-clickTime<.29){
            clickPending=false;
            if(part=="头发" && now-motion.lastPet<2.5) {motion.Touch(part,now);motion.Touch(part,now);}
            else {
                if(part=="头发"){motion.lastPet=now;motion.petCount=2;}
                Perform(Dragon.Move.Jump);
            }
        }else{clickTime=now;clickPending=true;}
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(!down)ResizeTo((int)(Height*Math.Pow(1.10,e.Delta/120.0)),true);
    }
    void TickFrame(double t){
        double dt=Math.Min(.15,t-prev);prev=t;
        if(!Visible||WindowState==FormWindowState.Minimized){portrait.Dismiss();return;}
        if(down && (Control.MouseButtons & MouseButtons.Left)==0 && !Capture){
            down=false;dragging=false;Perform(Dragon.Move.Land);
        }
        if(!paused)now+=dt;
        var pt=Cursor.Position;
        var q=new Point(pt.X-Left,pt.Y-Top);
        bool moved=pt!=oldCursor;
        dragV+=((dragging?Motion.Clamp((pt.X-oldCursor.X)/24.0,-1,1):0)-dragV)*(1-Math.Exp(-dt*10));
        int mouseDelta=pt.X-oldCursor.X;oldCursor=pt;
        if(!paused&&!smoke&&!options.Visible&&!clickThrough){
            if(clickPending && now-clickTime>=.29){motion.Touch(part,now);clickPending=false;saved=false;}
            bool on=canvas.Inside(q);
            bool near=q.X>0&&q.X<Width&&q.Y>Height*.08&&q.Y<Height;
            if(moved&&near&&!down)motion.Approach(now);
            if(on&&!down){
                if(moved && Part(q)=="头发")BrushHair(mouseDelta);
                if(hover<0){hover=now;hovered=false;}
                if(!hovered&&now-hover>1.35&&now-lastHover>16 && motion.Current==Dragon.Move.Rest){
                    motion.Play(Dragon.Move.Tilt,now);hovered=true;lastHover=now;
                }
            }else{hover=-1;hovered=false;}
        }
        double x=0,y=0;
        if(track&&!smoke&&!dragging&&motion.Current!=Dragon.Move.Sleep){
            double dx=q.X-Width*.5,dy=q.Y-Height*.253;
            double dist=Math.Sqrt(dx*dx+dy*dy);
            double weight=(1-Motion.Smooth((dist-Height*1.45)/(Height*1.6)))/Math.Max(Height*.24,dist);
            x=dx*weight;y=dy*weight;
        }
        if(smoke&&t-smokeStart>1.7&&motion.Current==Dragon.Move.Disgust)motion.Play(Dragon.Move.Basketball,now);
        Pose p=paused&&engine.p!=null?engine.p:motion.Sample(now,dt,x,y,dragV);
        if(!paused&&motion.Current==Dragon.Move.Walk&&!down){
            var r=Screen.FromRectangle(Bounds).WorkingArea;
            walkCarry+=dt*motion.direction*Height*.10;
            if(Left+walkCarry<r.Left||Right+walkCarry>r.Right)motion.direction=Left+walkCarry<r.Left?1:-1;
            int offset=(int)walkCarry;Left+=offset;walkCarry-=offset;KeepVisible();
        }
        canvas.RenderFrame(engine,p);
        var work=smoke?new Rectangle(-13500,-12500,3500,2200):Screen.FromRectangle(Bounds).WorkingArea;
        bool hasPanel=portrait.Update(this,work,motion,engine,p,now,bubble);
        if(!hasPanel&&(!portrait.Enabled||motion.Current!=Dragon.Move.Rest)&&bubble&&motion.speakUntil>now&&motion.speech.Length>0)canvas.Overlay(motion.speech,(motion.speakUntil-now)*4,false);
        if(stats)canvas.Overlay(String.Format("{0:F1} FPS",fps),1,true);
        canvas.Present(Handle,Location);
        frames++;total++;
        if(t-statTime>=1){fps=frames/(t-statTime);frames=0;statTime=t;}
        if(!smoke&&!saved&&!dragging&&t>2&&total%300==0)Save();
        if(smoke){
            if(smokeStart==0){
                using(var testIcon=ProgramIcon())if(testIcon.Width<=0)throw new Exception("Tray icon");
                BrushHair(70);BrushHair(-70);BrushHair(70);
                if(motion.Current!=Dragon.Move.Pet)throw new Exception("Stroke");
                BuildMenu();
                if(options.Items[1] is ToolStripMenuItem && ((ToolStripMenuItem)options.Items[1]).DropDownItems.Count!=20)throw new InvalidOperationException("Menu");
                ((ToolStripMenuItem)options.Items[1]).DropDownItems[11].PerformClick();
                if(motion.Current!=Dragon.Move.Wave)throw new InvalidOperationException("Wave not triggered");
                var panel=((ToolStripMenuItem)FindItem("表情特写")).DropDownItems;
                panel[0].PerformClick();if(portrait.Enabled)throw new Exception("Portrait off");
                ((ToolStripMenuItem)panel[1]).DropDownItems[4].PerformClick();
                ((ToolStripMenuItem)panel[2]).DropDownItems[5].PerformClick();
                if(portrait.Size!=352||portrait.Anchor!=5)throw new Exception("Portrait settings");
                panel[panel.Count-1].PerformClick();
                if(!portrait.Enabled||portrait.Size!=248||portrait.Anchor!=0)throw new Exception("Portrait reset");
                var list=((ToolStripMenuItem)options.Items[1]).DropDownItems;
                list[16].PerformClick();
                if(motion.Current!=Dragon.Move.Basketball)throw new Exception("Basketball menu");
                ((ToolStripMenuItem)options.Items[2]).DropDownItems[Motion.DisgustFace].PerformClick();
                if(motion.Current!=Dragon.Move.Pose||motion.chosen!=Motion.DisgustFace)throw new Exception("Disgust face menu");
                list[17].PerformClick();
                if(motion.Current!=Dragon.Move.Disgust)throw new Exception("Disgust menu");
                var pass=FindItem("鼠标穿透");
                pass.PerformClick();if((GetWindowLong(Handle,-20)&32)==0)throw new Exception("Pass");
                BuildMenu();FindItem("鼠标穿透").PerformClick();if((GetWindowLong(Handle,-20)&32)!=0)throw new Exception("Restore");
                FindItem("暂停动画").PerformClick();if(!paused)throw new Exception("Pause");BuildMenu();FindItem("继续动画").PerformClick();
                if(!canvas.Inside(new Point(Width/2,Height*2/5))||canvas.Inside(new Point(0,0)))throw new InvalidOperationException("Alpha hit test");
                canvas.Overlay("你好，我是霜璃。",1,false);
                smokeStart=clock.Elapsed.TotalSeconds;stopAt=smokeStart+10.8;next=smokeStart+1.0/rate;
            }
            else{realFrames++;if(t>=stopAt){
                if(portrait.Presents<25)throw new Exception("Missing portrait window");
                File.AppendAllText("preview/test.txt","PASS portrait menu, click-through, "+portrait.Presents+" portrait frames.\r\n");
                File.AppendAllText("preview/test.txt",String.Format("layered window   {0} x {1}   {2} frames / {3:F3}s   {4:F2} FPS\r\n",Width,Height,realFrames,t-smokeStart,realFrames/(t-smokeStart)));Close();
            }}
        }
    }
    void Pump(object sender,EventArgs args){
        MSG msg;
        while(!closing&&!PeekMessage(out msg,IntPtr.Zero,0,0,0)){
            double t=clock.Elapsed.TotalSeconds;
            if(t>=next){
                double period=1.0/(!Visible?5:paused?12:rate);
                next=Math.Max(t+period*.35,next+period);
                TickFrame(t);
            }else{
                uint delay=(uint)Math.Max(1,Math.Floor((next-t)*1000));
                MsgWaitForMultipleObjectsEx(0,IntPtr.Zero,delay,0x4ff,4);
            }
        }
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);clock.Restart();Application.Idle+=Pump;
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        closing=true;Application.Idle-=Pump;Save();if(tray!=null){tray.Visible=false;tray.Icon.Dispose();tray.Dispose();}
        portrait.Dispose();canvas.Dispose();options.Dispose();base.OnFormClosed(e);
    }
    [STAThread] public static int Main(string[] args){
        bool test=args.Length>0&&(args[0]=="--test"||args[0]=="--smoke"||args[0]=="--video");
        try{
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            if(test&&args[0]=="--test"){Checks.Check();return 0;}
            if(test&&args[0]=="--video"){Checks.Video(args.Length>1&&args[1]=="new");return 0;}
            using(var mutex=new Mutex(false,"Local\\WhiteDragonPet"+(test?"Test":""))){
                bool owned=true;
                try{owned=mutex.WaitOne(0,false);}catch(AbandonedMutexException){}
                if(!owned){if(!test)MessageBox.Show("霜璃已经在运行，请在系统托盘中右键打开菜单。","白龙桌宠");return 0;}
                timeBeginPeriod(1);
                try{using(var window=new Desktop(test))Application.Run(window);}
                finally{timeEndPeriod(1);mutex.ReleaseMutex();}
            }
            return 0;
        }catch(Exception ex){
            if(test)File.WriteAllText("preview/error.txt",ex.ToString());
            else MessageBox.Show(ex.Message,"霜璃 · 运行提示");
            return 1;
        }
    }
}
}
