using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace CopyPlusPlus
{
    /// <summary>
    ///     Interaction logic for Manual.xaml
    /// </summary>
    public partial class Manual
    {
        //Get MainWindow
        private readonly MainWindow _mainWindow =
            Application.Current.Windows.Cast<Window>().FirstOrDefault(window => window is MainWindow) as MainWindow;

        public Manual()
        {
            InitializeComponent();
        }

        private void ConvertClipboard(Func<string,string> convert)
        {
            try
            {
                if (Clipboard.ContainsText()) Clipboard.SetDataObject(convert(Clipboard.GetText()), true);
            }
            catch (System.Runtime.InteropServices.ExternalException) { MessageBox.Show(this, "剪贴板忙，请重试。"); }
        }

        private void MergeLineBtn_Click(object sender, RoutedEventArgs e) =>
            ConvertClipboard(text => TextFormat.MergeLines(text, _mainWindow.RemainChinese, _mainWindow.RemainEnglish));

        private void MergeSpacesBtn_Click(object sender, RoutedEventArgs e) =>
            ConvertClipboard(text => text.Replace(" ", "").Replace("　", ""));

        private void WidthBtn_Click(object sender, RoutedEventArgs e) =>
            ConvertClipboard(text => TextFormat.WidthConvert(text, 1));

        private void FormatClick(object sender, RoutedEventArgs e)
        {
            new FormatWindow(_mainWindow.Format, true) { Owner = this }.ShowDialog();
        }

        private void ApplyRules(object sender, RoutedEventArgs e)
        {
            try
            {
                var rules = ReplacementRules.Load();
                if (!rules.Any(r => r.Enabled)) { MessageBox.Show(this, "请先在主窗口添加并启用替换规则。"); return; }
                if (Clipboard.ContainsText()) Clipboard.SetDataObject(rules.Apply(Clipboard.GetText()), true);
            }
            catch (Exception) { MessageBox.Show(this, "替换失败，请检查规则或剪贴板。"); }
        }

        private void Manual_OnClosed(object sender, EventArgs e)
        {
            _mainWindow.Show();
            _mainWindow.GlobalSwitch = true;
        }

        private void OnMergeRight(object sender, MouseButtonEventArgs e)
        {
            var remain = new RemainOriginal();
            remain.Owner = this;
            remain.ShowDialog();
        }
    }
}