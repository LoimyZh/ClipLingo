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
            timer.Tick += (sender, args) => Dismiss();
            Closed += (sender, args) => timer.Stop();
            SizeChanged += (sender, args) => Position();
        }

        private void Position()
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 18;
            Top = area.Bottom - ActualHeight - 18;
        }

        public void Dismiss()
        {
            timer.Stop();
            if (IsVisible) Hide();
        }

        public void Translating() => Present("…", "#28688C", "正在翻译…", "请稍候，完成后会自动复制译文。", 0);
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
            if (seconds == 0) return;
            timer.Interval = TimeSpan.FromSeconds(seconds);
            timer.Start();
        }
    }
}
