using Microsoft.Maui.ApplicationModel;
using System.Text.Json.Nodes;

namespace ProximidadSocialApp.Services;

internal static class PushEvents
{
    internal static event Action? AccessChanged;
    internal static event Action? AgendaChanged;
    internal static event Action? SyncCompleted;
    private static readonly SemaphoreSlim ResumeGate = new(1, 1);
    internal static void NotifySync() => MainThread.BeginInvokeOnMainThread(() => SyncCompleted?.Invoke());
    private static string? _fcmToken, _registeredSession, _registeredToken;
    private static readonly SemaphoreSlim RegistrationGate = new(1, 1);
    internal static void TokenReceived(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        _fcmToken = token;
        _ = RegisterIfNeededAsync();
    }
    internal static void ForgetRegistration() { _registeredSession = null; _registeredToken = null; }
    internal static async Task RegisterIfNeededAsync()
    {
        if (!await RegistrationGate.WaitAsync(0)) return;
        try
        {
            var api = ApiService.Shared; var session = api.SessionToken; var token = _fcmToken;
            if (ApiService.Offline || session is null || api.SessionProfile is null || string.IsNullOrEmpty(token) || (_registeredSession == session && _registeredToken == token)) return;
            await api.ModuleRequestAsync(HttpMethod.Post, "push/register", new JsonObject { ["token"] = token });
            if (session == api.SessionToken) { _registeredSession = session; _registeredToken = token; }
        }
        catch { }
        finally { RegistrationGate.Release(); }
    }
    internal static void Notify(string? type)
    {
        MainThread.BeginInvokeOnMainThread(() => { if (type == "permissions_updated") AccessChanged?.Invoke(); else if (type == "agenda_updated") AgendaChanged?.Invoke(); });
    }
    internal static async Task OnConnectionOrResumeAsync()
    {
        if (ApiService.Offline || !await ResumeGate.WaitAsync(0)) return;
        try
        {
            if (ApiService.Shared.SessionProfile is not { } p) return;
            await LocalActivities.WarmAsync(p);
            if (await LocalActivities.HasPendingAsync(p))
            {
                await LocalActivities.SyncAsync(p);
                if (await LocalActivities.HasPendingAsync(p, true)) PendingSyncScheduler.Schedule();
            }
            await RegisterIfNeededAsync();
        }
        catch { }
        finally { ResumeGate.Release(); Notify("permissions_updated"); }
    }
}
