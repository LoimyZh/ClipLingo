using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;

namespace CopyPlusPlus
{
    public partial class HelpWindow
    {
        private void ResetScroll(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ((System.Windows.Controls.TextBox)sender).ScrollToHome();
        }

        private void StarClick(object sender, RoutedEventArgs e)
        {
            try { System.Diagnostics.Process.Start("https://github.com/LoimyZh/ClipLingo"); }
            catch (Exception) { MessageBox.Show(this, "无法打开默认浏览器。"); }
        }

        public HelpWindow()
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            using (var reader = new StreamReader(typeof(HelpWindow).Assembly.GetManifestResourceStream("CopyPlusPlus.Help.txt")))
            {
                var sections = reader.ReadToEnd().Replace("\r\n", "\n").Split(new[] { "\n\n## " }, StringSplitOptions.None);
                foreach (var section in sections)
                {
                    var lines = section.Split(new[] { '\n' }, 2);
                    Topics.Items.Add(new KeyValuePair<string,string>(lines[0].TrimStart('#', ' '), lines[1].Trim()));
                }
            }
            Topics.SelectedIndex = 0;
        }
    }
}
