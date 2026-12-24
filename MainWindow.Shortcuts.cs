using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;

using System.Windows.Interop;
using Newtonsoft.Json;
using Forms = System.Windows.Forms;

namespace CopyPlusPlus
{
    public partial class MainWindow
    {
        const int CommonId = 0x5a01, DirectId = 0x5a02;
        private ShortcutSettings shortcuts = new ShortcutSettings();
        private IntPtr handle, firstWindow;
        private DateTime firstCopy;
        private bool active = true, copying, cDown;
        private int generation;

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        private static bool Down(Forms.Keys key) => GetAsyncKeyState((int)key) < 0;
        private static bool WinDown => Down(Forms.Keys.LWin) || Down(Forms.Keys.RWin);
        private static bool ModifiersDown => WinDown || Down(Forms.Keys.ControlKey) ||
            Down(Forms.Keys.ShiftKey) || Down(Forms.Keys.Menu);
        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int size);

        private static uint ProcessOf(IntPtr hwnd)
        {
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            return pid;
        }

        public bool GlobalSwitch
        {
            get => active;
            set { if (value != active) { active = value; if (!active) AutoSelect.IsOn = false; BindKeys(); } }
        }

        private void SetupKeys(string json, bool enabled)
        {
            try { shortcuts = (json == null ? null : JsonConvert.DeserializeObject<ShortcutSettings>(json))
                    ?? new ShortcutSettings { PrimaryOn = enabled }; }
            catch (JsonException) { shortcuts = new ShortcutSettings { PrimaryOn = false }; }
            SourceInitialized += (s, e) =>
            {
                handle = new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(handle).AddHook(HotKey);
                BindKeys();
            };
            _globalMouseKeyHook.KeyDown += CopyGesture;
            _globalMouseKeyHook.KeyUp += (s,e) => { if (e.KeyCode == Forms.Keys.C) cDown = false; };
            BindKeys();
        }

        private void BindKeys()
        {
            generation++;
            firstWindow = IntPtr.Zero;
            bool common = shortcuts.PrimaryOn, direct = shortcuts.DirectOn;
            if (handle != IntPtr.Zero)
            {
                ShortcutSettings.UnregisterHotKey(handle, CommonId);
                ShortcutSettings.UnregisterHotKey(handle, DirectId);
                if (active && common && shortcuts.Primary != 0)
                    common = ShortcutSettings.Register(handle, CommonId, shortcuts.Primary);
                if (active && direct)
                    direct = ShortcutSettings.Register(handle, DirectId, shortcuts.Direct);
            }
            ShortcutSummary.Text = !active ? "快捷键已暂停" :
                (shortcuts.DirectOn ? "仅格式  " : "常用  ") +
                (!shortcuts.PrimaryOn ? "关闭" : common ? ShortcutSettings.Label(shortcuts.Primary) : "冲突，请更换") +
                "     ·     独立翻译  " + (!shortcuts.DirectOn ? "关闭" : direct ? ShortcutSettings.Label(shortcuts.Direct) : "冲突，请更换");
            TransFromComboBox.IsEnabled = TransToComboBox.IsEnabled = TranslateEnabled || shortcuts.DirectOn;
            if (active && (common != shortcuts.PrimaryOn || direct != shortcuts.DirectOn))
                Notice.Warning("快捷键冲突", "请在快捷键设置中更换被占用的组合。");
        }

        private void EditShortcuts(object sender, RoutedEventArgs e)
        {
            bool resume = active;
            active = false;
            BindKeys();
            try
            {
                var editor = new ShortcutWindow(shortcuts) { Owner = this };
                if (editor.ShowDialog() != true) return;
                shortcuts = editor.Result;
                SaveSettings();
            }
            finally { active = resume; BindKeys(); }
        }

        private void CopyGesture(object sender, Forms.KeyEventArgs e)
        {
            if (e.KeyCode == Forms.Keys.C && cDown) return;
            if (e.KeyCode == Forms.Keys.C) cDown = true;
            if (copying || !active || !shortcuts.PrimaryOn || shortcuts.Primary != 0 ||
                e.KeyData != (Forms.Keys.C | Forms.Keys.Control) || WinDown)
            {
                firstWindow = IntPtr.Zero;
                return;
            }
            var window = GetForegroundWindow();
            var now = DateTime.UtcNow;
            if (firstWindow == window && window != IntPtr.Zero && (now - firstCopy).TotalMilliseconds < 900)
            {
                firstWindow = IntPtr.Zero;
                var sequence = GetClipboardSequenceNumber();
                var stamp = generation;
                Dispatcher.InvokeAsync(() => Capture(window, false, false, sequence, stamp));
            }
            else { firstWindow = window; firstCopy = now; }
        }

        private IntPtr HotKey(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x312 && (w == (IntPtr)CommonId || w == (IntPtr)DirectId))
            {
                handled = true;
                bool direct = w == (IntPtr)DirectId;
                int chord = direct ? shortcuts.Direct : shortcuts.Primary;
                if ((direct ? shortcuts.DirectOn : shortcuts.PrimaryOn) &&
                    (l.ToInt32() & 0xffff000f) == ((chord << 16) | (chord >> 16)))
                {
                    var window = GetForegroundWindow();
                    int stamp = generation;
                    Dispatcher.InvokeAsync(() => Capture(window, direct, true, 0, stamp));
                }
            }
            return IntPtr.Zero;
        }

        private async void Capture(IntPtr window, bool direct, bool requestCopy, uint sequence, int stamp)
        {
            if (copying || !active || stamp != generation || window == IntPtr.Zero || !IsEnabled) return;
            var pid = ProcessOf(window);
            if (pid == 0 || pid == ProcessOf(handle)) return;
            copying = true;
            firstWindow = IntPtr.Zero;
            int id = BeginOperation();
            try
            {
                if (requestCopy)
                {
                    var name = new System.Text.StringBuilder(128);
                    GetClassName(window, name, name.Capacity);
                    if (name.ToString() == "ConsoleWindowClass" || name.ToString() == "CASCADIA_HOSTING_WINDOW_CLASS")
                    {
                        Notice.Warning("终端不支持自动复制", "请手动复制后使用手动处理。");
                        return;
                    }
                    for (int i = 0; i < 80 && ModifiersDown; i++)
                        await Task.Delay(20);
                    if (stamp != generation || id != _translationId || window != GetForegroundWindow()) return;
                    if (ModifiersDown) { Notice.Warning("快捷键已取消", "请及时松开组合键。"); return; }
                    sequence = GetClipboardSequenceNumber();
                    Forms.SendKeys.SendWait("^c");
                }
                for (int i = 0; i < 30; i++)
                {
                    await Task.Delay(i == 0 ? 100 : 25);
                    if (stamp != generation || id != _translationId || window != GetForegroundWindow()) return;
                    uint current = GetClipboardSequenceNumber();
                    if (current == sequence || current == 0 || ProcessOf(GetClipboardOwner()) != pid) continue;
                    string text;
                    try { text = Clipboard.GetText(); }
                    catch (ExternalException) { continue; }
                    if (current != GetClipboardSequenceNumber()) continue;
                    if (string.IsNullOrWhiteSpace(text)) break;
                    ProcessSelection(text, !direct && shortcuts.DirectOn, direct);
                    return;
                }
                Notice.Warning("未获取到新选文", "请选中文字后重试，或使用手动处理。");
            }
            catch (Exception) { Notice.Warning("复制失败", "请检查目标窗口是否允许复制。"); }
            finally { copying = false; }
        }

        private bool ConfirmText(string text, IntranetTranslator service)
        {
            var preview = text.Length > 140 ? text.Substring(0, 140) + "…" : text;
            return MessageBox.Show("发送到 " + service.Name + "（" + new Uri(service.Address).Authority +
                "）进行翻译？\n\n共 " + text.Length + " 个字符，以下为开头预览\n" + preview,
                "ClipLingo · 确认翻译", MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }
    }
}
