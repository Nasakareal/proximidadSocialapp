using Android.App;
using Android.Content;
using Android.OS;
using Firebase.Messaging;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp;

[Service(Exported = false)]
[IntentFilter(new[] { "com.google.firebase.MESSAGING_EVENT" })]
public sealed class InstitutionalFirebaseService : FirebaseMessagingService
{
    private const string Channel = "institutional_agenda";
    internal static void EnsureChannel(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        if (context.GetSystemService(Context.NotificationService) is NotificationManager manager)
            manager.CreateNotificationChannel(new NotificationChannel(Channel, "Agenda institucional", NotificationImportance.Default));
    }
    public override void OnNewToken(string token)
    {
        base.OnNewToken(token);
        PushEvents.TokenReceived(token);
    }
    public override void OnMessageReceived(RemoteMessage message)
    {
        base.OnMessageReceived(message);
        if (message.Data.TryGetValue("type", out var type)) PushEvents.Notify(type);
        var content = message.GetNotification();
        if (content is null) return;
        if (OperatingSystem.IsAndroidVersionAtLeast(33) && CheckSelfPermission(Android.Manifest.Permission.PostNotifications) != Android.Content.PM.Permission.Granted) return;
        EnsureChannel(this);
        var intent = new Intent(this, typeof(MainActivity)); intent.AddFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        var pending = PendingIntent.GetActivity(this, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26) ? new global::Android.App.Notification.Builder(this, Channel) : new global::Android.App.Notification.Builder(this);
        var notification = builder.SetSmallIcon(Android.Resource.Drawable.IcDialogInfo).SetContentTitle(content.Title ?? "Proximidad Social").SetContentText(content.Body ?? "Consulta la aplicación.").SetContentIntent(pending).SetAutoCancel(true).Build();
        if (GetSystemService(NotificationService) is NotificationManager manager) manager.Notify(System.Random.Shared.Next(1, int.MaxValue), notification);
    }
}
