using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class OfflineActivitiesPage : InstitutionalPage
{
    protected override bool AllowOfflineCapture => true;
    private readonly VerticalStackLayout _rows = new() { Spacing = 10 };
    public OfflineActivitiesPage(MobileProfile profile) : base(profile, "Borradores y pendientes")
    {
        Body.Children.Add(Ui.Button("Volver", async () => await Navigation.PopAsync(), false));
        Body.Children.Add(Ui.Text("Las altas sin conexión se guardan en este dispositivo. Los folios se asignan únicamente en el servidor.", 13, false, Ui.Muted));
        Body.Children.Add(Ui.Button("Sincronizar pendientes", async () => await Load(true), false));
        Body.Children.Add(_rows);
    }
    protected override async void OnAppearing() { base.OnAppearing(); PushEvents.SyncCompleted += RefreshAfterSync; await Load(false); }
    protected override void OnDisappearing() { PushEvents.SyncCompleted -= RefreshAfterSync; base.OnDisappearing(); }
    private async void RefreshAfterSync() { if (!Busy) await Load(false); }
    private Task Load(bool sync) => RunAsync(async () =>
    {
        if (!Ui.CanView(Profile) || !Ui.Has(Profile, "actividades.crear")) throw new ApiForbiddenException();
        if (sync && !ApiService.Offline) await LocalActivities.SyncAsync(Profile);
        var drafts = (await LocalActivities.ListAsync(Profile))
            .Where(d => d.Pending is not null || d.ConfirmedId is not null || LocalActivities.HasCapture(d))
            .OrderByDescending(d => d.UpdatedAt)
            .ToList();
        _rows.Children.Clear();
        if (drafts.Count == 0) _rows.Children.Add(Ui.Text("No tienes borradores ni envíos pendientes."));
        foreach (var d in drafts)
        {
            var stack = Ui.Stack(Ui.Text(d.ConfirmedId is long id ? $"Confirmada · folio {id:D6}" : d.Pending is not null ? "Pendiente de sincronizar" : "Borrador", 15, true, Ui.Violet), Ui.Text(d.Text.GetValueOrDefault("description", "Actividad") is { Length: > 0 } text ? text : "Sin descripción"), Ui.Text(d.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"), 12, false, Ui.Muted));
            if (d.PhotoUuids.Count > 0) stack.Children.Add(Ui.Text($"{d.PhotoUuids.Count} fotografías pendientes", 12, true, Ui.Violet));
            if (d.Error.Length > 0) stack.Children.Add(Ui.Text(d.Error, 12, true));
            if (d.ConfirmedId is long folio && !ApiService.Offline) stack.Children.Add(Ui.Button("Ver actividad", async () => await Navigation.PushAsync(new ActivityDetailPage(Profile, folio)), false));
            if (d.Pending is null && d.ConfirmedId is null) stack.Children.Add(Ui.Button("Continuar captura", async () => await Navigation.PushAsync(new ActivityFormPage(Profile, draft: d)), false));
            if (d.Pending is null && (d.ConfirmedId is null || d.PhotoUuids.Count == 0)) stack.Children.Add(Ui.Button(d.ConfirmedId is null ? "Descartar borrador" : "Quitar de esta lista", async () => { if (await DisplayAlertAsync("Confirmar", "¿Quitar este registro local?", "Sí", "No")) { await LocalActivities.RemoveDraftAsync(Profile, d.Uuid); await Load(false); } }, false));
            _rows.Children.Add(Ui.Card(stack));
        }
        SetCreateAction("Registrar actividad", () => ActivityFormPage.OpenNewAsync(this, Profile));
        if (ApiService.Offline) Status("Sin Internet. Puedes continuar capturando.");
    });
}

public sealed class NotificationHistoryPage : InstitutionalPage
{
    private readonly VerticalStackLayout _rows = new() { Spacing = 10 };
    public NotificationHistoryPage(MobileProfile profile) : base(profile, "Notificaciones")
    {
        Body.Children.Add(Ui.Button("Volver", async () => await Navigation.PopAsync(), false));
        Body.Children.Add(Ui.Button("Actualizar", async () => await Load(), false));
        Body.Children.Add(_rows);
    }
    protected override async void OnAppearing() { base.OnAppearing(); await Load(); }
    private Task Load() => RunAsync(async () =>
    {
        var data = await ApiService.Shared.GetModuleAsync("notifications");
        _rows.Children.Clear();
        foreach (var row in ModulePage.Rows(data, "rows")) _rows.Children.Add(Ui.Card(Ui.Stack(Ui.Text(ModulePage.Value(row, "title"), 16, true), Ui.Text(ModulePage.Value(row, "body")), Ui.Text(Ui.Date(ModulePage.Value(row, "sent_at")), 12, false, Ui.Muted))));
        if (_rows.Children.Count == 0) _rows.Children.Add(Ui.Text("No hay notificaciones."));
    });
}
