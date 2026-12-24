using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace QuickReminder.Core
{
    public enum TaskView
    {
        All = 0,
        Today = 1,
        Upcoming = 2,
        Overdue = 3
    }

    public class TaskItem
    {
        public string Content = "";
        public DateTime? Due;
        public int Status; // 0 待办/待提醒, 1 已提醒未完成, 2 已完成
        public bool Raw;
        public string RawLine = "";
        public List<string> Meta = new List<string>();

        public string RepeatToken
        {
            get
            {
                foreach (string t in Meta)
                    if (t.Length > 1 && t[0] == '@') return t;
                return "";
            }
        }

        public string Priority
        {
            get
            {
                foreach (string t in Meta)
                {
                    string v = t.ToLowerInvariant();
                    if (v == "!high") return "high";
                    if (v == "!normal") return "normal";
                    if (v == "!low") return "low";
                }
                return "normal";
            }
        }

        public List<string> Tags
        {
            get
            {
                List<string> tags = new List<string>();
                foreach (string t in Meta)
                    if (t.Length > 1 && t[0] == '#') tags.Add(t.Substring(1));
                return tags;
            }
        }

        public string DisplayText
        {
            get
            {
                if (Raw) return Content;
                if (Meta.Count == 0) return Content;
                return Content + " " + string.Join(" ", Meta.ToArray());
            }
        }
    }

    public class TaskStore
    {
        public readonly string FilePath;
        public List<TaskItem> Items = new List<TaskItem>();
        public DateTime LastWriteUtc = DateTime.MinValue;

        const string Header = "# 快速记录\n\n" +
            "<!-- 由 QuickReminder 管理，可直接在此手动修改。\n" +
            "     状态：- [ ] 待办/待提醒   - [>] 已提醒未完成   - [x] 已完成\n" +
            "     带提醒的写法：- [ ] 2026-12-24 09:00 | 内容 | @daily #工作 !high -->\n\n";

        public TaskStore(string path)
        {
            FilePath = path;
        }

        static bool TrySplitTimed(string body, out DateTime due, out string content)
        {
            due = DateTime.MinValue;
            content = body;
            if (body.Length < 20) return false;
            if (body[16] != ' ' || body[17] != '|' || body[18] != ' ') return false;
            if (!DateTime.TryParseExact(body.Substring(0, 16), "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out due)) return false;
            content = body.Substring(19);
            return true;
        }

        static bool LooksLikeMetaSegment(string seg)
        {
            string[] toks = seg.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (toks.Length == 0) return false;
            foreach (string t in toks)
            {
                char c = t[0];
                if (c != '@' && c != '#' && c != '!') return false;
            }
            return true;
        }

        static void ParseContentAndMeta(string body, bool timed, out string content, out List<string> meta)
        {
            meta = new List<string>();
            content = body.Trim();
            string[] segs = body.Split(new string[] { " | " }, StringSplitOptions.None);
            if (segs.Length < 2)
            {
                content = body.Trim();
                return;
            }
            int firstMeta;
            if (timed)
            {
                firstMeta = 1;
            }
            else
            {
                firstMeta = segs.Length;
                while (firstMeta > 1 && LooksLikeMetaSegment(segs[firstMeta - 1])) firstMeta--;
                if (firstMeta == segs.Length)
                {
                    content = body.Trim();
                    return;
                }
            }
            List<string> parts = new List<string>();
            for (int i = 0; i < firstMeta; i++) parts.Add(segs[i]);
            content = string.Join(" | ", parts.ToArray()).Trim();
            for (int i = firstMeta; i < segs.Length; i++)
            {
                string[] toks = segs[i].Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string t in toks) meta.Add(t);
            }
        }

        public void Load()
        {
            List<TaskItem> list = new List<TaskItem>();
            if (!File.Exists(FilePath))
            {
                Items = list;
                LastWriteUtc = DateTime.MinValue;
                return;
            }
            string text;
            using (FileStream fs = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                text = sr.ReadToEnd();
            }
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool inComment = false;
            bool seenTask = false;
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd();
                string trim = line.Trim();
                if (inComment)
                {
                    if (trim.IndexOf("-->", StringComparison.Ordinal) >= 0) inComment = false;
                    continue;
                }
                if (!seenTask && (trim.Length == 0 || trim.StartsWith("#")))
                    continue;
                if (!seenTask && trim.StartsWith("<!--"))
                {
                    if (trim.IndexOf("-->", StringComparison.Ordinal) < 0) inComment = true;
                    continue;
                }
                if (line.Length < 7 || line[0] != '-' || line[1] != ' ' || line[2] != '[' || line[4] != ']' || line[5] != ' ')
                {
                    if (trim.Length > 0) list.Add(RawItem(line));
                    continue;
                }
                char st = line[3];
                int status;
                if (st == ' ') status = 0;
                else if (st == '>') status = 1;
                else if (st == 'x' || st == 'X') status = 2;
                else
                {
                    list.Add(RawItem(line));
                    continue;
                }
                string body = line.Substring(6).Trim();
                if (body.Length == 0)
                {
                    list.Add(RawItem(line));
                    continue;
                }
                TaskItem it = new TaskItem();
                it.Status = status;
                DateTime dt;
                string content;
                List<string> meta;
                bool timed = TrySplitTimed(body, out dt, out content);
                if (timed)
                {
                    it.Due = dt;
                    string rawContent = content;
                    ParseContentAndMeta(rawContent, true, out content, out meta);
                    it.Content = content;
                    it.Meta = meta;
                }
                else
                {
                    it.Due = null;
                    ParseContentAndMeta(body, false, out content, out meta);
                    it.Content = content;
                    it.Meta = meta;
                }
                if (it.Content.Length == 0)
                {
                    list.Add(RawItem(line));
                    continue;
                }
                seenTask = true;
                list.Add(it);
            }
            Items = list;
            LastWriteUtc = File.GetLastWriteTimeUtc(FilePath);
        }

        static TaskItem RawItem(string line)
        {
            TaskItem it = new TaskItem();
            it.Raw = true;
            it.RawLine = line;
            it.Content = line.Trim();
            it.Status = 0;
            return it;
        }

        static int PriorityRank(TaskItem i)
        {
            string p = i.Priority;
            if (p == "high") return 0;
            if (p == "low") return 2;
            return 1;
        }

        int Rank(TaskItem i)
        {
            if (i.Raw) return 3;
            if (i.Status == 2) return 2;
            if (i.Due.HasValue) return 0;
            return 1;
        }

        public void Save()
        {
            // 未完成：带时间的按时间和优先级升序，然后随记；已完成与未知行放最后
            List<TaskItem> sorted = new List<TaskItem>(Items);
            sorted.Sort(delegate(TaskItem a, TaskItem b)
            {
                int ra = Rank(a), rb = Rank(b);
                if (ra != rb) return ra.CompareTo(rb);
                if (ra == 0 && a.Due.HasValue && b.Due.HasValue)
                {
                    int c = a.Due.Value.CompareTo(b.Due.Value);
                    if (c != 0) return c;
                }
                if (ra != 3 && ra != 2)
                {
                    int pa = PriorityRank(a), pb = PriorityRank(b);
                    if (pa != pb) return pa.CompareTo(pb);
                }
                return 0;
            });
            Items = sorted;

            StringBuilder sb = new StringBuilder();
            sb.Append(Header);
            foreach (TaskItem it in Items)
            {
                if (it.Raw)
                {
                    sb.Append(it.RawLine).Append('\n');
                    continue;
                }
                string mark = it.Status == 2 ? "x" : (it.Status == 1 ? ">" : " ");
                string body = it.Content.Replace("\r", " ").Replace("\n", " ").Trim();
                if (it.Meta.Count > 0) body += " | " + string.Join(" ", it.Meta.ToArray());
                if (it.Due.HasValue)
                    sb.AppendFormat("- [{0}] {1:yyyy-MM-dd HH:mm} | {2}\n", mark, it.Due.Value, body);
                else
                    sb.AppendFormat("- [{0}] {1}\n", mark, body);
            }

            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string tmp = FilePath + ".tmp";
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter sw = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                sw.Write(sb.ToString());
            }
            try
            {
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch
            {
                File.Copy(tmp, FilePath, true);
                try { File.Delete(tmp); } catch { }
            }
            LastWriteUtc = File.GetLastWriteTimeUtc(FilePath);
        }

        public TaskItem Add(string content, DateTime? due)
        {
            TaskItem it = new TaskItem();
            it.Raw = false;
            it.Content = content.Trim();
            it.Due = due;
            it.Status = 0;
            Items.Add(it);
            return it;
        }

        public int Remove(TaskItem it)
        {
            return Items.Remove(it) ? 1 : 0;
        }

        static string RepeatToken(TaskItem it)
        {
            foreach (string t in it.Meta)
                if (t.Length > 1 && t[0] == '@') return t.ToLowerInvariant();
            return "";
        }

        static int WeekdayNumber(DateTime d)
        {
            return ((int)d.DayOfWeek + 6) % 7 + 1;
        }

        static DateTime AddMonthClamped(DateTime baseDate, int months, int day, TimeSpan tod)
        {
            int idx = baseDate.Year * 12 + (baseDate.Month - 1) + months;
            int y = idx / 12;
            int mo = idx % 12 + 1;
            int max = DateTime.DaysInMonth(y, mo);
            if (day > max) day = max;
            if (day < 1) day = 1;
            return new DateTime(y, mo, day).Add(tod);
        }

        public DateTime? NextDue(TaskItem it, DateTime now)
        {
            if (it == null || !it.Due.HasValue) return null;
            string tok = RepeatToken(it);
            if (string.IsNullOrEmpty(tok)) return null;
            DateTime due = it.Due.Value;
            TimeSpan tod = due.TimeOfDay;
            if (tok == "@daily")
            {
                DateTime cand = due.Date.AddDays(1).Add(tod);
                while (cand <= now) cand = cand.AddDays(1);
                return cand;
            }
            if (tok == "@weekly" || tok.StartsWith("@weekly:"))
            {
                bool[] allow = new bool[8];
                if (tok == "@weekly")
                {
                    allow[WeekdayNumber(due)] = true;
                }
                else
                {
                    string set = tok.Substring("@weekly:".Length);
                    if (set.Length == 0) return null;
                    foreach (char ch in set)
                    {
                        if (ch < '1' || ch > '7') return null;
                        allow[ch - '0'] = true;
                    }
                }
                bool any = false;
                for (int i = 1; i <= 7; i++) if (allow[i]) any = true;
                if (!any) return null;
                DateTime cand = due.Date.AddDays(1).Add(tod);
                int guard = 0;
                while (guard++ < 4000)
                {
                    if (allow[WeekdayNumber(cand)] && cand > now) return cand;
                    cand = cand.AddDays(1);
                }
                return null;
            }
            if (tok == "@monthly" || tok.StartsWith("@monthly:"))
            {
                int day = due.Day;
                if (tok.StartsWith("@monthly:"))
                {
                    string s = tok.Substring("@monthly:".Length);
                    if (!int.TryParse(s, out day) || day < 1 || day > 31) return null;
                }
                DateTime cand = AddMonthClamped(due, 1, day, tod);
                int guard = 0;
                while (cand <= now && guard++ < 1200)
                    cand = AddMonthClamped(cand, 1, day, tod);
                if (cand <= now) return null;
                return cand;
            }
            return null;
        }

        public TaskItem Complete(TaskItem it, DateTime now)
        {
            if (it == null || it.Raw) return null;
            it.Status = 2;
            DateTime? next = NextDue(it, now);
            if (!next.HasValue) return null;
            TaskItem ni = new TaskItem();
            ni.Content = it.Content;
            ni.Due = next;
            ni.Status = 0;
            ni.Meta = new List<string>(it.Meta);
            Items.Add(ni);
            return ni;
        }

        public List<TaskItem> Filter(TaskView view, DateTime now)
        {
            if (view == TaskView.All) return new List<TaskItem>(Items);
            List<TaskItem> res = new List<TaskItem>();
            DateTime weekEnd = now.AddDays(7);
            foreach (TaskItem it in Items)
            {
                if (it.Raw) continue;
                if (view == TaskView.Today)
                {
                    if (it.Status != 2 && it.Due.HasValue && it.Due.Value.Date == now.Date) res.Add(it);
                }
                else if (view == TaskView.Upcoming)
                {
                    if (it.Status != 2 && it.Due.HasValue && it.Due.Value > now && it.Due.Value <= weekEnd) res.Add(it);
                }
                else if (view == TaskView.Overdue)
                {
                    if (it.Status != 2 && it.Due.HasValue && it.Due.Value <= now) res.Add(it);
                }
            }
            return res;
        }
    }
}
