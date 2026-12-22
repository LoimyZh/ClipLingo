using System;
using System.Windows;

namespace CopyPlusPlus
{
    public partial class ModelSettings
    {
        private IntranetTranslator config = new IntranetTranslator();
        private bool loadingPrompt;

        private bool adding;
        private bool loading;
        private IntranetTranslator.Profiles profiles;

        public ModelSettings()
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            Provider.ItemsSource = IntranetTranslator.Services.Keys;
            Preset.ItemsSource = IntranetTranslator.Templates.Keys;
            try
            {
                profiles = IntranetTranslator.Profiles.Read();
                Edit(profiles.Current, profiles.Items.Count == 0);
            }
            catch (Exception)
            {
                SaveButton.IsEnabled = Test.IsEnabled = DeleteButton.IsEnabled = NewButton.IsEnabled = false;
                Status.Text = "无法解密配置，已停止写入。请使用原 Windows 账户打开。";
            }
        }

        private void Edit(IntranetTranslator item, bool isNew)
        {
            loading = true;
            config = item;
            adding = isNew;
            EditorTitle.Text = adding ? "新增配置" : "编辑当前配置";
            NewButton.Visibility = DeleteButton.Visibility = adding ? Visibility.Collapsed : Visibility.Visible;
            Provider.IsEnabled = adding;
            ProfileName.Text = item.Name;
            Provider.SelectedItem = item.Provider;
            Address.Text = item.Address ?? "";
            Model.Text = item.Model;
            Region.Text = item.Region ?? "";
            Key.Password = item.Key ?? "";
            Preset.SelectedIndex = -1;
            Preset.SelectedItem = item.SelectedTemplate;
            Status.Text = "";
            loading = false;
            UpdateFields();
        }

        private void NewClick(object sender, RoutedEventArgs e)
        {
            Edit(new IntranetTranslator { Name = "", Model = "" }, true);
        }

        private void DeleteClick(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "删除配置“" + profiles.Current.Name + "”和它保存的密钥？删除后将关闭翻译。", "删除配置",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                var saved = IntranetTranslator.Profiles.Read();
                saved.Items.RemoveAt(saved.Selected);
                saved.Selected = 0;
                saved.Write();
                Deleted = true;
                DialogResult = true;
            }
            catch (Exception) { Status.Text = "删除失败，请检查配置文件。"; }
        }

        internal bool Deleted { get; private set; }

        private void ProviderChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (loading || Provider.SelectedItem == null) return;
            if (ProfileName.Text == config.Provider || string.IsNullOrWhiteSpace(ProfileName.Text)
                || ProfileName.Text == "内网模型") ProfileName.Text = (string)Provider.SelectedItem;
            config.Provider = (string)Provider.SelectedItem;
            Address.Text = IntranetTranslator.Services[config.Provider];
            Key.Clear();
            Model.Clear();
            Region.Clear();
            UpdateFields();
        }

        private void HostChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!loading && Key != null && Key.Password.Length > 0)
            {
                Key.Clear();
                Status.Text = "服务地址已更改，请重新填写密钥。";
            }
        }

        private void UpdateFields()
        {
            Height = Math.Min(MaxHeight, config.Chat ? 725 : config.Microsoft ? 520 : 462);
            ModelFields.Visibility = PromptPanel.Visibility = config.Chat ? Visibility.Visible : Visibility.Collapsed;
            RegionFields.Visibility = config.Microsoft ? Visibility.Visible : Visibility.Collapsed;
            Address.IsReadOnly = !config.Custom;
            KeyLabel.Text = config.Custom ? "API Key（无需鉴权可留空）" : "API Key";
            Privacy.Text = config.Custom ? "填主机地址、/v1 或完整的 /chat/completions 地址。请确认选文可发送到该服务，HTTP 不加密。"
                : "外网服务将收到选文" + (config.Chat ? "和当前提示词。" : "，翻译 API 不使用提示词。") + "请勿发送涉密内容。";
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
            config.Name = ProfileName.Text.Trim();
            config.Region = Region.Text.Trim();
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
                var item = ReadFields();
                IntranetTranslator.Profiles.Read().Store(item, adding);
                DialogResult = true;
            }
            catch (InvalidOperationException ex) { Status.Text = ex.Message; }
            catch (Exception) { Status.Text = "保存失败，请检查用户目录权限。"; }
        }
    }
}
