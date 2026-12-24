using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CopyPlusPlus
{
    public sealed class TextFormat
    {
        public int WidthMode { get; set; }
        public int LetterMode { get; set; }
        public bool Square { get; set; }
        public bool Round { get; set; }
        public bool Curly { get; set; }
        public bool Corner { get; set; }
        public bool KeepTerms { get; set; }
        public string Terms { get; set; } = "AI DNA RNA PDF USA ECG";
        internal static readonly string[] WidthNames = { "宽度不变", "全角转半角", "半角转全角" };
        internal static readonly string[] LetterNames = { "大小写不变", "全部小写", "全部大写", "每个单词首字母大写", "每句话首字母大写", "英文标题式大写", "反转大小写" };
        private static readonly HashSet<string> Small = new HashSet<string>("a an the and but or nor for so yet as at by in of on to up via".Split(' '));

        internal string Summary()
        {
            var list = new List<string>();
            if (WidthMode != 0) list.Add(WidthNames[WidthMode]);
            if (LetterMode != 0) list.Add(LetterNames[LetterMode]);
            if (Square || Round || Curly || Corner) list.Add("移除引用");
            return list.Count == 0 ? "未启用" : string.Join(" · ", list);
        }

        public static string WidthConvert(string text, int mode)
        {
            if (mode == 0) return text;
            var chars = text.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (mode == 1)
                    chars[i] = c == '　' ? ' ' : c >= '！' && c <= '～' ? (char)(c - 65248) : c;
                else
                    chars[i] = c == ' ' ? '　' : c >= '!' && c <= '~' ? (char)(c + 65248) : c;
            }
            return new string(chars);
        }

        private string RemoveCitations(string text)
        {
            const string numbers = @"[ \t　]*[0-9０-９]+(?:[ \t　]*[,，、;；\-‐‑–—−~～－][ \t　]*[0-9０-９]+)*[ \t　]*";
            var patterns = new List<string>();
            if (Square) patterns.Add(@"\[" + numbers + @"\]|［" + numbers + "］");
            if (Corner) patterns.Add("【" + numbers + "】");
            if (Round) patterns.Add(@"\(" + numbers + @"\)|（" + numbers + "）");
            if (Curly) patterns.Add(@"\{" + numbers + @"\}|｛" + numbers + "｝");
            if (patterns.Count == 0) return text;
            var citation = "(?:" + string.Join("|", patterns) + ")";
            // Avoid leaving a space before punctuation or a double space between words.
            return Regex.Replace(text, @"[ \t　]?(?:" + citation + ")+", match =>
            {
                int next = match.Index + match.Length;
                if (!char.IsWhiteSpace(match.Value[0]) || next == text.Length ||
                    char.IsWhiteSpace(text[next]) || ".,;:!?。！？，、；：".IndexOf(text[next]) >= 0)
                    return "";
                return match.Value[0].ToString();
            });
        }

        public static string MergeLines(string text, bool chinese, bool english)
        {
            return Regex.Replace(text, @"\r\n|\r|\n", m =>
            {
                if (m.Index == 0) return "";
                var previous = text[m.Index - 1];
                if ((chinese && previous == '。') || (english && previous == '.')) return m.Value;
                int next = m.Index + m.Length;
                if (next == text.Length || char.IsWhiteSpace(text[next]) || char.IsWhiteSpace(previous) ||
                    (previous >= 0x4e00 && previous <= 0x9fff) || "，。？！《》".IndexOf(previous) >= 0)
                    return "";
                return " ";
            });
        }

        public string Apply(string text)
        {
            text = RemoveCitations(text);
            if (WidthMode == 1) text = WidthConvert(text, 1);
            if (LetterMode != 0) text = ChangeCase(text);
            return WidthMode == 2 ? WidthConvert(text, 2) : text;
        }

        private static readonly Regex NextWord = new Regex(@"\G[^\r\na-zA-Z]*[a-zA-Z]");

        private string ChangeCase(string text)
        {
            var terms = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            if (KeepTerms)
                foreach (string term in Regex.Split(Terms ?? "", @"[\s,，;；]+")) terms[term] = term;
            int end = 0;
            bool first = true;
            return Regex.Replace(text, @"[a-zA-Z]+(?:['’][a-zA-Z]+)*", m =>
            {
                var gap = text.Substring(end, m.Index - end);
                end = m.Index + m.Length;
                bool start = first || Regex.IsMatch(gap, @"[\r\n。！？!?]|[.]\s") ||
                    (LetterMode == 5 && gap.Contains(":"));
                first = false;
                var word = m.Value;
                string exact;
                if (terms.TryGetValue(word, out exact)) return exact;
                if (LetterMode == 6)
                    return Regex.Replace(word, "[a-zA-Z]", c => char.IsUpper(c.Value[0]) ? c.Value.ToLowerInvariant() : c.Value.ToUpperInvariant());
                if (LetterMode == 2) return word.ToUpperInvariant();
                var lower = word.ToLowerInvariant();
                if (LetterMode == 1 || (LetterMode == 4 && !start)) return lower;
                if (LetterMode == 5 && !start && Small.Contains(lower) &&
                    NextWord.IsMatch(text, end))
                    return lower;
                return char.ToUpperInvariant(lower[0]) + lower.Substring(1);
            });
        }
    }
}
