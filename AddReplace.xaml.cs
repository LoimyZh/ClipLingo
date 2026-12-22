using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;

namespace CopyPlusPlus
{
    public sealed class Replacement
    {
        public event Action Changed;
        private string find = "", replace = "";
        private bool enabled = true;
        public string Find { get => find; set { find = value; Changed?.Invoke(); } }
        public string Replace { get => replace; set { replace = value; Changed?.Invoke(); } }
        public bool Enabled { get => enabled; set { enabled = value; Changed?.Invoke(); } }
    }

    public sealed class ReplacementRules : ObservableCollection<Replacement>
    {
        private static readonly string FileName = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CopyPlusPlus", "rules.dat");

        public static ReplacementRules Load()
        {
            if (!File.Exists(FileName)) return new ReplacementRules();
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser);
            return JsonConvert.DeserializeObject<ReplacementRules>(Encoding.UTF8.GetString(bytes));
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(this));
            File.WriteAllBytes(FileName, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));
        }

        public string Apply(string text)
        {
            foreach (var rule in this)
            {
                if (!rule.Enabled || string.IsNullOrEmpty(rule.Find)) continue;
                var value = rule.Replace ?? "";
                if (value.Length > rule.Find.Length)
                {
                    long size = text.Length;
                    for (int i = 0; (i = text.IndexOf(rule.Find, i, StringComparison.Ordinal)) >= 0; i += rule.Find.Length)
                    {
                        size += value.Length - rule.Find.Length;
                        if (size > 4000000) throw new InvalidOperationException("替换结果过长，请检查规则。");
                    }
                }
                text = text.Replace(rule.Find, value);
            }
            return text;
        }
    }

    public partial class AddReplace : Window
    {
        public ReplacementRules Rules { get; private set; }

        public AddReplace()
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            Rules = ReplacementRules.Load();
            Rows.ItemsSource = Rules;
            foreach (var row in Rules) row.Changed += Preview;
            if (Rules.Count == 0) Add(null, null);
        }

        private void Add(object sender, RoutedEventArgs e)
        {
            var row = new Replacement();
            row.Changed += Preview;
            Rules.Add(row);
            Rows.ScrollIntoView(row);
        }

        private void Remove(object sender, RoutedEventArgs e)
        {
            Rules.Remove((Replacement)((Button)sender).DataContext);
            Preview();
        }

        private void Move(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            int index = Rules.IndexOf((Replacement)button.DataContext);
            int target = index + int.Parse((string)button.Tag);
            if (target < 0 || target >= Rules.Count) return;
            Rules.Move(index, target);
            Preview();
        }

        private void PreviewChange(object sender, TextChangedEventArgs e) { Preview(); }

        private void Preview()
        {
            if (Rules == null) return;
            try { Result.Text = Rules.Apply(Sample.Text); Status.Text = ""; }
            catch (InvalidOperationException ex) { Result.Clear(); Status.Text = ex.Message; }
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            if (Rules.Any(r => string.IsNullOrEmpty(r.Find)))
            {
                Status.Text = "请填写查找内容，或删除空白行。";
                return;
            }
            try { Rules.Save(); }
            catch (Exception) { Status.Text = "保存失败，请检查用户目录权限。"; return; }
            foreach (var row in Rules) row.Changed -= Preview;
            DialogResult = true;
        }
    }
}
