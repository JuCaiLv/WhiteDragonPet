using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

namespace WhiteDragon
{
    sealed class Preview : Window
    {
        readonly BitmapSource front = LoadImage("front");
        readonly BitmapSource reference = LoadImage("reference");
        Window compare;
        readonly Rect area = SystemParameters.WorkArea;

        static BitmapSource LoadImage(string id)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(id))
            {
                var img = BitmapFrame.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                img.Freeze();
                return img;
            }
        }

        void ScaleTo(double h)
        {
            double newHeight = Math.Max(148, Math.Min(area.Height * .94, h));
            double w = newHeight * front.PixelWidth / front.PixelHeight;
            double x = double.IsNaN(Left) ? area.Right - w - 36 : Left + (Width - w) / 2;
            double y = double.IsNaN(Top) ? area.Bottom - newHeight - 12 : Top + Height - newHeight;
            Width = w;
            Height = newHeight;
            Left = Math.Max(area.X, Math.Min(x, area.Right - w));
            Top = Math.Max(area.Y, Math.Min(y, area.Bottom - Height));
        }

        static MenuItem Item(string title, Action run)
        {
            var item = new MenuItem { Header = title, Padding = new Thickness(8,4,12,4) };
            item.Click += delegate { run(); };
            return item;
        }

        public Preview()
        {
            Title = "白龙 · 立绘预览";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            var art = new Image { Source = front, Stretch = Stretch.Uniform, Cursor = Cursors.Hand };
            RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.HighQuality);
            Content = art;
            ScaleTo(410);
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) {
                if (e.ClickCount == 2) ShowComparison();
                else if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove();
            };
            MouseWheel += (s,e) => ScaleTo(Height * Math.Pow(1.10, e.Delta / 120.0));
            KeyDown += delegate(object s, KeyEventArgs e) {
                if (e.Key == Key.Escape) Close();
                if (e.Key == Key.Space) ShowComparison();
            };
            var menu = new ContextMenu();
            menu.Items.Add(Item("与三视图对照     双击", ShowComparison));
            menu.Items.Add(Item("放大     滚轮 ↑", () => ScaleTo(Height * 1.15)));
            menu.Items.Add(Item("缩小     滚轮 ↓", () => ScaleTo(Height / 1.15)));
            menu.Items.Add(Item("恢复默认大小", () => ScaleTo(410)));
            menu.Items.Add(new Separator());
            var pin = Item("窗口置顶", () => Topmost = !Topmost);
            pin.IsCheckable = true;
            pin.IsChecked = true;
            menu.Items.Add(pin);
            menu.Items.Add(Item("退出预览     Esc", Close));
            ContextMenu = menu;
        }

        static SolidColorBrush Ink(string color)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        static Button ControlButton(string label, Action run)
        {
            var b = new Button { Content = label, FontSize = 14, Padding = new Thickness(15,7,15,7),
                Background = Brushes.White, BorderBrush = Ink("#DCD9E7"), Margin = new Thickness(3,0,3,0),
                Foreground = Ink("#413959"), Cursor = Cursors.Hand };
            b.Click += delegate { run(); };
            return b;
        }

        static Image Column(Grid grid, int col, string label)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            var panel = new DockPanel { Margin = new Thickness(5,0,5,0) };
            var title = new TextBlock { Text = label, FontSize = 15, FontWeight = FontWeights.Medium,
                Foreground = Ink("#53446B"), HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0,10,0,10) };
            DockPanel.SetDock(title, Dock.Top);
            panel.Children.Add(title);
            var art = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(8) };
            RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.HighQuality);
            panel.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(9), Child = art });
            Grid.SetColumn(panel,col);
            grid.Children.Add(panel);
            return art;
        }

        DockPanel Comparison()
        {
            var view = new DockPanel { Background = Ink("#F3F1F8"), LastChildFill = true };
            var tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0,16,0,2) };
            DockPanel.SetDock(tools,Dock.Top);
            view.Children.Add(tools);
            var cols = new Grid { Margin = new Thickness(12,0,12,17) };
            view.Children.Add(cols);
            var a = Column(cols,0,"原图  ·  正面");
            var b = Column(cols,1,"独立桌宠  ·  第一版");
            Action<Int32Rect,Int32Rect> show = (left,right) => {
                a.Source = new CroppedBitmap(reference,left);
                b.Source = new CroppedBitmap(front,right);
            };
            Action full = () => show(new Int32Rect(2,0,570,1024),new Int32Rect(0,0,940,1672));
            tools.Children.Add(ControlButton("全身",full));
            tools.Children.Add(ControlButton("面部",() => show(new Int32Rect(164,0,224,226),new Int32Rect(269,0,371,375))));
            tools.Children.Add(ControlButton("腰饰",() => show(new Int32Rect(117,278,324,309),new Int32Rect(191,459,537,512))));
            tools.Children.Add(ControlButton("裙摆与尾巴",() => show(new Int32Rect(4,491,561,531),new Int32Rect(0,816,940,856))));
            var frame = (Border)b.Parent;
            var night = Ink("#272639");
            tools.Children.Add(ControlButton("切换底色",() => frame.Background = frame.Background == night ? Brushes.White : night));
            full();
            return view;
        }

        void ShowComparison()
        {
            if(compare != null) { compare.Activate(); return; }
            compare = new Window { Title = "白龙  /  原图与立绘对照", Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, Width = Math.Min(920,area.Width * .90),
                Height = Math.Min(950,area.Height * .90), MinWidth = 540, MinHeight = 350, Content = Comparison() };
            compare.KeyDown += (s,e) => { if(e.Key == Key.Escape) compare.Close(); };
            compare.Closed += delegate { compare = null; };
            compare.Show();
        }

        void Test()
        {
            if(front.PixelWidth != 940 || reference.PixelWidth != 1536) throw new InvalidDataException();
            Opacity = 0;
            ShowActivated = false;
            ShowInTaskbar = false;
            Show();
            UpdateLayout();
            if (Double.IsNaN(Left) || Double.IsNaN(Top) || Left < area.Left || Top < area.Top || ActualWidth <= 0 || ActualHeight <= 0) throw new Exception("placement");
            ScaleTo(9999);
            if(Height > area.Height || Width <= 0) throw new Exception("size");
            ScaleTo(0);
            if (Height != 148) throw new Exception("min size");
            ScaleTo(410);
            ((MenuItem)ContextMenu.Items[5]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (Topmost) throw new Exception("pin");
            var view = Comparison();
            view.Measure(new Size(924,910));
            view.Arrange(new Rect(0,0,924,910));
            view.UpdateLayout();
            var render = new RenderTargetBitmap(924,910,96,96,PixelFormats.Pbgra32);
            render.Render(view);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(render));
            using(var f = File.Create("preview/comparison.png")) png.Save(f);
            int i = 0;
            foreach(Button b in ((StackPanel)view.Children[0]).Children) {
                i++;
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                view.UpdateLayout();
                if (i == 2 || i == 5) {
                    var snap = new RenderTargetBitmap(924,910,96,96,PixelFormats.Pbgra32);
                    snap.Render(view);
                    var enc = new PngBitmapEncoder();
                    enc.Frames.Add(BitmapFrame.Create(snap));
                    using(var f = File.Create(i==2 ? "preview/face.png" : "preview/dark.png")) enc.Save(f);
                }
            }
            ((MenuItem)ContextMenu.Items[6]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if(IsVisible) throw new Exception("exit");
        }

        [STAThread] public static int Main(string[] args)
        {
            bool test = args.Length == 1 && args[0] == "--test";
            try {
                var app = new Application();
                var pet = new Preview();
                if(test) { pet.Test(); return 0; }
                return app.Run(pet);
            } catch(Exception e) {
                if(test) File.WriteAllText("preview/error.log", e.ToString());
                else MessageBox.Show(e.Message,"白龙 · 预览失败");
                return 1;
            }
        }
    }
}


