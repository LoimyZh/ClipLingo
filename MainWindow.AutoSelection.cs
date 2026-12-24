using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using Forms = System.Windows.Forms;

namespace CopyPlusPlus
{
    public partial class MainWindow
    {
        private int dragNumber;
        private Point? dragStart;
        private bool readingSelection;
        private TranslateResult readingResult;
        private IntranetTranslator approvedService;

        private void AutoChanged(object sender, RoutedEventArgs e)
        {
            if (!AutoSelect.IsOn)
            {
                dragNumber++;
                approvedService = null;
                SwitchSelectText.IsEnabled = true;
                if (readingResult != null && readingResult.IsVisible) readingResult.Close();
                BeginOperation();
                return;
            }

            var service = Services.SelectedItem as IntranetTranslator;
            if (!GlobalSwitch || service == null || !TranslateEnabled)
            {
                AutoSelect.IsOn = false;
                MessageBox.Show(this, "请先恢复运行、配置服务并选择一种翻译模式，再开启自动划词。", "ClipLingo");
                return;
            }
            string message = "本次运行期间，在其他程序中用鼠标拖选文字，松开后将自动发送到\n" +
                service.Name + "（" + new Uri(service.Address).Authority + "）。\n\n" +
                "每次划选都可能发送敏感内容或产生费用，不会逐条确认。仅弹窗显示，不改剪贴板。是否开启？";
            if (MessageBox.Show(this, message, "开启自动划词翻译", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                AutoSelect.IsOn = false;
                return;
            }
            approvedService = service;
            SwitchSelectText.IsEnabled = false;
        }

        private void StartDrag(Forms.MouseEventArgs e)
        {
            dragNumber++;
            dragStart = approvedService != null && e.Button == Forms.MouseButtons.Left && e.Clicks == 1
                ? new Point(e.X, e.Y) : (Point?)null;
        }

        private void FinishDrag(Point end)
        {
            var start = dragStart;
            dragStart = null;
            if (!start.HasValue || (start.Value - end).Length < 5) return;
            int drag = dragNumber;
            var window = GetForegroundWindow();
            Dispatcher.InvokeAsync(() => ReadDrag(start.Value, end, window, drag));
        }

        private bool CanAutoTranslate => GlobalSwitch && AutoSelect.IsOn && TranslateEnabled &&
            approvedService != null && Services.SelectedItem == approvedService && IsEnabled;

        private async void ReadDrag(Point start, Point end, IntPtr window, int drag)
        {
            uint pid = ProcessOf(window);
            if (pid == 0 || pid == ProcessOf(handle) || !CanAutoTranslate || dragNumber != drag) return;
            int operation = _translationId;
            await Task.Delay(300);
            if (drag != dragNumber || operation != _translationId || !CanAutoTranslate ||
                readingSelection || window != GetForegroundWindow() || ModifiersDown || copying) return;

            readingSelection = true;
            string text;
            try { text = await Task.Run(() => ReadRange(start, end, pid)); }
            finally { readingSelection = false; }
            if (drag != dragNumber || operation != _translationId || !CanAutoTranslate ||
                window != GetForegroundWindow() || copying || string.IsNullOrWhiteSpace(text)) return;
            ProcessSelection(text, false, false, true);
        }

        // Never synthesize Ctrl+C for unattended selection. Require one range at the drag location.
        internal static string ReadRange(Point start, Point end, uint pid)
        {
            try
            {
                var element = AutomationElement.FromPoint(start);
                for (int depth = 0; element != null && depth < 10; depth++)
                {
                    if (element.Current.ProcessId != pid || element.Current.IsPassword) return null;
                    object pattern;
                    if (element.TryGetCurrentPattern(TextPattern.Pattern, out pattern))
                    {
                        var ranges = ((TextPattern)pattern).GetSelection();
                        if (ranges == null || ranges.Length != 1) return null;
                        bool from = false, to = false;
                        foreach (var box in ranges[0].GetBoundingRectangles())
                        {
                            var area = box;
                            area.Inflate(10, 8);
                            from |= area.Contains(start);
                            to |= area.Contains(end);
                        }
                        if (!from || !to) return null;
                        var text = ranges[0].GetText(5001);
                        return text != null && text.Length <= 5000 ? text : null;
                    }
                    element = TreeWalker.ControlViewWalker.GetParent(element);
                }
            }
            catch (Exception) { /* An unavailable or closed control cannot supply a safe selection. */ }
            return null;
        }

        private void ShowReading(string text, string translated, string direction)
        {
            if (readingResult == null || !readingResult.IsVisible)
                readingResult = new TranslateResult { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = SystemParameters.WorkArea.Right - 528, Top = SystemParameters.WorkArea.Bottom - 365 };
            readingResult.Present(text, translated, direction);
        }
    }
}
