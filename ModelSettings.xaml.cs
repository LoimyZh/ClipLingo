using System;
using System.Windows;

namespace CopyPlusPlus
{
    public partial class ModelSettings : Window
    {
        public ModelSettings()
        {
            InitializeComponent();
            try
            {
                var config = IntranetTranslator.Load();
                Address.Text = config.Address;
                Model.Text = config.Model;
                Key.Password = config.Key ?? "";
            }
            catch (Exception) { Status.Text = "无法解密旧配置，请重新填写。"; }
        }

        private IntranetTranslator ReadFields()
        {
            return new IntranetTranslator { Address = Address.Text.Trim(), Model = Model.Text.Trim(), Key = Key.Password.Trim() };
        }

        private async void TestClick(object sender, RoutedEventArgs e)
        {
            Test.IsEnabled = false;
            Status.Text = "正在测试…";
            try
            {
                var result = await ReadFields().TranslateAsync("Hello, world!", "英语", "中文");
                Status.Text = "服务返回译文：" + result;
            }
            catch (InvalidOperationException ex) { Status.Text = ex.Message; }
            catch (Exception) { Status.Text = "测试失败，请检查配置。"; }
            finally { Test.IsEnabled = true; }
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            try
            {
                ReadFields().Save();
                DialogResult = true;
            }
            catch (InvalidOperationException ex) { Status.Text = ex.Message; }
            catch (Exception) { Status.Text = "保存失败，请检查用户目录权限。"; }
        }
    }
}
