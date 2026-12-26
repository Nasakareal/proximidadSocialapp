using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

internal static class AccessRefresh
{
    internal static bool Same(MobileProfile a, MobileProfile b) =>
        a.User.Id == b.User.Id && a.User.Name == b.User.Name && a.User.Email == b.User.Email &&
        a.Role.Name == b.Role.Name && a.Role.DisplayName == b.Role.DisplayName &&
        a.SuperAdmin == b.SuperAdmin && a.DemoMode == b.DemoMode && a.AccessVersion == b.AccessVersion && a.MobileSyncVersion == b.MobileSyncVersion &&
        a.Permissions.ToHashSet(StringComparer.Ordinal).SetEquals(b.Permissions);

    private static bool IsCurrent(ContentPage page) => page.Window?.Page is NavigationPage navigation && navigation.CurrentPage == page;

    internal static async Task<bool> VerifyAsync(ContentPage page, MobileProfile previous)
    {
        MobileProfile current;
        try { current = await ApiService.Shared.ProfileAsync(); }
        catch (ApiForbiddenException)
        {
            if (!IsCurrent(page)) return false;
            try { await ApiService.Shared.LogoutAsync(); } catch { ApiService.Shared.ForgetSession(); }
            Ui.Login(page);
            return false;
        }
        if (!IsCurrent(page)) return false;
        if (Same(previous, current)) return true;
        if (page.Window is { } window)
        {
            window.Page = new NavigationPage(new DashboardPage(current, "Tu rol o permisos cambiaron. Se actualizaron las opciones disponibles."))
            { BarBackgroundColor = Ui.Navy, BarTextColor = Colors.White };
        }
        return false;
    }
}
