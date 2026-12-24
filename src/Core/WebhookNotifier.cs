using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace QuickReminder.Core
{
    public static class WebhookNotifier
    {
        public const int MaxAttempts = 3;
        public const int BaseDelayMs = 1000;

        public static string HideTitle
        {
            get { return "QuickReminder"; }
        }

        public static string HideBody
        {
            get { return "有一条提醒待查看"; }
        }

        static string JsonEscape(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }

        public static void BuildPayload(string format, string title, string content, out string contentType, out string body)
        {
            title = title ?? "";
            content = content ?? "";
            format = (format ?? "json").Trim().ToLowerInvariant();
            switch (format)
            {
                case "text":
                    contentType = "text/plain; charset=utf-8";
                    body = (title.Length > 0 ? title + "\n" : "") + content;
                    break;
                case "wecom":
                    contentType = "application/json; charset=utf-8";
                    body = "{\"msgtype\":\"text\",\"text\":{\"content\":\"" + JsonEscape(title.Length > 0 ? title + "\n" + content : content) + "\"}}";
                    break;
                case "bark":
                    contentType = "application/json; charset=utf-8";
                    body = "{\"title\":\"" + JsonEscape(title) + "\",\"body\":\"" + JsonEscape(content) + "\"}";
                    break;
                case "telegram":
                    contentType = "application/x-www-form-urlencoded; charset=utf-8";
                    string text = title.Length > 0 ? title + "\n" + content : content;
                    body = "text=" + Uri.EscapeDataString(text);
                    break;
                default:
                    contentType = "application/json; charset=utf-8";
                    body = "{\"title\":\"" + JsonEscape(title) + "\",\"content\":\"" + JsonEscape(content) + "\"}";
                    break;
            }
        }

        public static void ApplyPrivacy(Config cfg, ref string title, ref string content)
        {
            if (cfg != null && cfg.WebhookHideBody)
            {
                title = HideTitle;
                content = HideBody;
            }
        }

        public static bool IsEnabled(Config cfg)
        {
            return cfg != null && !string.IsNullOrEmpty((cfg.WebhookUrl ?? "").Trim());
        }

        public static void NotifyAsync(Config cfg, string title, string content)
        {
            if (!IsEnabled(cfg)) return;
            string url = cfg.WebhookUrl.Trim();
            string format = cfg.WebhookFormat;
            ApplyPrivacy(cfg, ref title, ref content);
            string t = title ?? "";
            string c = content ?? "";
            try
            {
                ThreadPool.QueueUserWorkItem(delegate { SendWithRetry(url, format, t, c); });
            }
            catch (Exception ex)
            {
                Log.Warn("webhook_queue_failed", "error=\"" + ex.Message.Replace("\"", "'") + "\"");
            }
        }

        public static void SendWithRetry(string url, string format, string title, string content)
        {
            string host = "";
            try { host = new Uri(url).Host; } catch { }
            string contentType, body;
            BuildPayload(format, title, content, out contentType, out body);
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "POST";
                    req.ContentType = contentType;
                    req.Timeout = 5000;
                    req.ReadWriteTimeout = 5000;
                    req.AllowAutoRedirect = true;
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    req.ContentLength = bytes.Length;
                    using (Stream rs = req.GetRequestStream()) rs.Write(bytes, 0, bytes.Length);
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        int code = (int)resp.StatusCode;
                        if (code >= 200 && code < 300)
                        {
                            Log.Info("webhook_sent", "host=" + host + " format=" + format + " attempt=" + attempt + " status=" + code);
                            return;
                        }
                        throw new WebException("HTTP " + code);
                    }
                }
                catch (Exception ex)
                {
                    Log.Warn("webhook_attempt_failed", "host=" + host + " format=" + format + " attempt=" + attempt + " error=\"" + ex.Message.Replace("\"", "'") + "\"");
                    if (attempt >= MaxAttempts)
                    {
                        Log.Error("webhook_failed", "host=" + host + " attempts=" + attempt, null);
                        return;
                    }
                    int delay = BaseDelayMs * (1 << (attempt - 1));
                    try { Thread.Sleep(delay); } catch { }
                }
            }
        }
    }
}
