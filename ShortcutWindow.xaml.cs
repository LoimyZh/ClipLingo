using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace CopyPlusPlus
{
    public sealed class ShortcutSettings
    {
        // Zero represents the original double-copy gesture.
        public int Primary { get; set; }
        public int Direct { get; set; } = (3 << 16) | 0x43;
        public bool PrimaryOn { get; set; } = true;
        public bool DirectOn { get; set; }
        public bool Confirm { get; set; } = true;

        public static string Label(int chord)
        {
            if (chord == 0) return "Ctrl + C + C";
            var mods = (ModifierKeys)(chord >> 16);
            var key = KeyInterop.KeyFromVirtualKey(chord & 65535);
            return (mods.HasFlag(ModifierKeys.Control) ? "Ctrl + " : "") +
                (mods.HasFlag(ModifierKeys.Alt) ? "Alt + " : "") +
                (mods.HasFlag(ModifierKeys.Shift) ? "Shift + " : "") +
                (mods.HasFlag(ModifierKeys.Windows) ? "Win + " : "") +
                (key >= Key.D0 && key <= Key.D9 ? ((int)key - (int)Key.D0).ToString() : key.ToString());
        }

        public static bool Allowed(int chord)
        {
            int key = chord & 65535, mods = chord >> 16;
            if ((mods & 11) == 0 || mods > 15 || key == 123) return false;
            if (mods == 2 && (key == 67 || key == 86 || key == 88)) return false;
            if (mods == 1 && key == 115) return false;
            return (key >= 65 && key <= 90) || (key >= 48 && key <= 57) || (key >= 112 && key <= 135);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr window, int id);

        internal static bool Register(IntPtr window, int id, int chord) =>
            Allowed(chord) && RegisterHotKey(window, id, (uint)(chord >> 16) | 0x4000, (uint)(chord & 65535));
    }

    public partial class ShortcutWindow
    {
        private int primary, direct;
        private DateTime lastCopy;
        public ShortcutSettings Result { get; private set; }

        public ShortcutWindow(ShortcutSettings settings)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            Loaded += Check;
            SetFields(settings);
        }

        private void SetFields(ShortcutSettings settings)
        {
            primary = settings.Primary;
            direct = settings.Direct;
            PrimaryOn.IsChecked = settings.PrimaryOn;
            DirectOn.IsChecked = settings.DirectOn;
            Confirm.IsChecked = settings.Confirm;
            Display();
        }

        private void Display()
        {
            PrimaryKey.Text = ShortcutSettings.Label(primary);
            DirectKey.Text = ShortcutSettings.Label(direct);
            Behavior.Text = DirectOn.IsChecked == true
                ? "常用键只整理文字，独立键才翻译。主界面选“关闭翻译”时，独立键仍会弹窗并复制译文。鼠标划词请在主界面设置。"
                : "常用键按主界面模式处理。想用两个按键分别整理和翻译，请勾选独立翻译快捷键。无需按键的自动划词在主界面开启。";
        }

        private void Record(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape || key == Key.Tab) return;
            e.Handled = true;
            if (e.IsRepeat || (key >= Key.LeftShift && key <= Key.RightAlt) || key == Key.LWin || key == Key.RWin) return;
            int chord = ((int)Keyboard.Modifiers << 16) | KeyInterop.VirtualKeyFromKey(key);
            if (sender == PrimaryKey && key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
            {
                var now = DateTime.UtcNow;
                bool twice = (now - lastCopy).TotalMilliseconds < 900;
                lastCopy = now;
                if (!twice) { Status.Text = "请保持 Ctrl 按下，再按一次 C。"; return; }
                chord = 0;
            }
            else if (!ShortcutSettings.Allowed(chord))
            {
                Status.Text = "该按键被保留或缺少修饰键。请换一个组合，如 Ctrl + Shift + Q。";
                return;
            }
            lastCopy = DateTime.MinValue;
            if (sender == PrimaryKey) primary = chord;
            else direct = chord;
            if (ValidateKeys() && (sender == PrimaryKey ? PrimaryOn : DirectOn).IsChecked != true)
                Status.Text = "已录入。勾选左侧开关并保存后生效。";
        }

        private bool ValidateKeys()
        {
            Display();
            Status.Text = "";
            if (primary == direct && PrimaryOn.IsChecked == true && DirectOn.IsChecked == true) { Status.Text = "两个快捷键不能相同。"; return false; }
            var hwnd = new WindowInteropHelper(this).Handle;
            return Available(hwnd, primary, PrimaryOn.IsChecked == true)
                && Available(hwnd, direct, DirectOn.IsChecked == true);
        }

        private bool Available(IntPtr hwnd, int chord, bool enabled)
        {
            if (!enabled || chord == 0) return true;
            if (!ShortcutSettings.Register(hwnd, 100, chord))
            {
                Status.Text = ShortcutSettings.Label(chord) + " 已被占用或由系统保留。";
                return false;
            }
            ShortcutSettings.UnregisterHotKey(hwnd, 100);
            return true;
        }

        private void Check(object sender, RoutedEventArgs e) => ValidateKeys();
        private void Reset(object sender, RoutedEventArgs e)
        {
            SetFields(new ShortcutSettings());
            ValidateKeys();
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            if (!ValidateKeys()) return;
            Result = new ShortcutSettings { Primary = primary, Direct = direct,
                PrimaryOn = PrimaryOn.IsChecked == true, DirectOn = DirectOn.IsChecked == true,
                Confirm = Confirm.IsChecked == true };
            DialogResult = true;
        }
    }
}
