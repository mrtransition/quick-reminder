using System;

namespace QuickReminder.Core
{
    public interface ILocalNotifier
    {
        void NotifyLocal(string title, string text);
    }

    public class NotificationSink
    {
        readonly Config cfg;
        readonly ILocalNotifier local;

        public NotificationSink(Config config, ILocalNotifier localNotifier)
        {
            cfg = config;
            local = localNotifier;
        }

        public void Notify(string title, string content)
        {
            if (local != null)
            {
                try { local.NotifyLocal(title, content); }
                catch (Exception ex) { Log.Error("local_notify_failed", "", ex); }
            }
            if (WebhookNotifier.IsEnabled(cfg))
            {
                try { WebhookNotifier.NotifyAsync(cfg, title, content); }
                catch (Exception ex) { Log.Error("webhook_notify_failed", "", ex); }
            }
        }
    }
}
