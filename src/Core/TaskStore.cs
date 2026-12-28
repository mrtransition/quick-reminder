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
        public TaskItem Parent;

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

        public string ListName
        {
            get
            {
                foreach (string t in Meta)
                    if (t.Length > 1 && t[0] == '+') return t.Substring(1);
                return "";
            }
        }

        public string Icon
        {
            get
            {
                foreach (string t in Meta)
                    if (t.Length > 1 && t[0] == '~') return t.Substring(1).ToLowerInvariant();
                return "";
            }
        }

        public string Note
        {
            get
            {
                foreach (string t in Meta)
                    if (t.Length > 0 && t[0] == '$') return TaskStore.DecodeNoteToken(t);
                return "";
            }
        }

        public void SetMetaToken(char prefix, string value)
        {
            string[] removePrefixes = prefix == '!' ? new string[] { "!high", "!normal", "!low" } : new string[] { prefix.ToString() };
            for (int i = Meta.Count - 1; i >= 0; i--)
            {
                string t = Meta[i];
                if (t.Length == 0) continue;
                bool match = prefix == '!' ? (t == "!high" || t == "!normal" || t == "!low") : t[0] == prefix;
                if (!match) continue;
                if (prefix == '@')
                {
                    string low = t.ToLowerInvariant();
                    if (!(low == "@daily" || low == "@weekly" || low.StartsWith("@weekly:") || low == "@monthly" || low.StartsWith("@monthly:"))) continue;
                }
                Meta.RemoveAt(i);
            }
            if (string.IsNullOrEmpty(value)) return;
            if (prefix == '$') Meta.Add(TaskStore.EncodeNoteToken(value));
            else if (prefix == '!')
            {
                string v = value.ToLowerInvariant();
                if (v == "high" || v == "low" || v == "normal") Meta.Add("!" + v);
            }
            else Meta.Add(prefix + value);
        }

        public void SetPriority(string p)
        {
            p = (p ?? "").ToLowerInvariant();
            if (p == "high" || p == "low") SetMetaToken('!', p);
            else SetMetaToken('!', "");
        }

        public void SetTags(IEnumerable<string> tags)
        {
            SetMetaToken('#', "");
            if (tags == null) return;
            List<string> seen = new List<string>();
            foreach (string raw in tags)
            {
                string t = (raw ?? "").Trim().TrimStart('#');
                if (t.Length == 0 || t.Length > 20) continue;
                if (seen.Contains(t)) continue;
                if (seen.Count >= 10) break;
                seen.Add(t);
                Meta.Add("#" + t);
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

    public class TaskQuery
    {
        public TaskView View = TaskView.All;
        public string Search = "";
        public string List = null; // null 全部；"" 收件箱；其它为清单名
        public string Tag = null;
        public bool? Completed = null; // null 全部
        public DateTime? From;
        public DateTime? To;
        public string Sort = "default"; // default / due / priority / title
    }

    public class UndoEntry
    {
        public string Description = "";
        internal List<TaskItem> Clones = new List<TaskItem>();
    }

    public class TaskStore
    {
        public readonly string FilePath;
        public List<TaskItem> Items = new List<TaskItem>();
        public DateTime LastWriteUtc = DateTime.MinValue;

        public static readonly string[] IconNames = new string[]
        {
            "", "star", "flag", "calendar", "clock", "list", "heart", "book",
            "cart", "home", "work", "mail", "phone", "bulb", "pill", "note"
        };

        const string Header = "# 快速记录\n\n" +
            "<!-- 由 QuickReminder 管理，可直接在此手动修改。\n" +
            "     状态：- [ ] 待办/待提醒   - [>] 已提醒未完成   - [x] 已完成\n" +
            "     带提醒的写法：- [ ] 2026-12-24 09:00 | 内容 | @daily #工作 !high\n" +
            "     扩展字段：+清单名 ~图标 #标签 $备注（子任务用两个空格缩进） -->\n\n";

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

        static List<string> TokenizeMeta(string seg)
        {
            List<string> toks = new List<string>();
            int i = 0;
            while (i < seg.Length)
            {
                while (i < seg.Length && (seg[i] == ' ' || seg[i] == '\t')) i++;
                if (i >= seg.Length) break;
                int start = i;
                bool inQuote = false;
                while (i < seg.Length)
                {
                    char c = seg[i];
                    if (c == '\\' && inQuote && i + 1 < seg.Length) { i += 2; continue; }
                    if (c == '"') { inQuote = !inQuote; i++; continue; }
                    if (!inQuote && (c == ' ' || c == '\t')) break;
                    i++;
                }
                toks.Add(seg.Substring(start, i - start));
            }
            return toks;
        }

        static bool LooksLikeMetaSegment(string seg)
        {
            List<string> toks = TokenizeMeta(seg);
            if (toks.Count == 0) return false;
            foreach (string t in toks)
            {
                if (t.Length == 0) return false;
                char c = t[0];
                if (c != '@' && c != '#' && c != '!' && c != '+' && c != '~' && c != '$') return false;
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
                foreach (string t in TokenizeMeta(segs[i])) meta.Add(t);
            }
        }

        internal static string EncodeNoteToken(string note)
        {
            if (string.IsNullOrEmpty(note)) return "";
            StringBuilder sb = new StringBuilder("$\"");
            foreach (char c in note)
            {
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') { }
                else if (c == '\t') sb.Append("\\t");
                else if (c == '|') sb.Append("\\p");
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        internal static string DecodeNoteToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token[0] != '$') return "";
            string s = token.Substring(1);
            if (s.Length == 0) return "";
            if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            {
                string inner = s.Substring(1, s.Length - 2);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < inner.Length; i++)
                {
                    char c = inner[i];
                    if (c == '\\' && i + 1 < inner.Length)
                    {
                        char n = inner[++i];
                        if (n == 'n') sb.Append('\n');
                        else if (n == 't') sb.Append('\t');
                        else if (n == '"') sb.Append('"');
                        else if (n == 'p') sb.Append('|');
                        else if (n == '\\') sb.Append('\\');
                        else { sb.Append('\\'); sb.Append(n); }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }
            return s;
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
            List<TaskItem> lastAtDepth = new List<TaskItem>();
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
                if (trim.Length == 0)
                {
                    continue;
                }
                int indent = 0;
                int pos = 0;
                while (pos < line.Length && (line[pos] == ' ' || line[pos] == '\t'))
                {
                    indent += line[pos] == '\t' ? 2 : 1;
                    pos++;
                }
                int depth = indent / 2;
                string t = line.Substring(pos);
                if (t.Length < 7 || t[0] != '-' || t[1] != ' ' || t[2] != '[' || t[4] != ']' || t[5] != ' ')
                {
                    list.Add(RawItem(line));
                    continue;
                }
                char st = t[3];
                int status;
                if (st == ' ') status = 0;
                else if (st == '>') status = 1;
                else if (st == 'x' || st == 'X') status = 2;
                else
                {
                    list.Add(RawItem(line));
                    continue;
                }
                string body = t.Substring(6).Trim();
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
                if (depth > 0 && lastAtDepth.Count > 0)
                {
                    int pi = Math.Min(depth - 1, lastAtDepth.Count - 1);
                    if (pi >= 0) it.Parent = lastAtDepth[pi];
                }
                if (lastAtDepth.Count > depth) lastAtDepth.RemoveRange(depth, lastAtDepth.Count - depth);
                while (lastAtDepth.Count < depth) lastAtDepth.Add(null);
                lastAtDepth.Add(it);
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

        int CompareItems(TaskItem a, TaskItem b)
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
            int ia = Items.IndexOf(a), ib = Items.IndexOf(b);
            if (ia < 0) ia = int.MaxValue;
            if (ib < 0) ib = int.MaxValue;
            return ia.CompareTo(ib);
        }

        bool HasAncestor(TaskItem node, TaskItem ancestor)
        {
            int guard = 0;
            TaskItem p = node == null ? null : node.Parent;
            while (p != null && guard++ < 1000)
            {
                if (object.ReferenceEquals(p, ancestor)) return true;
                p = p.Parent;
            }
            return false;
        }

        List<TaskItem> FlattenForSave()
        {
            Dictionary<TaskItem, List<TaskItem>> children = new Dictionary<TaskItem, List<TaskItem>>();
            List<TaskItem> roots = new List<TaskItem>();
            foreach (TaskItem it in Items)
            {
                TaskItem p = it.Raw ? null : it.Parent;
                if (p != null && (object.ReferenceEquals(p, it) || !Items.Contains(p) || HasAncestor(p, it))) p = null;
                if (p == null) roots.Add(it);
                else
                {
                    List<TaskItem> list;
                    if (!children.TryGetValue(p, out list)) { list = new List<TaskItem>(); children[p] = list; }
                    list.Add(it);
                }
            }
            roots.Sort(CompareItems);
            List<TaskItem> res = new List<TaskItem>();
            foreach (TaskItem r in roots) AppendSubtree(r, children, res);
            return res;
        }

        void AppendSubtree(TaskItem node, Dictionary<TaskItem, List<TaskItem>> children, List<TaskItem> res)
        {
            res.Add(node);
            List<TaskItem> list;
            if (!children.TryGetValue(node, out list)) return;
            list.Sort(CompareItems);
            foreach (TaskItem c in list) AppendSubtree(c, children, res);
        }

        static void AppendLine(StringBuilder sb, TaskItem it, int depth)
        {
            if (it.Raw)
            {
                sb.Append(it.RawLine).Append('\n');
                return;
            }
            string mark = it.Status == 2 ? "x" : (it.Status == 1 ? ">" : " ");
            string body = it.Content.Replace("\r", " ").Replace("\n", " ").Trim();
            if (it.Meta.Count > 0) body += " | " + string.Join(" ", it.Meta.ToArray());
            sb.Append(' ', depth * 2);
            if (it.Due.HasValue)
                sb.AppendFormat("- [{0}] {1:yyyy-MM-dd HH:mm} | {2}\n", mark, it.Due.Value, body);
            else
                sb.AppendFormat("- [{0}] {1}\n", mark, body);
        }

        public void Save()
        {
            List<TaskItem> ordered = FlattenForSave();
            Items = ordered;
            StringBuilder sb = new StringBuilder();
            sb.Append(Header);
            foreach (TaskItem it in Items)
            {
                int depth = 0;
                TaskItem p = it.Parent;
                int guard = 0;
                while (p != null && !it.Raw && guard++ < 100)
                {
                    depth++;
                    p = p.Parent;
                }
                AppendLine(sb, it, depth);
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

        public TaskItem Add(string content, DateTime? due, string listName, string priority, string repeat, string icon, IEnumerable<string> tags, string note)
        {
            TaskItem it = Add(content, due);
            if (!string.IsNullOrEmpty(listName)) it.SetMetaToken('+', listName.Trim());
            it.SetPriority(priority);
            if (!string.IsNullOrEmpty(repeat)) it.SetMetaToken('@', repeat.Trim());
            if (!string.IsNullOrEmpty(icon)) it.SetMetaToken('~', icon.Trim().ToLowerInvariant());
            it.SetTags(tags);
            if (!string.IsNullOrEmpty(note)) it.SetMetaToken('$', note);
            return it;
        }

        public bool IsDescendantOrSelf(TaskItem node, TaskItem ancestor)
        {
            if (node == null || ancestor == null) return false;
            if (object.ReferenceEquals(node, ancestor)) return true;
            return HasAncestor(node, ancestor);
        }

        public List<TaskItem> Subtree(TaskItem root)
        {
            List<TaskItem> res = new List<TaskItem>();
            if (root == null) return res;
            foreach (TaskItem it in Items)
                if (IsDescendantOrSelf(it, root)) res.Add(it);
            return res;
        }

        public bool SetParent(TaskItem child, TaskItem parent)
        {
            if (child == null || child.Raw) return false;
            if (parent != null && (parent.Raw || object.ReferenceEquals(parent, child) || HasAncestor(parent, child))) return false;
            child.Parent = parent;
            return true;
        }

        public int Remove(TaskItem it)
        {
            if (it == null) return 0;
            List<TaskItem> sub = Subtree(it);
            int n = 0;
            foreach (TaskItem x in sub)
                if (Items.Remove(x)) n++;
            return n;
        }

        static List<TaskItem> CloneList(List<TaskItem> source)
        {
            Dictionary<TaskItem, TaskItem> map = new Dictionary<TaskItem, TaskItem>();
            List<TaskItem> clones = new List<TaskItem>();
            foreach (TaskItem it in source)
            {
                TaskItem c = new TaskItem();
                c.Content = it.Content;
                c.Due = it.Due;
                c.Status = it.Status;
                c.Raw = it.Raw;
                c.RawLine = it.RawLine;
                c.Meta = new List<string>(it.Meta);
                map[it] = c;
                clones.Add(c);
            }
            for (int i = 0; i < source.Count && i < clones.Count; i++)
            {
                TaskItem p = source[i].Parent;
                TaskItem cp;
                if (p != null && map.TryGetValue(p, out cp)) clones[i].Parent = cp;
            }
            return clones;
        }

        public UndoEntry Snapshot(string description)
        {
            UndoEntry e = new UndoEntry();
            e.Description = description ?? "";
            e.Clones = CloneList(Items);
            return e;
        }

        public void Restore(UndoEntry entry)
        {
            if (entry == null) return;
            Items = CloneList(entry.Clones);
        }

        public UndoEntry Delete(TaskItem it)
        {
            UndoEntry e = Snapshot("删除");
            Remove(it);
            return e;
        }

        public UndoEntry DeleteCompleted()
        {
            UndoEntry e = Snapshot("清除已完成");
            List<TaskItem> done = new List<TaskItem>();
            foreach (TaskItem it in Items)
                if (!it.Raw && it.Status == 2) done.Add(it);
            foreach (TaskItem it in done)
            {
                foreach (TaskItem child in Items)
                    if (object.ReferenceEquals(child.Parent, it)) child.Parent = it.Parent;
                Items.Remove(it);
            }
            return e;
        }

        public List<string> GetLists()
        {
            List<string> res = new List<string>();
            foreach (TaskItem it in Items)
            {
                if (it.Raw) continue;
                string l = it.ListName;
                if (l.Length > 0 && !res.Contains(l)) res.Add(l);
            }
            res.Sort(StringComparer.CurrentCultureIgnoreCase);
            return res;
        }

        public int RenameList(string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName)) return 0;
            int n = 0;
            foreach (TaskItem it in Items)
            {
                if (it.Raw || it.ListName != oldName) continue;
                it.SetMetaToken('+', newName.Trim());
                n++;
            }
            return n;
        }

        public int DeleteList(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            int n = 0;
            foreach (TaskItem it in Items)
            {
                if (it.Raw || it.ListName != name) continue;
                it.SetMetaToken('+', "");
                n++;
            }
            return n;
        }

        public List<string> GetAllTags()
        {
            List<string> res = new List<string>();
            foreach (TaskItem it in Items)
            {
                if (it.Raw) continue;
                foreach (string t in it.Tags)
                    if (!res.Contains(t)) res.Add(t);
            }
            res.Sort(StringComparer.CurrentCultureIgnoreCase);
            return res;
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

        public List<TaskItem> Query(TaskQuery q, DateTime now)
        {
            if (q == null) q = new TaskQuery();
            List<TaskItem> res = new List<TaskItem>();
            string search = (q.Search ?? "").Trim();
            string tag = (q.Tag ?? "").Trim().TrimStart('#');
            foreach (TaskItem it in Items)
            {
                if (it.Raw) continue;
                if (q.View == TaskView.Today && !(it.Status != 2 && it.Due.HasValue && it.Due.Value.Date == now.Date)) continue;
                if (q.View == TaskView.Upcoming && !(it.Status != 2 && it.Due.HasValue && it.Due.Value > now && it.Due.Value <= now.AddDays(7))) continue;
                if (q.View == TaskView.Overdue && !(it.Status != 2 && it.Due.HasValue && it.Due.Value <= now)) continue;
                if (q.Completed.HasValue)
                {
                    if (q.Completed.Value && it.Status != 2) continue;
                    if (!q.Completed.Value && it.Status == 2) continue;
                }
                if (q.List != null)
                {
                    if (q.List.Length == 0)
                    {
                        if (it.ListName.Length != 0) continue;
                    }
                    else if (it.ListName != q.List) continue;
                }
                if (tag.Length > 0 && !it.Tags.Contains(tag)) continue;
                if (q.From.HasValue || q.To.HasValue)
                {
                    if (!it.Due.HasValue) continue;
                    DateTime d = it.Due.Value.Date;
                    if (q.From.HasValue && d < q.From.Value.Date) continue;
                    if (q.To.HasValue && d > q.To.Value.Date) continue;
                }
                if (search.Length > 0)
                {
                    string hay = it.Content + "\n" + it.Note + "\n" + it.ListName + "\n" + string.Join(" ", it.Tags.ToArray());
                    if (hay.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                }
                res.Add(it);
            }

            string sort = (q.Sort ?? "default").ToLowerInvariant();
            if (sort != "default")
            {
                List<int> indexMap = new List<int>();
                Dictionary<TaskItem, int> map = new Dictionary<TaskItem, int>();
                for (int i = 0; i < res.Count; i++) map[res[i]] = i;
                res.Sort(delegate(TaskItem a, TaskItem b)
                {
                    int c = 0;
                    if (sort == "due")
                    {
                        if (a.Due.HasValue && b.Due.HasValue) c = a.Due.Value.CompareTo(b.Due.Value);
                        else if (a.Due.HasValue) c = -1;
                        else if (b.Due.HasValue) c = 1;
                    }
                    else if (sort == "priority")
                    {
                        c = PriorityRank(a).CompareTo(PriorityRank(b));
                        if (c == 0 && a.Due.HasValue && b.Due.HasValue) c = a.Due.Value.CompareTo(b.Due.Value);
                    }
                    else if (sort == "title")
                    {
                        c = string.Compare(a.Content, b.Content, StringComparison.CurrentCultureIgnoreCase);
                    }
                    if (c != 0) return c;
                    return map[a].CompareTo(map[b]);
                });
            }
            return res;
        }

        public int VisibleDepth(TaskItem item, List<TaskItem> visible)
        {
            int depth = 0;
            TaskItem p = item == null ? null : item.Parent;
            int guard = 0;
            while (p != null && guard++ < 100)
            {
                if (!visible.Contains(p)) break;
                depth++;
                p = p.Parent;
            }
            return depth;
        }
    }
}
