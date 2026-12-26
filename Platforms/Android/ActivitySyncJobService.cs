using Microsoft.Maui.ApplicationModel;
using Android.App;
using Android.App.Job;
using Android.Content;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp;

[Service(Permission = "android.permission.BIND_JOB_SERVICE", Exported = true)]
public sealed class ActivitySyncJobService : JobService
{
    private const int JobId = 72741;
    private int _generation;
    internal static void Schedule()
    {
        var context = global::Android.App.Application.Context;
        if (context.GetSystemService(Context.JobSchedulerService) is not JobScheduler scheduler) return;
        if (scheduler.GetPendingJob(JobId) is not null) return;
        using var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(ActivitySyncJobService)));
        using var builder = new JobInfo.Builder(JobId, component);
        builder.SetRequiredNetworkType(NetworkType.Any);
        builder.SetPersisted(true);
        builder.SetBackoffCriteria(15 * 60 * 1000, BackoffPolicy.Exponential);
        using var job = builder.Build();
        scheduler.Schedule(job!);
    }
    internal static void Cancel()
    {
        if (global::Android.App.Application.Context.GetSystemService(Context.JobSchedulerService) is JobScheduler scheduler) scheduler.Cancel(JobId);
    }
    public override bool OnStartJob(JobParameters? parameters)
    {
        if (parameters is null) return false;
        var generation = ++_generation;
        _ = RunAsync(parameters, generation);
        return true;
    }
    private async Task RunAsync(JobParameters parameters, int generation)
    {
        var retry = false;
        try
        {
            var api = ApiService.Shared;
            var profile = api.SessionProfile ?? await api.RestoreAsync();
            if (profile is not null && generation == _generation && await LocalActivities.HasPendingAsync(profile, true))
            {
                if (ApiService.Offline) retry = true;
                else
                {
                    await LocalActivities.SyncAsync(profile);
                    if (api.SessionProfile is { } current && current.User.Id == profile.User.Id && current.DemoMode == profile.DemoMode && (current.SuperAdmin || current.Permissions.Contains("actividades.crear"))) retry = await LocalActivities.HasPendingAsync(profile, true);
                }
            }
        }
        catch (Exception e) when (ApiService.NetworkFailure(e)) { retry = true; }
        catch { }
        finally { MainThread.BeginInvokeOnMainThread(() => { if (generation == _generation) JobFinished(parameters, retry); }); }
    }
    public override bool OnStopJob(JobParameters? parameters) { _generation++; return true; }
}
