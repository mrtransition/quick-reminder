using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace QuickReminder
{
    public class TaskItem
    {
        public string Content = "";
        public DateTime? Due;
        public int Status; // 0 待办/待提醒, 1 已提醒, 2 已完成
        public bool Raw;
        public string RawLine = "";
    }

    public class TaskStore
    {
        public readonly string FilePath;
        public List<TaskItem> Items = new List<TaskItem>();
        public DateTime LastWriteUtc = DateTime.MinValue;

        const string Header = "# 快速记录\n\n" +
            "<!-- 由 QuickReminder 管理，可直接在此手动修改。\n" +
            "     状态：- [ ] 待办/待提醒   - [>] 已提醒未完成   - [x] 已完成\n" +
            "     带提醒的写法：- [ ] 2026-12-24 09:00 | 内容 -->\n\n";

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
                if (TrySplitTimed(body, out dt, out content))
                {
                    it.Due = dt;
                    it.Content = content.Trim();
                }
                else
                {
                    it.Due = null;
                    it.Content = body;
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

        int Rank(TaskItem i)
        {
            if (i.Raw) return 3;
            if (i.Status == 2) return 2;
            if (i.Due.HasValue) return 0;
            return 1;
        }

        public void Save()
        {
            // 未完成：带时间的按时间升序，然后随记；已完成放最后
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
            it.Status = due.HasValue && due.Value <= DateTime.Now ? 0 : 0;
            Items.Add(it);
            return it;
        }

        public int Remove(TaskItem it)
        {
            return Items.Remove(it) ? 1 : 0;
        }
    }
}
