using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ControlzEx.Standard;
using CopyPlusPlus.Properties;
using Gma.System.MouseKeyHook;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using MouseEventArgs = System.Windows.Forms.MouseEventArgs;

namespace CopyPlusPlus
{
    /// <summary>
    ///     Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        public static TaskbarIcon NotifyIcon;

        private static POINT _p;

        // ReSharper disable once PrivateFieldCanBeConvertedToLocalVariable
        private readonly IKeyboardMouseEvents _globalMouseKeyHook;

        private ReplacementRules rules = new ReplacementRules();
        private TranslateResult singleResult;

        // 用于图标弹窗的位置偏移
        public int IconPopupX, IconPopupY;

        public bool RemainChinese;
        public bool RemainEnglish;

        public MainWindow()
        {
            InitializeComponent();

            Title = "ClipLingo   v" + Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
            NotifyIcon = (TaskbarIcon)FindResource("MyNotifyIcon");
            NotifyIcon.Visibility = Visibility.Visible;

            IconPopupX = 8;
            IconPopupY = 12;

            MaxHeight = SystemParameters.WorkArea.Height;
            RefreshModel();
            try { rules = ReplacementRules.Load(); }
            catch (Exception) { MessageBox.Show("无法读取替换规则，本次启动已暂停替换。"); }
            RefreshRules();

            // 读取上次关闭时保存的每个Switch的状态
            var checkList = Settings.Default.SwitchCheck.Cast<string>().ToList();
            SwitchMain.IsOn = Convert.ToBoolean(checkList[0]);
            SwitchSpace.IsOn = Convert.ToBoolean(checkList[1]);
            Format = checkList.Count > 13 ? Newtonsoft.Json.JsonConvert.DeserializeObject<TextFormat>(checkList[13])
                : new TextFormat { WidthMode = Convert.ToBoolean(checkList[2]) ? 1 : 0 };
            FormatLabel.Text = "格式处理  ·  " + Format.Summary();
            Mode.SelectedIndex = !Convert.ToBoolean(checkList[3]) ? 0 :
                !Convert.ToBoolean(checkList[6]) ? 2 : Convert.ToBoolean(checkList[7]) ? 3 : 1;
            SwitchManyPopups.IsOn = Convert.ToBoolean(checkList[4]);
            SwitchAutoStart.IsOn = Convert.ToBoolean(checkList[5]);
            TransFromComboBox.SelectedIndex = Convert.ToInt32(checkList[8]);
            TransToComboBox.SelectedIndex = Convert.ToInt32(checkList[9]);
            SwitchSelectText.IsOn = Convert.ToBoolean(checkList[11]);

            RemainChinese = Settings.Default.RemainChinese;
            RemainEnglish = Settings.Default.RemainEnglish;

            // 按键绑定
            _globalMouseKeyHook = Hook.GlobalEvents();

            _globalMouseKeyHook.MouseDownExt += OnMouseDownExt;
            _globalMouseKeyHook.MouseDragFinished += OnMouseDragFinished;
            _globalMouseKeyHook.MouseWheel += OnMouseWheel;

            SetupKeys(checkList.Count > 14 ? checkList[14] : null, Convert.ToBoolean(checkList[12]));
        }

        [DllImport("user32.dll")]
        [Obsolete]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [Obsolete]
        private async void OnMouseDownExt(object sender, MouseEventArgs e)
        {
            StartDrag(e);
            if (e.Clicks != 1) return;

            await Task.Delay(5);
            Application.Current.Windows
                .Cast<Window>()
                .LastOrDefault(window => window is IconPopup)?.Close();

            GetCursorPos(out _p);
        }

        private static void OnMouseWheel(object sender, MouseEventArgs e)
        {
            Application.Current.Windows
                .Cast<Window>()
                .LastOrDefault(window => window is IconPopup)?.Close();
        }

        [Obsolete]
        private void OnMouseDragFinished(object sender, MouseEventArgs e)
        {
            if (!GlobalSwitch) return;

            if (AutoSelect.IsOn) { FinishDrag(new Point(e.X, e.Y)); return; }
            if (SwitchSelectText.IsOn == false) return;

            try
            {
                var transform = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
                var mouse = transform.Transform(new Point(e.X, e.Y));
                var iconPopup = new IconPopup
                {
                    Left = mouse.X + IconPopupX,
                    Top = mouse.Y + IconPopupY,
                    MouseLocation = _p
                };
                iconPopup.Show();
            }
            catch
            {
                // ignored
            }

        }

        [DllImport("user32.dll")]
        internal static extern uint GetClipboardSequenceNumber();
        private int _translationId;
        private TranslationNotice notice;
        private TranslationNotice Notice => notice ?? (notice = new TranslationNotice());

        private int BeginOperation()
        {
            notice?.Dismiss();
            return ++_translationId;
        }

        private void ReportError(string title, string detail, bool automatic = false)
        {
            if (automatic || Mode.SelectedIndex == 2) Notice.Warning(title, detail);
            else
            {
                notice?.Dismiss();
                MessageBox.Show(detail, title);
            }
        }

        private void ConfigureModel(object sender, RoutedEventArgs e)
        {
            var editor = new ModelSettings { Owner = this };
            if (editor.ShowDialog() != true) return;
            BeginOperation();
            RefreshModel();
            if (editor.Deleted) Mode.SelectedIndex = 0;
            else if (Mode.SelectedIndex == 0) Mode.SelectedIndex = 1;
            SaveSettings();
        }

        public void ProcessText(string text) => ProcessSelection(text, false, false);

        private async void ProcessSelection(string text, bool formatOnly, bool direct, bool automatic = false)
        {
            // Hooks may run without the WPF synchronization context.
            if (!Dispatcher.CheckAccess() || !(SynchronizationContext.Current is System.Windows.Threading.DispatcherSynchronizationContext))
            {
                Dispatcher.InvokeAsync(() => ProcessSelection(text, formatOnly, direct, automatic));
                return;
            }
            if (automatic && !CanAutoTranslate) return;
            var id = BeginOperation();
            // 去掉 CAJ viewer 造成的莫名的空格符号
            text = text.Replace("", "");

            if (SwitchMain.IsOn)
                text = TextFormat.MergeLines(text, RemainChinese, RemainEnglish);
            text = Format.Apply(text);
            if (SwitchSpace.IsOn) text = text.Replace(" ", "").Replace("　", "");
            try { text = rules.Apply(text); }
            catch (InvalidOperationException ex) { ReportError("文本处理失败", ex.Message, automatic); return; }

            bool translate = !formatOnly && (TranslateEnabled || direct);
            bool silent = !automatic && translate && Mode.SelectedIndex == 2;
            if ((automatic || silent) && string.IsNullOrWhiteSpace(text))
            {
                Notice.Warning("没有可翻译的文字", "请检查选文和替换规则。");
                return;
            }
            if (translate && !string.IsNullOrWhiteSpace(text))
            {
                var sequence = GetClipboardSequenceNumber();
                var from = TransFromComboBox.Text;
                var to = TransToComboBox.Text;
                string translated;
                try
                {
                    var config = Services.SelectedItem as IntranetTranslator;
                    if (config == null || string.IsNullOrEmpty(config.Address))
                    {
                        ReportError("未配置模型", "请先在“服务设置”中添加翻译服务。");
                        return;
                    }
                    if (direct && shortcuts.Confirm && (!ConfirmText(text, config) ||
                        id != _translationId || !GlobalSwitch || sequence != GetClipboardSequenceNumber())) return;
                    Notice.Translating();
                    await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                    if (id != _translationId || (automatic && !CanAutoTranslate)) return;
                    translated = await config.TranslateAsync(text, from, to);
                }
                catch (Exception ex)
                {
                    if (id == _translationId)
                        ReportError("翻译失败", ex is InvalidOperationException ? ex.Message : "请检查模型设置和网络连接。", automatic);
                    return;
                }
                if (id != _translationId) return;
                if (automatic)
                {
                    notice?.Dismiss();
                    if (CanAutoTranslate) ShowReading(text, translated, from + "   →   " + to);
                    return;
                }
                if (ShowResult || (direct && !TranslateEnabled))
                {
                    notice?.Dismiss();
                    var result = SwitchManyPopups.IsOn ? new TranslateResult() :
                        (singleResult != null && singleResult.IsVisible ? singleResult : (singleResult = new TranslateResult()));
                    result.Present(text, translated, from + "   →   " + to);
                }
                if (sequence != GetClipboardSequenceNumber())
                {
                    if (silent) Notice.Warning("翻译完成，未复制", "剪贴板已有新内容，已保留新内容。");
                    return;
                }
                if (!KeepSource) text = translated;
            }

            try
            {
                Clipboard.SetDataObject(text, true);
                if (silent) Notice.Copied();
            }
            catch (ExternalException) { ReportError("复制失败", "剪贴板正被占用，请重试。"); }
        }

        private bool TranslateEnabled => Mode.SelectedIndex > 0;
        private bool ShowResult => Mode.SelectedIndex == 1 || Mode.SelectedIndex == 3;
        private bool KeepSource => Mode.SelectedIndex == 3;

        private void ModeChanged(object sender, SelectionChangedEventArgs e)
        {
            BeginOperation();
            if (!TranslateEnabled) AutoSelect.IsOn = false;
            SwitchManyPopups.Visibility = ShowResult ? Visibility.Visible : Visibility.Collapsed;
            TransFromComboBox.IsEnabled = TransToComboBox.IsEnabled = TranslateEnabled || shortcuts.DirectOn;
            ModeHint.Text = new[] {
                "只处理文本并复制结果，不请求模型。",
                "打开译文窗口，同时将译文复制到剪贴板。",
                "右下角提示“译文已复制”后，按 Ctrl + V 粘贴。",
                "打开译文窗口，剪贴板保留清理和替换后的原文。"
            }[Mode.SelectedIndex];
        }

        private void OpenProject(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "https://github.com/LoimyZh/ClipLingo") { UseShellExecute = true });
            }
            catch (Exception) { MessageBox.Show(this, "无法启动默认浏览器，请检查浏览器设置。", "ClipLingo"); }
        }

        private void HelpKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.F1) return;
            e.Handled = true;
            OpenHelp(sender, e);
        }

        private void OpenHelp(object sender, RoutedEventArgs e)
        {
            new HelpWindow { Owner = this }.ShowDialog();
        }

        private bool updatingServices;
        private void RefreshModel()
        {
            AutoSelect.IsOn = false;
            updatingServices = true;
            try
            {
                var profiles = IntranetTranslator.Profiles.Read();
                Services.ItemsSource = profiles.Items;
                Services.SelectedIndex = profiles.Items.Count == 0 ? -1 : profiles.Selected;
                Services.IsEnabled = profiles.Items.Count > 0;
                ShowDestination();
            }
            catch (Exception)
            {
                Services.ItemsSource = null;
                ModelLabel.Text = "读取配置失败，请检查服务设置。";
            }
            finally { updatingServices = false; }
        }

        private void ShowDestination()
        {
            var item = Services.SelectedItem as IntranetTranslator;
            ModelLabel.Text = item == null ? "尚未配置，请点击服务设置。" :
                (item.Custom ? "自定义地址" : "外网服务") + "  ·  " + new Uri(item.Address).Authority +
                (item.Chat ? "  ·  " + item.SelectedTemplate : "  ·  翻译 API");
            ModelLabel.ToolTip = ModelLabel.Text;
        }

        private void ServiceChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updatingServices || Services.SelectedIndex < 0) return;
            AutoSelect.IsOn = false;
            BeginOperation();
            try
            {
                var profiles = IntranetTranslator.Profiles.Read();
                var selected = (IntranetTranslator)Services.SelectedItem;
                int index = profiles.Items.FindIndex(p => p.Name == selected.Name && p.Address == selected.Address);
                if (index < 0) throw new InvalidOperationException();
                profiles.Selected = index;
                profiles.Write();
                ShowDestination();
            }
            catch (Exception)
            {
                RefreshModel();
                MessageBox.Show("未能保存服务选择，已重新读取配置。");
            }
        }
        internal TextFormat Format { get; private set; }

        private void FormatClick(object sender, RoutedEventArgs e)
        {
            var editor = new FormatWindow(Format) { Owner = this };
            if (editor.ShowDialog() != true) return;
            Format = editor.ReadFields();
            FormatLabel.Text = "格式处理  ·  " + Format.Summary();
            SaveSettings();
        }

        private void RefreshRules()
        {
            RulesButton.Content = "自定义替换  ·  " + rules.Count(r => r.Enabled);
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            GlobalSwitch = false;
            _globalMouseKeyHook.Dispose();
            SaveSettings();
        }

        private void SaveSettings()
        {
            // 记录每个Switch的状态,以便下次打开恢复
            Settings.Default.SwitchCheck[0] = SwitchMain.IsOn.ToString();
            Settings.Default.SwitchCheck[1] = SwitchSpace.IsOn.ToString();
            Settings.Default.SwitchCheck[2] = (Format.WidthMode == 1).ToString();
            var formats = Newtonsoft.Json.JsonConvert.SerializeObject(Format);
            if (Settings.Default.SwitchCheck.Count == 13) Settings.Default.SwitchCheck.Add(formats);
            else Settings.Default.SwitchCheck[13] = formats;
            Settings.Default.SwitchCheck[3] = TranslateEnabled.ToString();
            Settings.Default.SwitchCheck[4] = SwitchManyPopups.IsOn.ToString();
            Settings.Default.SwitchCheck[5] = SwitchAutoStart.IsOn.ToString();
            Settings.Default.SwitchCheck[6] = ShowResult.ToString();
            Settings.Default.SwitchCheck[7] = KeepSource.ToString();
            Settings.Default.SwitchCheck[8] = TransFromComboBox.SelectedIndex.ToString();
            Settings.Default.SwitchCheck[9] = TransToComboBox.SelectedIndex.ToString();
            Settings.Default.SwitchCheck[10] = "3";
            Settings.Default.SwitchCheck[11] = SwitchSelectText.IsOn.ToString();
            Settings.Default.SwitchCheck[12] = shortcuts.PrimaryOn.ToString();
            var bindings = Newtonsoft.Json.JsonConvert.SerializeObject(shortcuts);
            if (Settings.Default.SwitchCheck.Count == 14) Settings.Default.SwitchCheck.Add(bindings);
            else Settings.Default.SwitchCheck[14] = bindings;

            Settings.Default.Save();
        }

        private void MainWindow_OnStateChanged(object sender, EventArgs e)
        {
            if (WindowState != WindowState.Minimized) return;
            NotifyIcon.ShowBalloonTip("ClipLingo", "软件已最小化至托盘，点击图标显示主界面，右键可退出", BalloonIcon.Info);

            Hide();
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            NotifyIcon.Visibility = Visibility.Visible;
            NotifyIcon.ShowBalloonTip("ClipLingo", "软件已最小化至托盘，点击图标显示主界面，右键可退出", BalloonIcon.Info);

            Hide();

            e.Cancel = true;
        }

        public void HideNotifyIcon()
        {
            NotifyIcon.Visibility = Visibility.Visible;
        }

        public void OnAutoStart(bool auto)
        {
            if (auto)
            {
                Show();
                Hide();
                NotifyIcon.Visibility = Visibility.Visible;
            }
            else
            {
                Show();
            }
        }

        private void SwitchAutoStart_OnToggled(object sender, RoutedEventArgs e)
        {
            const string path = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            var key = Registry.CurrentUser.OpenSubKey(path, true);
            if (key == null) return;
            if (SwitchAutoStart.IsOn)
                // 每次软件路径发生变化，系统会视为新软件，生成新的设置文件，因此不用担心路径发生变化
                key.SetValue("CopyPlusPlus", Assembly.GetExecutingAssembly().Location + " /AutoStart");
            else
                key.DeleteValue("CopyPlusPlus", false);
        }

        private void ManualBtn_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            GlobalSwitch = false;

            var manual = new Manual();
            manual.Show();
        }

        private void LineOptions(object sender, RoutedEventArgs e)
        {
            var remain = new RemainOriginal();
            remain.Owner = this;
            remain.ShowDialog();
        }

        private void DiyReplace(object sender, RoutedEventArgs e)
        {
            try
            {
                var editor = new AddReplace { Owner = this };
                if (editor.ShowDialog() != true) return;
                rules = editor.Rules;
                RefreshRules();
            }
            catch (Exception) { MessageBox.Show("无法打开替换规则，请检查用户配置。"); }
        }
    }
}