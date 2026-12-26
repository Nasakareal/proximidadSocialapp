using System.Collections.ObjectModel;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public partial class DashboardPage : ContentPage
{
    private readonly MobileProfile _profile;
    private readonly ObservableCollection<FeedPost> _posts = [];
    private string _cursor = "";
    private bool _busy;
    private bool _visible, _checkingAccess, _networkFailure;
    private string _initialNotice;
    public DashboardPage(MobileProfile profile, string notice = "")
    {
        InitializeComponent();
        _profile = profile;
        _initialNotice = notice;
        AccountButton.Text = profile.User.Initials;
        DemoBanner.IsVisible = profile.DemoMode;
        DemoBanner.Text = string.IsNullOrWhiteSpace(profile.DemoLabel) ? "MODO DE PRUEBAS" : profile.DemoLabel;
        FeedList.ItemsSource = _posts;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _visible = true;
        RefreshControl.IsVisible=false;
        PushEvents.AccessChanged += OnAccessChanged;
        DraftsButton.IsVisible = Ui.CanView(_profile) && Ui.Has(_profile, "actividades.crear");
        await LoadAsync(true);
    }
    protected override void OnDisappearing()
    {
        _visible = false;
        PushEvents.AccessChanged -= OnAccessChanged;
        InstitutionalMenu.Close(RootGrid);
        base.OnDisappearing();
    }
    private async void OnAccessChanged()
    {
        if (_visible && !_busy && !_checkingAccess) await LoadAsync(true);
    }
    private async void OpenDrafts(object? sender, EventArgs e)
    {
        if (_busy || !Ui.CanView(_profile) || !Ui.Has(_profile, "actividades.crear")) return;
        if (!ApiService.Offline && !await CheckAccessAsync() && !_networkFailure) return;
        await Navigation.PushAsync(new OfflineActivitiesPage(_profile));
    }
    private async void OpenNotifications(object? sender, EventArgs e)
    {
        if (!_busy && await CheckAccessAsync()) await Navigation.PushAsync(new NotificationHistoryPage(_profile));
    }
    private async Task<bool> CheckAccessAsync()
    {
        if (_checkingAccess) return false;
        _checkingAccess = true;
        _networkFailure = false;
        if (ApiService.Offline) { _checkingAccess = false; _networkFailure = true; _posts.Clear(); RefreshControl.IsVisible = false; SetStatus("Sin Internet. Puedes capturar actividades en Borradores y pendientes."); return false; }
        try
        {
            var valid = await AccessRefresh.VerifyAsync(this, _profile);
            RefreshControl.IsVisible=valid && Ui.CanView(_profile);
            return valid;
        }
        catch (SessionExpiredException) { ReturnToLogin(); return false; }
        catch (Exception error) { _networkFailure = ApiService.NetworkFailure(error); _posts.Clear(); _cursor=""; RefreshControl.IsVisible=false; InstitutionalMenu.Close(RootGrid); SetStatus(ApiService.ErrorMessage(error)); return false; }
        finally { _checkingAccess = false; }
    }
    private async void RefreshClicked(object sender, EventArgs e) => await LoadAsync(true);
    private async void RefreshRequested(object sender, EventArgs e)
    {
        try { await LoadAsync(true); }
        finally { RefreshControl.IsRefreshing = false; }
    }
    private async void LoadMoreClicked(object sender, EventArgs e) => await LoadAsync(false);
    private async Task LoadAsync(bool refresh)
    {
        if (_busy || _checkingAccess || (!refresh && string.IsNullOrEmpty(_cursor))) return;
        SetBusy(true);
        SetStatus("");
        try
        {
            if (refresh) { _posts.Clear(); _cursor = ""; }
            if (!await CheckAccessAsync()) return;
            FeedPage page;
            if (refresh)
            {
                var dashboard = await ApiService.Shared.DashboardAsync();
                _posts.Clear();
                _cursor = "";
                if (!dashboard.CanViewActivities) { RefreshControl.IsVisible=false; SetStatus("Publicaciones restringidas. No tienes acceso al feed de actividades."); return; }
                RefreshControl.IsVisible=true;
                page = dashboard.Feed;
            }
            else page = await ApiService.Shared.FeedAsync(_cursor);
            var seen = _posts.Select(p => p.Id).ToHashSet();
            foreach (var post in page.Posts) if (seen.Add(post.Id)) _posts.Add(post);
            _cursor = !refresh && page.NextCursor == _cursor ? "" : page.NextCursor;
            if (_initialNotice.Length > 0) { SetStatus(_initialNotice); _initialNotice = ""; }
            else if (_posts.Count == 0) SetStatus("Aún no hay publicaciones disponibles.");
        }
        catch (SessionExpiredException) { ReturnToLogin(); }
        catch (Exception error)
        {
            _posts.Clear(); _cursor = "";
            SetStatus(ApiService.ErrorMessage(error));
        }
        finally { SetBusy(false); }
    }
    private void SetStatus(string text) { StatusLabel.Text = text; StatusLabel.IsVisible = text.Length > 0; }
    private void SetBusy(bool busy)
    {
        _busy = busy;
        BusyIndicator.IsVisible = busy;
        BusyIndicator.IsRunning = busy;
        MoreButton.IsVisible = !string.IsNullOrEmpty(_cursor);
        MoreButton.IsEnabled = !busy;
        AccountButton.IsEnabled = !busy;
    }
    private async void OpenMenu(object sender, EventArgs e)
    {
        if (!_busy && !InstitutionalMenu.Close(RootGrid) && await CheckAccessAsync()) InstitutionalMenu.Show(this, RootGrid, _profile);
    }
    private async void OpenAccount(object sender, EventArgs e)
    {
        if (!_busy && !InstitutionalMenu.Close(RootGrid) && await CheckAccessAsync()) InstitutionalMenu.ShowAccount(this, RootGrid, _profile);
    }
    private async void OpenActivity(object sender, EventArgs e)
    {
        if (!_busy && sender is Button { CommandParameter: long id } && await CheckAccessAsync()) await Navigation.PushAsync(new ActivityDetailPage(_profile, id));
    }
    protected override bool OnBackButtonPressed()
    {
        if (InstitutionalMenu.Close(RootGrid)) return true;
        return base.OnBackButtonPressed();
    }
    private void ReturnToLogin()
    {
        _posts.Clear(); _cursor = "";
        if (Window is { } window) window.Page = new MainPage();
    }
}
