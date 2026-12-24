using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace CopyPlusPlus
{
    public partial class TranslationNotice
    {
        private readonly DispatcherTimer timer = new DispatcherTimer();

        public TranslationNotice()
        {
            InitializeComponent();
            SourceInitialized += (sender, args) =>
            {
                var source = (System.Windows.Interop.HwndSource)PresentationSource.FromVisual(this);
                if (Environment.OSVersion.Version.Major == 6 && Environment.OSVersion.Version.Minor <= 1)
                    source.CompositionTarget.RenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            };
            timer.Tick += (sender, args) => Dismiss();
            Closed += (sender, args) => timer.Stop();
            SizeChanged += (sender, args) => Position();
        }

        private void Position()
        {
            var area = SystemParameters.WorkArea;
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
                var transform = source.CompositionTarget.TransformFromDevice;
                area = new Rect(transform.Transform(new Point(screen.Left, screen.Top)),
                    transform.Transform(new Point(screen.Right, screen.Bottom)));
            }
            Left = area.Right - Width - 18;
            Top = area.Bottom - Math.Max(ActualHeight, 68) - 18;
        }

        public void Dismiss()
        {
            timer.Stop();
            if (IsVisible) Hide();
        }

        public void Translating() => Present("…", "#28688C", "正在翻译…", "正在等待翻译服务返回结果。", 0);
        public void Copied() => Present("✓", "#108174", "译文已复制", "按 Ctrl + V 粘贴", 2);
        public void Warning(string title, string message) => Present("!", "#B25625", title, message, 5);

        private void Present(string symbol, string color, string title, string message, int seconds)
        {
            timer.Stop();
            Symbol.Text = symbol;
            Badge.Background = (Brush)new BrushConverter().ConvertFromString(color);
            Headline.Text = title;
            Detail.Text = message;
            Position();
            if (!IsVisible) Show();
            UpdateLayout();
            Position();
            if (seconds == 0) return;
            timer.Interval = TimeSpan.FromSeconds(seconds);
            timer.Start();
        }
    }
}
