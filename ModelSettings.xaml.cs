using System;
using System.Windows;

namespace CopyPlusPlus
{
    public partial class ModelSettings : Window
    {
        private IntranetTranslator config = new IntranetTranslator();
        private bool loadingPrompt;

        public ModelSettings()
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            try { config = IntranetTranslator.Load(); }
            catch (Exception) { Status.Text = "无法解密旧配置，请重新填写。"; }
            Address.Text = config.Address;
            Model.Text = config.Model;
            Key.Password = config.Key ?? "";
            Preset.ItemsSource = IntranetTranslator.Templates.Keys;
            Preset.SelectedItem = IntranetTranslator.Templates.ContainsKey(config.SelectedTemplate)
                ? config.SelectedTemplate : IntranetTranslator.DefaultTemplate;
        }

        private void PresetChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (Preset.SelectedItem == null) return;
            config.SelectedTemplate = (string)Preset.SelectedItem;
            loadingPrompt = true;
            Prompt.Text = config.PromptText(config.SelectedTemplate);
            Prompt.IsUndoEnabled = false;
            Prompt.IsUndoEnabled = true;
            Prompt.ScrollToHome();
            loadingPrompt = false;
        }

        private void PromptChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (loadingPrompt) return;
            var name = config.SelectedTemplate;
            if (Prompt.Text == IntranetTranslator.Templates[name]) config.EditedPrompts.Remove(name);
            else config.EditedPrompts[name] = Prompt.Text;
        }

        private void ResetClick(object sender, RoutedEventArgs e)
        {
            Prompt.Text = IntranetTranslator.Templates[config.SelectedTemplate];
        }

        private IntranetTranslator ReadFields()
        {
            config.Address = Address.Text.Trim();
            config.Model = Model.Text.Trim();
            config.Key = Key.Password.Trim();
            return config;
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
