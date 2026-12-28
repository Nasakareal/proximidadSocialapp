namespace ProximidadSocialApp.Services;

internal static class PendingSyncScheduler
{
    internal static void Schedule()
    {
#if ANDROID
        try { ActivitySyncJobService.Schedule(); } catch { }
#elif IOS
        IosActivitySync.Schedule();
#endif
    }
    internal static void Cancel()
    {
#if ANDROID
        try { ActivitySyncJobService.Cancel(); } catch { }
#elif IOS
        IosActivitySync.Cancel();
#endif
    }
}
