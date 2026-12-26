using Microsoft.Maui.Networking;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
        Connectivity.Current.ConnectivityChanged += (_, e) => { if (e.NetworkAccess == NetworkAccess.Internet) _ = PushEvents.OnConnectionOrResumeAsync(); };
    }
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new MainPage());
        window.Resumed += (_, _) => _ = PushEvents.OnConnectionOrResumeAsync();
        return window;
    }
}
