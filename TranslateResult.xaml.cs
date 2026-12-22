using System.Windows;
using System.Windows.Input;

namespace CopyPlusPlus
{
    public partial class TranslateResult
    {
        public TranslateResult() { InitializeComponent(); }

        public void Present(string source, string result, string direction)
        {
            Direction.Text = direction;
            SourceText.Text = source;
            TextBox.Text = result;
            TextBox.ScrollToHome();
            Hint.Text = "Esc 关闭";
            if (!IsVisible) Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Close();
        }

        private void Copy(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetDataObject(TextBox.Text, true);
                Hint.Text = "已复制译文";
            }
            catch (System.Runtime.InteropServices.ExternalException) { Hint.Text = "剪贴板忙，请重试"; }
        }
    }
}
