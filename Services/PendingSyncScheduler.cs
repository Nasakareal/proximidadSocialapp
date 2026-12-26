namespace ProximidadSocialApp.Services;

internal static class PendingSyncScheduler
{
    internal static void Schedule()
    {
#if ANDROID
        try { ActivitySyncJobService.Schedule(); } catch { }
#endif
    }
    internal static void Cancel()
    {
#if ANDROID
        try { ActivitySyncJobService.Cancel(); } catch { }
#endif
    }
}
