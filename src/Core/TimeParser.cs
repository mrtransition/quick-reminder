using System;
using System.Text;
using System.Text.RegularExpressions;

namespace QuickReminder.Core
{
    public enum ParseConfidence
    {
        High = 0,
        Medium = 1,
        Low = 2
    }

    public class ParsedInput
    {
        public string Content = "";
        public DateTime? Due;
        public ParseConfidence Confidence = ParseConfidence.Low;
        public string ConfidenceHint = "";
    }

    public static class TimeParser
    {
        const string CN = "零〇一二两三四五六七八九十";

        static readonly Regex RelRx = new Regex(
            @"^(?:(?<half>半)\s*个?\s*小时|(?<n>\d+|[" + CN + @"]+)\s*个?\s*(?<unit>分钟|分|小时|钟头|天))\s*(?:之|以)?后",
            RegexOptions.Compiled);

        static readonly Regex YearDateRx = new Regex(
            @"^(?<y>\d{4})\s*[-/年.]\s*(?<mo>\d{1,2})\s*[-/月.]\s*(?<d>\d{1,2})\s*[日号]?",
            RegexOptions.Compiled);

        static readonly Regex MonthDayRx = new Regex(
            @"^(?<mo>\d{1,2})\s*[-/月]\s*(?<d>\d{1,2})\s*[日号]?",
            RegexOptions.Compiled);

        static readonly Regex DayWordRx = new Regex(
            @"^(?<day>大后天|今天|今日|明天|明日|后天|今晚|今夜|明早|明晨|明晚)",
            RegexOptions.Compiled);

        static readonly Regex WeekdayRx = new Regex(
            @"^(?:(?<next>下下周|下周|下下个星期|下个星期|下下礼拜|下个礼拜)|(?<cur>这周|这星期|本周|这个星期|周|星期|礼拜))(?<w>[一二三四五六日天])",
            RegexOptions.Compiled);

        static readonly Regex TimeRx = new Regex(
            @"^(?<period>凌晨|清晨|早上|早晨|上午|中午|下午|傍晚|晚上|夜里|夜间)?\s*(?:(?<h1>\d{1,2}|[" + CN + @"]{1,4})\s*[:：]\s*(?<m1>\d{1,2}|[" + CN + @"]{1,4})|(?<h2>\d{1,2}|[" + CN + @"]{1,4})\s*[点时]钟?(?:\s*(?<half>半)|\s*(?<quarter>一刻|三刻)|\s*(?<m2>\d{1,2}|[" + CN + @"]{1,4})\s*分?)?\s*整?)",
            RegexOptions.Compiled);

        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char ch in s)
            {
                if (ch >= '０' && ch <= '９') sb.Append((char)('0' + (ch - '０')));
                else if (ch == '　') sb.Append(' ');
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        static int ParseNumber(string s)
        {
            if (string.IsNullOrEmpty(s)) return -1;
            int n;
            if (int.TryParse(s, out n)) return n;
            int total = 0;
            int num = -1;
            foreach (char ch in s)
            {
                if (ch == '十')
                {
                    if (num < 0) num = 1;
                    total += num * 10;
                    num = 0;
                }
                else
                {
                    int d;
                    if (ch == '零' || ch == '〇') d = 0;
                    else if (ch == '一') d = 1;
                    else if (ch == '二' || ch == '两') d = 2;
                    else if (ch == '三') d = 3;
                    else if (ch == '四') d = 4;
                    else if (ch == '五') d = 5;
                    else if (ch == '六') d = 6;
                    else if (ch == '七') d = 7;
                    else if (ch == '八') d = 8;
                    else if (ch == '九') d = 9;
                    else return -1;
                    if (num < 0) num = 0;
                    num = num * 10 + d;
                }
            }
            if (num > 0) total += num;
            return total;
        }

        class TimeMatch
        {
            public string Period;
            public int Hour;
            public int Minute;
            public int Length;

            public DateTime Apply(DateTime date, string forcedPeriod)
            {
                string p = !string.IsNullOrEmpty(Period) ? Period : forcedPeriod;
                int h = Hour;
                int dayShift = 0;
                if (!string.IsNullOrEmpty(p))
                {
                    if (p == "中午")
                    {
                        if (h >= 1 && h <= 10) h += 12;
                    }
                    else if (p == "下午" || p == "傍晚" || p == "晚上" || p == "夜里" || p == "夜间")
                    {
                        if (h < 12) h += 12;
                        else if (h == 12 && (p == "晚上" || p == "夜里" || p == "夜间"))
                        {
                            h = 0;
                            dayShift = 1;
                        }
                    }
                    else if (p == "凌晨" || p == "清晨" || p == "早上" || p == "早晨" || p == "上午")
                    {
                        if (h == 12) h = 0;
                    }
                }
                return new DateTime(date.Year, date.Month, date.Day, h, Minute, 0).AddDays(dayShift);
            }
        }

        public static DateTime RoundToMinute(DateTime d)
        {
            if (d.Second > 0 || d.Millisecond > 0) d = d.AddMinutes(1);
            return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
        }

        static TimeMatch MatchTime(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            Match m = TimeRx.Match(s);
            if (!m.Success) return null;
            int h, mi;
            if (m.Groups["h1"].Success)
            {
                h = ParseNumber(m.Groups["h1"].Value);
                mi = ParseNumber(m.Groups["m1"].Value);
                if (h < 0 || mi < 0) return null;
            }
            else
            {
                h = ParseNumber(m.Groups["h2"].Value);
                if (h < 0) return null;
                if (m.Groups["half"].Success) mi = 30;
                else if (m.Groups["quarter"].Success) mi = m.Groups["quarter"].Value == "三刻" ? 45 : 15;
                else if (m.Groups["m2"].Success)
                {
                    mi = ParseNumber(m.Groups["m2"].Value);
                    if (mi < 0) return null;
                }
                else mi = 0;
            }
            if (h > 23 || mi > 59) return null;
            TimeMatch tm = new TimeMatch();
            tm.Period = m.Groups["period"].Success ? m.Groups["period"].Value : null;
            tm.Hour = h;
            tm.Minute = mi;
            tm.Length = m.Length;
            return tm;
        }

        static int WeekdayNumber(string w)
        {
            switch (w)
            {
                case "一": return 1;
                case "二": return 2;
                case "三": return 3;
                case "四": return 4;
                case "五": return 5;
                case "六": return 6;
                default: return 0;
            }
        }

        static bool TryParseAt(string str, DateTime now, out DateTime? due, out string rest, out ParseConfidence conf, out string hint)
        {
            due = null;
            rest = null;
            conf = ParseConfidence.Medium;
            hint = "";
            if (string.IsNullOrEmpty(str)) return false;
            Match m;

            // 1. 相对时间：30分钟后 / 2小时后 / 半小时后 / 1天后
            m = RelRx.Match(str);
            if (m.Success)
            {
                DateTime d;
                if (m.Groups["half"].Success)
                {
                    d = now.AddMinutes(30);
                }
                else
                {
                    int n = ParseNumber(m.Groups["n"].Value);
                    if (n < 0 || n > 100000) return false;
                    string u = m.Groups["unit"].Value;
                    if (u == "分钟" || u == "分") d = now.AddMinutes(n);
                    else if (u == "小时" || u == "钟头") d = now.AddHours(n);
                    else d = now.AddDays(n);
                }
                due = RoundToMinute(d);
                rest = str.Substring(m.Length);
                conf = ParseConfidence.Medium;
                hint = "相对时间";
                return true;
            }

            // 2. 今天 / 明天 / 后天 / 今晚 / 明早 / 明晚 ...
            m = DayWordRx.Match(str);
            if (m.Success)
            {
                string dw = m.Groups["day"].Value;
                int dayOffset;
                string forced = null;
                if (dw == "今天" || dw == "今日" || dw == "今晚" || dw == "今夜") dayOffset = 0;
                else if (dw == "明天" || dw == "明日" || dw == "明晚" || dw == "明早" || dw == "明晨") dayOffset = 1;
                else if (dw == "后天") dayOffset = 2;
                else dayOffset = 3;
                if (dw == "今晚" || dw == "今夜" || dw == "明晚") forced = "晚上";
                else if (dw == "明早" || dw == "明晨") forced = "早上";

                string rem = str.Substring(m.Length);
                string remTrim = rem.TrimStart();
                TimeMatch tm = MatchTime(remTrim);
                if (tm != null)
                {
                    due = tm.Apply(now.Date.AddDays(dayOffset), forced);
                    rest = remTrim.Substring(tm.Length);
                    conf = ParseConfidence.High;
                    hint = "";
                    return true;
                }

                // 今天/今日 没写时间：当作普通随记，不设提醒
                if (dw == "今天" || dw == "今日") return false;

                if (dw == "明天" || dw == "明日") due = now.Date.AddDays(1).AddHours(9);
                else if (dw == "后天") due = now.Date.AddDays(2).AddHours(9);
                else if (dw == "大后天") due = now.Date.AddDays(3).AddHours(9);
                else if (dw == "今晚" || dw == "今夜")
                {
                    DateTime t = now.Date.AddHours(20);
                    if (t <= now) t = RoundToMinute(now.AddHours(1));
                    due = t;
                }
                else if (dw == "明晚") due = now.Date.AddDays(1).AddHours(20);
                else due = now.Date.AddDays(1).AddHours(8); // 明早/明晨
                rest = rem;
                conf = ParseConfidence.Medium;
                hint = "未写具体时刻，默认 " + due.Value.ToString("HH:mm");
                return true;
            }

            // 3. 完整日期：2026-12-24 / 2026年12月24日 / 2026/12/24
            m = YearDateRx.Match(str);
            if (m.Success)
            {
                int y, mo, d;
                if (int.TryParse(m.Groups["y"].Value, out y) && int.TryParse(m.Groups["mo"].Value, out mo) && int.TryParse(m.Groups["d"].Value, out d))
                {
                    if (mo >= 1 && mo <= 12 && d >= 1 && d <= 31 && y >= 2000 && y <= 2100)
                    {
                        DateTime date;
                        try { date = new DateTime(y, mo, d); }
                        catch { return false; }
                        string rem = str.Substring(m.Length).TrimStart();
                        TimeMatch tm = MatchTime(rem);
                        if (tm != null)
                        {
                            due = tm.Apply(date, null);
                            rest = rem.Substring(tm.Length);
                            conf = ParseConfidence.High;
                            hint = "";
                        }
                        else
                        {
                            due = date.AddHours(9);
                            rest = str.Substring(m.Length);
                            conf = ParseConfidence.Medium;
                            hint = "未写具体时刻，默认 09:00";
                        }
                        return true;
                    }
                }
            }

            // 4. 月日：12-24 / 12/24 / 12月24日
            m = MonthDayRx.Match(str);
            if (m.Success)
            {
                int mo, d;
                if (int.TryParse(m.Groups["mo"].Value, out mo) && int.TryParse(m.Groups["d"].Value, out d))
                {
                    if (mo >= 1 && mo <= 12 && d >= 1 && d <= 31)
                    {
                        DateTime date;
                        try { date = new DateTime(now.Year, mo, d); }
                        catch { return false; }
                        if (date.Date < now.Date)
                        {
                            try { date = new DateTime(now.Year + 1, mo, d); }
                            catch { return false; }
                        }
                        string rem = str.Substring(m.Length).TrimStart();
                        TimeMatch tm = MatchTime(rem);
                        if (tm != null)
                        {
                            due = tm.Apply(date, null);
                            rest = rem.Substring(tm.Length);
                            conf = ParseConfidence.High;
                            hint = "";
                        }
                        else
                        {
                            DateTime t = date.AddHours(9);
                            if (date.Date == now.Date && t <= now) t = date.AddHours(18);
                            due = t;
                            rest = str.Substring(m.Length);
                            conf = ParseConfidence.Medium;
                            hint = "未写具体时刻，默认 " + t.ToString("HH:mm");
                        }
                        return true;
                    }
                }
            }

            // 5. 周几：周三 / 星期五 / 这周六 / 下周一 / 下下周三
            m = WeekdayRx.Match(str);
            if (m.Success)
            {
                int w = WeekdayNumber(m.Groups["w"].Value);
                int targetMon = (w + 6) % 7;
                int mondayOffset = ((int)now.DayOfWeek + 6) % 7;
                DateTime monday = now.Date.AddDays(-mondayOffset);
                DateTime date;
                if (m.Groups["next"].Success)
                {
                    string pre = m.Groups["next"].Value;
                    if (pre.StartsWith("下下")) date = monday.AddDays(14 + targetMon);
                    else date = monday.AddDays(7 + targetMon);
                }
                else
                {
                    date = monday.AddDays(targetMon);
                    if (date < now.Date) date = date.AddDays(7);
                }
                string rem = str.Substring(m.Length).TrimStart();
                TimeMatch tm = MatchTime(rem);
                if (tm != null)
                {
                    due = tm.Apply(date, null);
                    rest = rem.Substring(tm.Length);
                    conf = ParseConfidence.High;
                    hint = "";
                }
                else
                {
                    DateTime t = date.AddHours(9);
                    if (t <= now) t = t.AddDays(7);
                    due = t;
                    rest = str.Substring(m.Length);
                    conf = ParseConfidence.Medium;
                    hint = "未写具体时刻，默认 09:00";
                }
                return true;
            }

            // 6. 仅时间：9:00 / 15:30 / 9点 / 9点半 / 下午3点
            TimeMatch only = MatchTime(str);
            if (only != null)
            {
                DateTime res = only.Apply(now.Date, null);
                if (res <= now) res = res.AddDays(1);
                due = res;
                rest = str.Substring(only.Length);
                conf = ParseConfidence.High;
                hint = "";
                return true;
            }

            return false;
        }

        public static string CleanContent(string x)
        {
            if (x == null) return "";
            x = x.Trim();
            x = Regex.Replace(x, @"^[,，:：、。;；\-—~～\s]+", "");
            x = Regex.Replace(x, @"^(?:提醒我一下|提醒我|提醒|记得|别忘了|记着)[,，:：、\s]*", "");
            x = Regex.Replace(x, @"^[,，:：、。;；\-—~～\s]+", "");
            x = Regex.Replace(x, @"\s{2,}", " ");
            return x.Trim();
        }

        public static ParsedInput Parse(string input, DateTime now)
        {
            ParsedInput r = new ParsedInput();
            if (input == null) return r;
            string s = Normalize(input.Trim());
            if (s.Length == 0) return r;

            DateTime? due;
            string rest;
            ParseConfidence conf;
            string hint;
            if (TryParseAt(s, now, out due, out rest, out conf, out hint))
            {
                string content = CleanContent(rest);
                if (content.Length > 0)
                {
                    r.Due = due;
                    r.Content = content;
                    r.Confidence = conf;
                    r.ConfidenceHint = hint;
                    return r;
                }
                // 例如只输入了“明天”，按随记处理
                r.Due = null;
                r.Content = CleanContent(s);
                r.Confidence = ParseConfidence.Low;
                r.ConfidenceHint = "未填写事项内容，将作为随记保存";
                return r;
            }

            // 时间写在内容后面，例如“交报告明天9点”
            for (int i = 1; i < s.Length; i++)
            {
                char prev = s[i - 1];
                if (char.IsDigit(prev)) continue;
                if ("-/:.：。、月日号年点时分秒".IndexOf(prev) >= 0) continue;
                DateTime? d2;
                string rem2;
                ParseConfidence conf2;
                string hint2;
                if (TryParseAt(s.Substring(i), now, out d2, out rem2, out conf2, out hint2))
                {
                    string content = CleanContent(s.Substring(0, i) + " " + rem2);
                    if (content.Length == 0) content = CleanContent(s);
                    r.Due = d2;
                    r.Content = content;
                    r.Confidence = conf2;
                    r.ConfidenceHint = hint2;
                    return r;
                }
            }

            r.Due = null;
            r.Content = CleanContent(s);
            r.Confidence = ParseConfidence.Low;
            r.ConfidenceHint = "未识别时间，将作为随记保存；可补充如：明天9点";
            return r;
        }

        public static string DescribeDue(DateTime due, DateTime now)
        {
            string s = due.ToString("yyyy-MM-dd HH:mm");
            if (due.Date == now.Date) s = "今天 " + due.ToString("HH:mm");
            else if (due.Date == now.Date.AddDays(1)) s = "明天 " + due.ToString("HH:mm");
            else if (due.Date == now.Date.AddDays(2)) s = "后天 " + due.ToString("HH:mm");
            return s;
        }
    }
}
