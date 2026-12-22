using System.Windows;
using System.Linq;
using CopyPlusPlus.Properties;

namespace CopyPlusPlus
{
    public partial class RemainOriginal
    {
        private readonly MainWindow main;
        public RemainOriginal()
        {
            InitializeComponent();
            SwitchChineseOriginal.IsOn = Settings.Default.RemainChinese;
            SwitchEnglishOriginal.IsOn = Settings.Default.RemainEnglish;
            main = Application.Current.Windows.OfType<MainWindow>().First();
        }

        private void Changed(object sender, RoutedEventArgs e)
        {
            if (main == null) return;
            Settings.Default.RemainChinese = main.RemainChinese = SwitchChineseOriginal.IsOn;
            Settings.Default.RemainEnglish = main.RemainEnglish = SwitchEnglishOriginal.IsOn;
            Settings.Default.Save();
        }
    }
}
