using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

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

        static int Main(string[] args)
        {
            ParsingTests();
            StorageTests();
            WebhookTests();
            LogTests();
            Console.WriteLine("单元测试完成：通过 " + pass + "，失败 " + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
