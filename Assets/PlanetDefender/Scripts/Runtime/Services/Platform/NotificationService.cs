using System;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS)
using Unity.Notifications;
#endif

namespace PlanetDefender
{
    // Local notifications (Android, iOS): rescheduled every time the player leaves, cleared when they come back.
    // - tomorrow 19:00: the daily reward is ready (or the streak is about to break)
    // - when the offline store fills up: the satellite's gold is waiting
    // Permission is asked after the first finished run, never at launch.
    public static class NotificationService
    {
        static bool initialized;
        public static bool Supported => Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;

#if (UNITY_ANDROID || UNITY_IOS)
        static void Init()
        {
            if (initialized || !Supported) return;
            initialized = true;
            var args = NotificationCenterArgs.Default;
            args.AndroidChannelId = "pd_reminders";
            args.AndroidChannelName = "Planet Defender";
            args.AndroidChannelDescription = "Daily reward and offline gold reminders";
            NotificationCenter.Initialize(args);
        }

        public static void AskPermissionOnce()
        {
            if (!Supported || SaveService.Data.notificationsAsked) return;
            SaveService.Data.notificationsAsked = true;
            SaveService.Save();
            Init();
            NotificationCenter.RequestPermission();
        }

        public static void OnResume()
        {
            if (!Supported || !SaveService.Data.notificationsAsked) return;
            Init();
            NotificationCenter.CancelAllScheduledNotifications();
            NotificationCenter.CancelAllDeliveredNotifications();
        }

        public static void OnLeave()
        {
            if (!Supported || !SaveService.Data.notificationsAsked) return;
            Init();
            NotificationCenter.CancelAllScheduledNotifications();
            var data = SaveService.Data;
            var tomorrow = DateTime.Today.AddDays(DailyService.Pending ? 0 : 1).AddHours(19);
            if (tomorrow <= DateTime.Now.AddMinutes(30)) tomorrow = tomorrow.AddDays(1);
            bool streak = data.dailyStreak >= 2 && !DailyService.Pending;
            Schedule(Loc.T(streak ? "notif_streak_title" : "notif_daily_title"), Loc.F(streak ? "notif_streak_body" : "notif_daily_body", data.dailyStreak + 1), tomorrow);
            double left = OfflineService.MinutesToCap;
            if (OfflineService.Cap > 0 && left > 20) Schedule(Loc.T("notif_offline_title"), Loc.F("notif_offline_body", UIKit.Num(OfflineService.Cap)), DateTime.Now.AddMinutes(left));
        }

        static void Schedule(string title, string body, DateTime when)
        {
            var n = new Notification { Title = title, Text = body };
            NotificationCenter.ScheduleNotification(n, new NotificationDateTimeSchedule(when));
        }
#else
        public static void AskPermissionOnce() { }
        public static void OnResume() { }
        public static void OnLeave() { if (initialized) initialized = false; }
#endif
    }
}
