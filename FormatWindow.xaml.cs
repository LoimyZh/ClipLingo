using System;
using System.Windows;

namespace CopyPlusPlus
{
    public partial class FormatWindow
    {
        private readonly bool manual;
        private bool ready;

        public FormatWindow(TextFormat format, bool manual = false)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            this.manual = manual;
            Widths.ItemsSource = TextFormat.WidthNames;
            Letters.ItemsSource = TextFormat.LetterNames;
            if (manual)
            {
                Save.Content = "仅复制本次结果";
                Sample.Text = Clipboard.ContainsText() ? Clipboard.GetText() : "";
            }
            else Sample.Text = "THE ROLE OF DNA IN SCIENCE [1, 3–5]. A NEW STUDY (2024).";
            LoadFields(format);
        }

        private void LoadFields(TextFormat format)
        {
            ready = false;
            Widths.SelectedIndex = format.WidthMode;
            Letters.SelectedIndex = format.LetterMode;
            Square.IsChecked = format.Square;
            Corner.IsChecked = format.Corner;
            Round.IsChecked = format.Round;
            Curly.IsChecked = format.Curly;
            Keep.IsChecked = format.KeepTerms;
            Terms.Text = format.Terms;
            ready = true;
            Changed(null, null);
        }

        public TextFormat ReadFields() => new TextFormat {
            WidthMode = Widths.SelectedIndex, LetterMode = Letters.SelectedIndex,
            Square = Square.IsChecked == true, Round = Round.IsChecked == true,
            Curly = Curly.IsChecked == true, Corner = Corner.IsChecked == true,
            KeepTerms = Keep.IsChecked == true, Terms = Terms.Text
        };

        private void Changed(object sender, RoutedEventArgs e)
        {
            if (ready) Preview.Text = ReadFields().Apply(Sample.Text);
        }

        private void Reset(object sender, RoutedEventArgs e) => LoadFields(new TextFormat());

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (manual)
            {
                try { Clipboard.SetDataObject(Preview.Text, true); }
                catch (Exception) { MessageBox.Show(this, "剪贴板忙，请重试。"); return; }
            }
            DialogResult = true;
        }
    }
}
