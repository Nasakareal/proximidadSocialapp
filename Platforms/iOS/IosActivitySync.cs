using BackgroundTasks;
using System.Diagnostics;

namespace ProximidadSocialApp.Services;

internal static class IosActivitySync
{
    private const string Identifier = "mx.gob.michoacan.proximidadsocial.activity-sync";

    internal static void Register()
    {
        if (!BGTaskScheduler.Shared.Register(Identifier, null, task => _ = RunAsync(task)))
            Debug.WriteLine("iOS no registró la tarea de sincronización.");
    }

    internal static void Schedule()
    {
        using var request = new BGProcessingTaskRequest(Identifier) { RequiresNetworkConnectivity = true };
        if (!BGTaskScheduler.Shared.Submit(request, out var error))
            Debug.WriteLine($"iOS no programó la sincronización: {error?.LocalizedDescription}");
    }

    internal static void Cancel() => BGTaskScheduler.Shared.Cancel(Identifier);

    private static async Task RunAsync(BGTask task)
    {
        using var expiration = new CancellationTokenSource();
        task.ExpirationHandler = expiration.Cancel;
        var completed = false;
        try
        {
            var api = ApiService.Shared;
            var profile = api.SessionProfile ?? await api.RestoreAsync(expiration.Token);
            if (profile is not null && await LocalActivities.HasPendingAsync(profile, true))
            {
                // Dejar un reintento programado si iOS interrumpe la transferencia.
                Schedule();
                await LocalActivities.SyncAsync(profile, expiration.Token);
            }

            if (!expiration.IsCancellationRequested)
                completed = profile is null || !await LocalActivities.HasPendingAsync(profile, true);
        }
        catch (Exception error)
        {
            Debug.WriteLine($"Sincronización de iOS pendiente: {error.GetType().Name}");
            if (ApiService.Shared.SessionToken is not null) Schedule();
        }
        finally
        {
            task.ExpirationHandler = null;
            task.SetTaskCompleted(completed);
        }
    }
}
