using ProximidadSocialApp.Models;
using ProximidadSocialApp.ViewModels;
using ProximidadSocialApp.Views;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp;

public partial class MainPage : ContentPage
{
    private readonly LoginViewModel _model = new();
    public MainPage()
    {
        InitializeComponent();
        BindingContext = _model;
        _model.SignedIn += OpenDashboard;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _model.RestoreAsync();
    }
    private void OpenDashboard(MobileProfile profile)
    {
        if (Window is { } window) window.Page = new NavigationPage(new DashboardPage(profile)) { BarBackgroundColor = Color.FromArgb("#101C30"), BarTextColor = Colors.White };
        _ = PushEvents.OnConnectionOrResumeAsync();
    }
    private void TogglePassword(object sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        PasswordToggle.Text = PasswordEntry.IsPassword ? "Mostrar" : "Ocultar";
    }
}
