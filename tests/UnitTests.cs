using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using QuickReminder.Core;

namespace QuickReminder.Tests
{
    static class UnitTests
    {
        static int pass = 0, fail = 0;

        static void Check(bool cond, string name, string detail)
        {
            if (cond) pass++;
            else
            {
                fail++;
                Console.WriteLine("FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            }
        }

        static void CheckEq(string name, string actual, string expected)
        {
            Check(actual == expected, name, "actual=" + (actual ?? "null") + " expected=" + (expected ?? "null"));
        }

        static void ParsingTests()
        {
            DateTime now = new DateTime(2026, 12, 23, 10, 0, 0);
            object[][] cases = new object[][]
            {
                new object[] { "明天 9:00 交报告", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "明天9点交报告", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "明天 买牛奶", "2026-12-24 09:00", "买牛奶", ParseConfidence.Medium },
                new object[] { "明天8点半 出门", "2026-12-24 08:30", "出门", ParseConfidence.High },
                new object[] { "明天九点 交报告", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "明天九点半 开会", "2026-12-24 09:30", "开会", ParseConfidence.High },
                new object[] { "明天九点三十分 开会", "2026-12-24 09:30", "开会", ParseConfidence.High },
                new object[] { "明天九点零五 出门", "2026-12-24 09:05", "出门", ParseConfidence.High },
                new object[] { "明天九点一刻 出门", "2026-12-24 09:15", "出门", ParseConfidence.High },
                new object[] { "明天九点三刻 出门", "2026-12-24 09:45", "出门", ParseConfidence.High },
                new object[] { "九点30分 吃药", "2026-12-24 09:30", "吃药", ParseConfidence.High },
                new object[] { "9点三十 吃药", "2026-12-24 09:30", "吃药", ParseConfidence.High },
                new object[] { "晚上9点半 吃药", "2026-12-23 21:30", "吃药", ParseConfidence.High },
                new object[] { "明天２３：４５ 夜宵", "2026-12-24 23:45", "夜宵", ParseConfidence.High },
                new object[] { "明天 9：5 测试", "2026-12-24 09:05", "测试", ParseConfidence.High },
                new object[] { "今天下午3点 开会", "2026-12-23 15:00", "开会", ParseConfidence.High },
                new object[] { "今晚8点 取快递", "2026-12-23 20:00", "取快递", ParseConfidence.High },
                new object[] { "明晚 8点 聚餐", "2026-12-24 20:00", "聚餐", ParseConfidence.High },
                new object[] { "明早 7点 赶车", "2026-12-24 07:00", "赶车", ParseConfidence.High },
                new object[] { "今晚 买牛奶", "2026-12-23 20:00", "买牛奶", ParseConfidence.Medium },
                new object[] { "明早 赶车", "2026-12-24 08:00", "赶车", ParseConfidence.Medium },
                new object[] { "后天 开会", "2026-12-25 09:00", "开会", ParseConfidence.Medium },
                new object[] { "12-24 09:00 买礼物", "2026-12-24 09:00", "买礼物", ParseConfidence.High },
                new object[] { "12月24日 9点 买礼物", "2026-12-24 09:00", "买礼物", ParseConfidence.High },
                new object[] { "12月24日 买礼物", "2026-12-24 09:00", "买礼物", ParseConfidence.Medium },
                new object[] { "2026-12-25 08:30 体检", "2026-12-25 08:30", "体检", ParseConfidence.High },
                new object[] { "30分钟后 喝水", "2026-12-23 10:30", "喝水", ParseConfidence.Medium },
                new object[] { "半小时后 喝水", "2026-12-23 10:30", "喝水", ParseConfidence.Medium },
                new object[] { "三十分钟后 喝水", "2026-12-23 10:30", "喝水", ParseConfidence.Medium },
                new object[] { "两个小时后 写周报", "2026-12-23 12:00", "写周报", ParseConfidence.Medium },
                new object[] { "1天后 复查", "2026-12-24 10:00", "复查", ParseConfidence.Medium },
                new object[] { "9:00 交报告", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "14:30 代码评审", "2026-12-23 14:30", "代码评审", ParseConfidence.High },
                new object[] { "周五 10:00 复盘", "2026-12-25 10:00", "复盘", ParseConfidence.High },
                new object[] { "周三 11:00 复盘", "2026-12-23 11:00", "复盘", ParseConfidence.High },
                new object[] { "下周一 10:00 例会", "2026-12-28 10:00", "例会", ParseConfidence.High },
                new object[] { "周五 复盘", "2026-12-25 09:00", "复盘", ParseConfidence.Medium },
                new object[] { "交报告明天9点", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "提醒我 明天9点 交报告", "2026-12-24 09:00", "交报告", ParseConfidence.High },
                new object[] { "晚上12点 睡觉", "2026-12-24 00:00", "睡觉", ParseConfidence.High },
                new object[] { "下午12点 午饭", "2026-12-23 12:00", "午饭", ParseConfidence.High },
                new object[] { "9点 提醒我 吃药", "2026-12-24 09:00", "吃药", ParseConfidence.High },
                new object[] { "买牛奶", null, "买牛奶", ParseConfidence.Low },
                new object[] { "今天买了3个苹果", null, "今天买了3个苹果", ParseConfidence.Low },
            };
            foreach (object[] c in cases)
            {
                string input = (string)c[0];
                string expDue = (string)c[1];
                string expContent = (string)c[2];
                ParseConfidence expConf = (ParseConfidence)c[3];
                ParsedInput p = TimeParser.Parse(input, now);
                bool okContent = p.Content == expContent;
                bool okDue = expDue == null ? !p.Due.HasValue
                    : (p.Due.HasValue && p.Due.Value.ToString("yyyy-MM-dd HH:mm") == expDue);
                bool okConf = p.Confidence == expConf;
                Check(okContent && okDue && okConf, "parse \"" + input + "\"",
                    "due=" + (p.Due.HasValue ? p.Due.Value.ToString("yyyy-MM-dd HH:mm") : "null") +
                    " content=\"" + p.Content + "\" confidence=" + p.Confidence +
                    " expected due=" + (expDue ?? "null") + " content=\"" + expContent + "\" confidence=" + expConf);
            }
            ParsedInput low = TimeParser.Parse("买牛奶", now);
            Check(!string.IsNullOrEmpty(low.ConfidenceHint), "low confidence hint", "");
            ParsedInput med = TimeParser.Parse("明天 买牛奶", now);
            Check(!string.IsNullOrEmpty(med.ConfidenceHint), "medium confidence hint", "");
        }

        static void StorageTests()
        {
            string dir = Path.Combine(Path.GetTempPath(), "qr_unit_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "reminders.md");
                string original =
                    "# 快速记录\n\n" +
                    "<!-- 自定义头\n     状态说明 -->\n\n" +
                    "- [ ] 2026-12-24 09:00 | 交报告 #工作 !high\n" +
                    "- [>] 2026-12-23 10:00 | 喝水\n" +
                    "- [x] 2026-12-22 08:00 | 已完成\n" +
                    "- [ ] 买牛奶\n" +
                    "- [?] 未知状态行原样保留\n" +
                    "- [ ] 破坏行缺少正文\n" +
                    "普通备注行\n";
                File.WriteAllText(file, original, new UTF8Encoding(false));

                TaskStore s = new TaskStore(file);
                s.Load();
                CheckEq("legacy count", s.Items.Count.ToString(), "7");
                TaskStore reload = new TaskStore(file);
                reload.Load();
                checkItem(reload, "交报告 #工作 !high", new DateTime(2026, 12, 24, 9, 0, 0), 0);
                checkItem(reload, "喝水", new DateTime(2026, 12, 23, 10, 0, 0), 1);
                checkItem(reload, "已完成", new DateTime(2026, 12, 22, 8, 0, 0), 2);
                checkItem(reload, "买牛奶", null, 0);

                reload.Save();
                TaskStore s3 = new TaskStore(file);
                s3.Load();
                CheckEq("roundtrip count", s3.Items.Count.ToString(), "7");
                checkItem(s3, "交报告 #工作 !high", new DateTime(2026, 12, 24, 9, 0, 0), 0);
                checkItem(s3, "喝水", new DateTime(2026, 12, 23, 10, 0, 0), 1);
                checkItem(s3, "已完成", new DateTime(2026, 12, 22, 8, 0, 0), 2);
                checkItem(s3, "买牛奶", null, 0);
                string text = File.ReadAllText(file, Encoding.UTF8);
                Check(text.Contains("- [?] 未知状态行原样保留"), "preserve malformed status line", text);
                Check(text.Contains("- [ ] 破坏行缺少正文"), "preserve malformed body line", text);
                Check(text.Contains("普通备注行"), "preserve plain line", text);
                byte[] bytes = File.ReadAllBytes(file);
                Check(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "no BOM", "");

                s3.Add("新任务", new DateTime(2026, 12, 25, 9, 0, 0));
                s3.Save();
                TaskStore s4 = new TaskStore(file);
                s4.Load();
                CheckEq("add roundtrip", s4.Items.Count.ToString(), "8");
                checkItem(s4, "新任务", new DateTime(2026, 12, 25, 9, 0, 0), 0);
            }
            catch (Exception ex)
            {
                Check(false, "storage exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        static void checkItem(TaskStore s, string content, DateTime? due, int status)
        {
            foreach (TaskItem it in s.Items)
            {
                if (it.Raw) continue;
                if (it.Content != content) continue;
                bool okDue = due.HasValue ? (it.Due.HasValue && it.Due.Value == due.Value) : !it.Due.HasValue;
                Check(okDue && it.Status == status, "item " + content,
                    "due=" + (it.Due.HasValue ? it.Due.Value.ToString("yyyy-MM-dd HH:mm") : "null") + " status=" + it.Status);
                return;
            }
            Check(false, "item missing " + content, "");
        }

        static void WebhookTests()
        {
            string ct, body;
            WebhookNotifier.BuildPayload("json", "提醒：交报告", "明天 9:00", out ct, out body);
            Check(ct.StartsWith("application/json"), "json content type", ct);
            CheckEq("json body", body, "{\"title\":\"提醒：交报告\",\"content\":\"明天 9:00\"}");

            WebhookNotifier.BuildPayload("json", "a\"b\\c\nd", "x\ty", out ct, out body);
            CheckEq("json escape", body, "{\"title\":\"a\\\"b\\\\c\\nd\",\"content\":\"x\\ty\"}");

            WebhookNotifier.BuildPayload("text", "标题", "内容", out ct, out body);
            Check(ct.StartsWith("text/plain"), "text content type", ct);
            CheckEq("text body", body, "标题\n内容");

            WebhookNotifier.BuildPayload("wecom", "标题", "内容", out ct, out body);
            CheckEq("wecom body", body, "{\"msgtype\":\"text\",\"text\":{\"content\":\"标题\\n内容\"}}");

            WebhookNotifier.BuildPayload("bark", "标题", "内容", out ct, out body);
            CheckEq("bark body", body, "{\"title\":\"标题\",\"body\":\"内容\"}");

            WebhookNotifier.BuildPayload("telegram", "标题", "内容", out ct, out body);
            Check(ct.StartsWith("application/x-www-form-urlencoded"), "telegram content type", ct);
            CheckEq("telegram body", body, "text=" + Uri.EscapeDataString("标题\n内容"));

            Config cfg = new Config();
            cfg.WebhookUrl = "https://example.com/hook";
            Check(WebhookNotifier.IsEnabled(cfg), "webhook enabled", "");
            string title = "提醒：隐私内容", content = "正文";
            WebhookNotifier.ApplyPrivacy(cfg, ref title, ref content);
            CheckEq("privacy off keeps title", title, "提醒：隐私内容");
            CheckEq("privacy off keeps body", content, "正文");
            cfg.WebhookHideBody = true;
            WebhookNotifier.ApplyPrivacy(cfg, ref title, ref content);
            CheckEq("privacy on hides title", title, WebhookNotifier.HideTitle);
            CheckEq("privacy on hides body", content, WebhookNotifier.HideBody);
            cfg.WebhookUrl = "";
            Check(!WebhookNotifier.IsEnabled(cfg), "empty webhook disabled", "");
        }

        static void LogTests()
        {
            string dir = Path.Combine(Path.GetTempPath(), "qr_log_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "QuickReminder.log");
                Log.Init(false, file);
                Log.Info("hidden_event", "x=1");
                Check(!File.Exists(file), "log disabled writes nothing", "");
                Log.Init(true, file);
                Log.Info("startup", "version=test");
                Log.Warn("warn_event", "a=b");
                Log.Error("err_event", "c=d", new InvalidOperationException("boom"));
                string text = File.ReadAllText(file, Encoding.UTF8);
                Check(text.Contains("[INFO] event=startup version=test"), "log info line", text);
                Check(text.Contains("[WARN] event=warn_event a=b"), "log warn line", text);
                Check(text.Contains("[ERROR] event=err_event c=d"), "log error line", text);
                Check(text.Contains("boom"), "log exception message", text);
            }
            catch (Exception ex)
            {
                Check(false, "log exception", ex.Message);
            }
            finally
            {
                Log.Init(false, "");
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        static TaskStore TempStore(string content, string name)
        {
            string dir = Path.Combine(Path.GetTempPath(), "qr_p2_" + name + "_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "reminders.md");
            if (content != null) File.WriteAllText(file, content, new UTF8Encoding(false));
            TaskStore s = new TaskStore(file);
            s.Load();
            return s;
        }

        static void StructuredTests()
        {
            string original =
                "# 快速记录\n\n" +
                "- [ ] 2026-12-24 09:00 | 吃药 | @daily\n" +
                "- [ ] 2026-12-24 09:00 | 健身 | @weekly:135\n" +
                "- [ ] 2026-12-24 09:00 | 还信用卡 | @monthly:1\n" +
                "- [ ] 2026-12-24 09:00 | 交报告 | #工作 #重要 !high @custom:x\n" +
                "- [ ] 2026-12-23 18:00 | 今天待办\n" +
                "- [ ] 2027-01-10 09:00 | 远期\n" +
                "- [>] 2026-12-23 08:00 | 已提醒逾期\n" +
                "- [x] 2026-12-22 08:00 | 已完成\n" +
                "- [ ] 买牛奶 | #生活 !low\n" +
                "- [ ] 普通 | 含竖线的旧随记\n";
            TaskStore s = TempStore(original, "structured");
            try
            {
                CheckEq("structured count", s.Items.Count.ToString(), "10");
                TaskItem report = null, milk = null, plain = null;
                foreach (TaskItem it in s.Items)
                {
                    if (it.Content == "交报告") report = it;
                    if (it.Content == "买牛奶") milk = it;
                    if (it.Content.StartsWith("普通 | ")) plain = it;
                }
                Check(report != null, "report parsed", "");
                if (report != null)
                {
                    CheckEq("report priority", report.Priority, "high");
                    Check(report.Tags.Count == 2 && report.Tags.Contains("工作") && report.Tags.Contains("重要"), "report tags", string.Join(",", report.Tags.ToArray()));
                    Check(report.Meta.Contains("@custom:x"), "unknown token kept", string.Join(" ", report.Meta.ToArray()));
                    CheckEq("report display", report.DisplayText, "交报告 #工作 #重要 !high @custom:x");
                }
                Check(milk != null && milk.Priority == "low" && milk.Tags.Contains("生活"), "untimed meta parsed", milk == null ? "null" : milk.DisplayText);
                Check(plain != null && plain.Content == "普通 | 含竖线的旧随记" && plain.Meta.Count == 0, "legacy pipe content preserved", plain == null ? "null" : plain.Content);

                s.Save();
                TaskStore s2 = new TaskStore(s.FilePath);
                s2.Load();
                string text = File.ReadAllText(s.FilePath, Encoding.UTF8);
                Check(text.Contains("- [ ] 2026-12-24 09:00 | 交报告 | #工作 #重要 !high @custom:x"), "meta roundtrip line", text);
                Check(text.Contains("- [ ] 买牛奶 | #生活 !low"), "untimed meta roundtrip", text);
                Check(text.Contains("- [ ] 普通 | 含竖线的旧随记"), "legacy line roundtrip", text);
                CheckEq("reload count", s2.Items.Count.ToString(), "10");
            }
            catch (Exception ex)
            {
                Check(false, "structured exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void PrioritySortTests()
        {
            string original =
                "# 快速记录\n\n" +
                "- [ ] 低优先 | !low\n" +
                "- [ ] 高优先 | !high\n" +
                "- [ ] 普通优先\n" +
                "- [ ] 普通优先2 | !normal\n";
            TaskStore s = TempStore(original, "sort");
            try
            {
                s.Save();
                TaskStore s2 = new TaskStore(s.FilePath);
                s2.Load();
                CheckEq("priority order first", s2.Items[0].Content, "高优先");
                CheckEq("priority order last", s2.Items[3].Content, "低优先");
                bool mid1 = s2.Items[1].Content.StartsWith("普通优先");
                bool mid2 = s2.Items[2].Content.StartsWith("普通优先");
                Check(mid1 && mid2, "priority order middle", s2.Items[1].Content + "," + s2.Items[2].Content);
            }
            catch (Exception ex)
            {
                Check(false, "sort exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void CompleteRepeat(TaskItem it, DateTime now, out TaskItem next)
        {
            TaskStore s = TempStore("", "repeat");
            try
            {
                s.Items.Add(it);
                next = s.Complete(it, now);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void RepeatTests()
        {
            DateTime now = new DateTime(2026, 12, 23, 9, 0, 0);
            try
            {
                TaskItem daily = TestItem("吃药", new DateTime(2026, 12, 23, 10, 0, 0), "@daily");
                TaskItem next;
                CompleteRepeat(daily, now, out next);
                Check(daily.Status == 2, "daily completed", "");
                Check(next != null && next.Due.Value == new DateTime(2026, 12, 24, 10, 0, 0) && next.Status == 0, "daily next", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));
                Check(next != null && next.Meta.Contains("@daily"), "daily meta copied", "");

                TaskItem overdue = TestItem("吃药", new DateTime(2026, 12, 20, 10, 0, 0), "@daily");
                CompleteRepeat(overdue, new DateTime(2026, 12, 23, 11, 0, 0), out next);
                Check(next != null && next.Due.Value == new DateTime(2026, 12, 24, 10, 0, 0), "daily catch-up", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));

                TaskItem weekly = TestItem("健身", new DateTime(2026, 12, 23, 9, 0, 0), "@weekly:135");
                CompleteRepeat(weekly, new DateTime(2026, 12, 23, 8, 0, 0), out next);
                Check(next != null && next.Due.Value == new DateTime(2026, 12, 25, 9, 0, 0), "weekly next fri", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));
                TaskItem weekly2 = TestItem("健身", new DateTime(2026, 12, 23, 9, 0, 0), "@weekly:135");
                CompleteRepeat(weekly2, new DateTime(2026, 12, 26, 9, 0, 0), out next);
                Check(next != null && next.Due.Value == new DateTime(2026, 12, 28, 9, 0, 0), "weekly catch-up mon", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));

                TaskItem monthly = TestItem("还信用卡", new DateTime(2026, 12, 23, 9, 0, 0), "@monthly:1");
                CompleteRepeat(monthly, new DateTime(2026, 12, 23, 8, 0, 0), out next);
                Check(next != null && next.Due.Value == new DateTime(2027, 1, 1, 9, 0, 0), "monthly day 1", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));
                TaskItem monthly31 = TestItem("月末", new DateTime(2027, 1, 31, 9, 0, 0), "@monthly:31");
                CompleteRepeat(monthly31, new DateTime(2027, 1, 31, 8, 0, 0), out next);
                Check(next != null && next.Due.Value == new DateTime(2027, 2, 28, 9, 0, 0), "monthly clamp feb", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));

                TaskItem invalid = TestItem("无效", new DateTime(2026, 12, 23, 10, 0, 0), "@yearly");
                CompleteRepeat(invalid, now, out next);
                Check(invalid.Status == 2 && next == null, "invalid repeat no next", next == null ? "null" : next.Due.Value.ToString("yyyy-MM-dd HH:mm"));

                TaskItem once = TestItem("一次性", new DateTime(2026, 12, 23, 10, 0, 0), null);
                CompleteRepeat(once, now, out next);
                Check(once.Status == 2 && next == null, "once completed no next", "");
            }
            catch (Exception ex)
            {
                Check(false, "repeat exception", ex.Message);
            }
        }

        static TaskItem TestItem(string content, DateTime due, string repeatToken)
        {
            TaskItem it = new TaskItem();
            it.Content = content;
            it.Due = due;
            it.Status = 0;
            if (repeatToken != null) it.Meta.Add(repeatToken);
            return it;
        }

        static void ViewTests()
        {
            string original =
                "# 快速记录\n\n" +
                "- [ ] 2026-12-23 18:00 | 今天晚些\n" +
                "- [ ] 2026-12-24 09:00 | 明天\n" +
                "- [ ] 2027-01-10 09:00 | 远期\n" +
                "- [>] 2026-12-23 08:00 | 已提醒逾期\n" +
                "- [ ] 2026-12-22 08:00 | 待办逾期\n" +
                "- [x] 2026-12-23 09:00 | 已完成\n" +
                "- [ ] 2026-12-30 09:00 | 即将到期边界\n" +
                "- [ ] 买牛奶\n";
            TaskStore s = TempStore(original, "view");
            try
            {
                DateTime now = new DateTime(2026, 12, 23, 10, 0, 0);
                List<TaskItem> all = s.Filter(TaskView.All, now);
                CheckEq("view all", all.Count.ToString(), "8");
                List<TaskItem> today = s.Filter(TaskView.Today, now);
                Check(today.Count == 2, "view today", today.Count.ToString());
                bool hasTonight = false, hasReminded = false;
                foreach (TaskItem it in today)
                {
                    if (it.Content == "今天晚些") hasTonight = true;
                    if (it.Content == "已提醒逾期") hasReminded = true;
                }
                Check(hasTonight && hasReminded, "view today contents", "");
                List<TaskItem> overdue = s.Filter(TaskView.Overdue, now);
                Check(overdue.Count == 2, "view overdue", overdue.Count.ToString());
                bool hasStatus1 = false, hasStatus0 = false;
                foreach (TaskItem it in overdue)
                {
                    if (it.Content == "已提醒逾期" && it.Status == 1) hasStatus1 = true;
                    if (it.Content == "待办逾期" && it.Status == 0) hasStatus0 = true;
                }
                Check(hasStatus1 && hasStatus0, "view overdue statuses", "");
                List<TaskItem> upcoming = s.Filter(TaskView.Upcoming, now);
                Check(upcoming.Count == 3, "view upcoming", upcoming.Count.ToString());
                bool future = false, boundary = false, tonight = false;
                foreach (TaskItem it in upcoming)
                {
                    if (it.Content == "明天") future = true;
                    if (it.Content == "即将到期边界") boundary = true;
                    if (it.Content == "今天晚些") tonight = true;
                }
                Check(future && boundary && tonight, "view upcoming contents", "");
                Check(!s.Filter(TaskView.Overdue, now).Exists(it => it.Content == "即将到期边界"), "boundary not overdue", "");
                Check(s.Filter(TaskView.All, now).Count == s.Items.Count, "view all does not mutate", "");
            }
            catch (Exception ex)
            {
                Check(false, "view exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void MergedFieldTests()
        {
            string original =
                "# 快速记录\n\n" +
                "- [ ] 2026-12-24 09:00 | 交报告 | #工作 !high +工作清单 ~star $\"带 空格 \\p 和竖线 的备注\"\n" +
                "  - [ ] 2026-12-24 10:00 | 写摘要 | #工作 +工作清单\n" +
                "  - [ ] 核对数据 | +工作清单\n" +
                "- [ ] 买牛奶 | #生活 +购物 ~cart\n" +
                "- [ ] 随手记 | #生活\n" +
                "- [x] 已完成 | +购物\n";
            TaskStore s = TempStore(original, "merged");
            try
            {
                CheckEq("merged count", s.Items.Count.ToString(), "6");
                TaskItem report = null, summary = null, check = null, milk = null, noteItem = null;
                foreach (TaskItem it in s.Items)
                {
                    if (it.Content == "交报告") report = it;
                    else if (it.Content == "写摘要") summary = it;
                    else if (it.Content == "核对数据") check = it;
                    else if (it.Content == "买牛奶") milk = it;
                    else if (it.Content == "随手记") noteItem = it;
                }
                Check(report != null && report.ListName == "工作清单" && report.Icon == "star" && report.Note == "带 空格 | 和竖线 的备注", "merged fields parse", report == null ? "null" : report.DisplayText);
                Check(report != null && report.Tags.Contains("工作") && report.Priority == "high", "merged tag priority", "");
                Check(summary != null && report != null && object.ReferenceEquals(summary.Parent, report), "subtask parent first", "");
                Check(check != null && report != null && object.ReferenceEquals(check.Parent, report), "subtask parent second", "");
                Check(milk != null && milk.ListName == "购物" && milk.Icon == "cart", "milk fields", milk == null ? "null" : milk.DisplayText);
                Check(noteItem != null && noteItem.ListName == "" && noteItem.Tags.Contains("生活"), "inbox fields", "");

                s.Save();
                string text = File.ReadAllText(s.FilePath, Encoding.UTF8);
                Check(text.Contains("  - [ ] 2026-12-24 10:00 | 写摘要 | #工作 +工作清单"), "subtask indent save", text);
                Check(text.Contains("+工作清单 ~star $\"带 空格 \\p 和竖线 的备注\""), "note token save", text);
                TaskStore s2 = new TaskStore(s.FilePath);
                s2.Load();
                TaskItem report2 = null, summary2 = null;
                foreach (TaskItem it in s2.Items)
                {
                    if (it.Content == "交报告") report2 = it;
                    if (it.Content == "写摘要") summary2 = it;
                }
                Check(report2 != null && report2.Note == "带 空格 | 和竖线 的备注" && report2.Icon == "star" && report2.ListName == "工作清单", "merged reload", "");
                Check(summary2 != null && report2 != null && object.ReferenceEquals(summary2.Parent, report2), "subtask reload", "");

                List<string> lists = s2.GetLists();
                Check(lists.Count == 2 && lists.Contains("工作清单") && lists.Contains("购物"), "lists derived", string.Join(",", lists.ToArray()));

                TaskQuery q = new TaskQuery();
                q.Search = "摘要";
                CheckEq("query search", s2.Query(q, DateTime.Now).Count.ToString(), "1");
                q = new TaskQuery();
                q.List = "工作清单";
                CheckEq("query list", s2.Query(q, DateTime.Now).Count.ToString(), "3");
                q = new TaskQuery();
                q.List = "";
                CheckEq("query inbox", s2.Query(q, DateTime.Now).Count.ToString(), "1");
                q = new TaskQuery();
                q.Tag = "生活";
                CheckEq("query tag", s2.Query(q, DateTime.Now).Count.ToString(), "2");
                q = new TaskQuery();
                q.Completed = false;
                CheckEq("query uncompleted", s2.Query(q, DateTime.Now).Count.ToString(), "5");
                q = new TaskQuery();
                q.Completed = true;
                CheckEq("query completed", s2.Query(q, DateTime.Now).Count.ToString(), "1");
                q = new TaskQuery();
                q.From = new DateTime(2026, 12, 24);
                q.To = new DateTime(2026, 12, 24);
                CheckEq("query date range", s2.Query(q, DateTime.Now).Count.ToString(), "2");
                q = new TaskQuery();
                q.Sort = "title";
                CheckEq("query sort title count", s2.Query(q, DateTime.Now).Count.ToString(), "6");
                q = new TaskQuery();
                q.Sort = "due";
                List<TaskItem> sorted = s2.Query(q, DateTime.Now);
                Check(sorted.Count == 6 && sorted[0].Content == "交报告" && sorted[1].Content == "写摘要", "query sort due", sorted[0].Content);

                Check(!s2.SetParent(report2, summary2), "cycle rejected", "");
                Check(!s2.SetParent(summary2, summary2), "self parent rejected", "");
                Check(s2.SetParent(summary2, null), "detach parent ok", "");
                Check(s2.SetParent(summary2, report2), "reattach parent ok", "");

                int renamed = s2.RenameList("工作清单", "项目A");
                Check(renamed == 3 && s2.Items.Exists(delegate(TaskItem it) { return it.ListName == "项目A"; }), "rename list", renamed.ToString());
                int deleted = s2.DeleteList("项目A");
                Check(deleted == 3 && !s2.Items.Exists(delegate(TaskItem it) { return it.ListName == "项目A"; }), "delete list", deleted.ToString());
            }
            catch (Exception ex)
            {
                Check(false, "merged exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void UndoTests()
        {
            string original =
                "# 快速记录\n\n" +
                "- [x] 父任务已完成\n" +
                "  - [ ] 子任务未完成\n" +
                "- [ ] 普通任务\n";
            TaskStore s = TempStore(original, "undo");
            try
            {
                TaskItem parent = null, child = null, normal = null;
                foreach (TaskItem it in s.Items)
                {
                    if (it.Content == "父任务已完成") parent = it;
                    else if (it.Content == "子任务未完成") child = it;
                    else if (it.Content == "普通任务") normal = it;
                }
                Check(parent != null && child != null && object.ReferenceEquals(child.Parent, parent), "undo setup", "");
                UndoEntry del = s.Delete(parent);
                CheckEq("delete subtree count", s.Items.Count.ToString(), "1");
                Check(s.Items[0].Content == "普通任务", "delete leaves sibling", "");
                s.Restore(del);
                CheckEq("undo restore count", s.Items.Count.ToString(), "3");
                TaskItem rp = null, rc = null;
                foreach (TaskItem it in s.Items)
                {
                    if (it.Content == "父任务已完成") rp = it;
                    if (it.Content == "子任务未完成") rc = it;
                }
                Check(rp != null && rc != null && object.ReferenceEquals(rc.Parent, rp) && rp.Status == 2, "undo restores hierarchy and status", "");

                UndoEntry clear = s.DeleteCompleted();
                bool hasParent = false, hasChild = false;
                TaskItem newChild = null;
                foreach (TaskItem it in s.Items)
                {
                    if (it.Content == "父任务已完成") hasParent = true;
                    if (it.Content == "子任务未完成") { hasChild = true; newChild = it; }
                }
                Check(!hasParent && hasChild && newChild.Parent == null, "clear completed promotes child", "");
                s.Restore(clear);
                CheckEq("undo clear completed", s.Items.Count.ToString(), "3");
            }
            catch (Exception ex)
            {
                Check(false, "undo exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(s.FilePath), true); } catch { }
            }
        }

        static void BackupTests()
        {
            string dir = Path.Combine(Path.GetTempPath(), "qr_backup_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string data = Path.Combine(dir, "reminders.md");
                string backups = Path.Combine(dir, "backups");
                File.WriteAllText(data, "- [ ] 备份测试\n", new UTF8Encoding(false));
                for (int i = 0; i < 12; i++)
                {
                    File.WriteAllText(data, "- [ ] 备份测试 " + i + "\n", new UTF8Encoding(false));
                    BackupManager.BackupFile(data, backups, 10);
                    System.Threading.Thread.Sleep(5);
                }
                List<string> files = BackupManager.ListBackups(data, backups);
                Check(files.Count == 10, "backup keep 10", files.Count.ToString());
                string latest = File.ReadAllText(files[0], Encoding.UTF8);
                Check(latest.Contains("备份测试 11"), "backup latest content", latest);
                Check(BackupManager.BackupFile(Path.Combine(dir, "missing.md"), backups, 10).Count == 0, "backup missing file safe", "");
            }
            catch (Exception ex)
            {
                Check(false, "backup exception", ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        class FakeLocalNotifier : ILocalNotifier
        {
            public int Count;
            public string LastTitle = "";
            public string LastText = "";
            public bool Throw;

            public void NotifyLocal(string title, string text)
            {
                Count++;
                LastTitle = title;
                LastText = text;
                if (Throw) throw new InvalidOperationException("local boom");
            }
        }

        static void NotificationSinkTests()
        {
            Config cfg = new Config();
            FakeLocalNotifier local = new FakeLocalNotifier();
            NotificationSink sink = new NotificationSink(cfg, local);
            sink.Notify("提醒：交报告", "明天 9:00");
            Check(local.Count == 1 && local.LastTitle == "提醒：交报告" && local.LastText == "明天 9:00", "sink local forwarded", local.LastTitle + "/" + local.LastText);

            local.Throw = true;
            bool threw = false;
            try { sink.Notify("t", "c"); }
            catch { threw = true; }
            Check(!threw && local.Count == 2, "sink local failure isolated", local.Count.ToString());

            NotificationSink noLocal = new NotificationSink(cfg, null);
            bool ok = true;
            try { noLocal.Notify("t", "c"); }
            catch { ok = false; }
            Check(ok, "sink null local safe", "");
        }

        static int Main(string[] args)
        {
            ParsingTests();
            StorageTests();
            WebhookTests();
            LogTests();
            StructuredTests();
            PrioritySortTests();
            RepeatTests();
            ViewTests();
            MergedFieldTests();
            UndoTests();
            BackupTests();
            NotificationSinkTests();
            Console.WriteLine("单元测试完成：通过 " + pass + "，失败 " + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
