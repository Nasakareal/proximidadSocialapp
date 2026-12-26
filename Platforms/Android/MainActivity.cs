using Android.App;
using Android.Content.PM;
using Android.OS;
using Firebase.Messaging;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize |
        ConfigChanges.Orientation |
        ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity,
    Android.Gms.Tasks.IOnSuccessListener
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        InstitutionalFirebaseService.EnsureChannel(this);

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            if (CheckSelfPermission(Android.Manifest.Permission.PostNotifications)
                != Permission.Granted)
            {
                RequestPermissions(
                    new[] { Android.Manifest.Permission.PostNotifications },
                    1001
                );
            }
        }

        FirebaseMessaging.Instance
            .GetToken()
            .AddOnSuccessListener(this);
    }

    public void OnSuccess(Java.Lang.Object? result)
    {
        if (result?.ToString() is { Length: > 0 } token) PushEvents.TokenReceived(token);
    }
}