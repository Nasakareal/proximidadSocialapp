using System.Text.Json;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

internal static class ModuleDetails
{
    internal static bool Flag(JsonElement data, string key) => data.ValueKind == JsonValueKind.Object && data.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.True;
    internal static JsonElement Child(JsonElement data, string key) => data.ValueKind == JsonValueKind.Object && data.TryGetProperty(key, out var value) ? value : default;
    internal static long Id(JsonElement data) => long.TryParse(ModulePage.Value(data, "id"), out var id) ? id : 0;
    internal static Func<Page>? Create(MobileProfile p, string key, JsonElement row)
    {
        var id = Id(row);
        if (id <= 0) return null;
        return key switch
        {
            "citizen" => () => new ModuleDetailPage(p, key, "Conversación institucional", $"citizen-attention/{id}", id),
            "gender" => () => new ModuleDetailPage(p, key, "Expediente de atención", $"gender-cases/{id}", id),
            "personal" => () => new ModuleDetailPage(p, key, "Expediente de personal", $"settings/personal/{id}", id),
            "patrols" => () => new ModuleDetailPage(p, key, "Ficha vehicular", $"settings/patrullas/{id}", id),
            "weapons" => () => new ModuleDetailPage(p, key, "Ficha de armamento", $"settings/armamentos/{id}", id),
            _ => null
        };
    }
    internal static void Fields(VerticalStackLayout card, JsonElement data, params (string Key, string Label)[] fields)
    {
        foreach (var f in fields)
        {
            var value = ModulePage.Value(data, f.Key);
            if (string.IsNullOrWhiteSpace(value)) continue;
            card.Children.Add(Ui.Text(f.Label, 12, true, Ui.Muted));
            card.Children.Add(Ui.Text(value, 15));
        }
    }
}

public sealed class ModuleDetailPage : InstitutionalPage
{
    private readonly string _key, _endpoint;
    private readonly long _id;
    private readonly VerticalStackLayout _content = new() { Spacing = 12 };
    public ModuleDetailPage(MobileProfile profile, string key, string title, string endpoint, long id) : base(profile, title)
    {
        _key = key; _endpoint = endpoint; _id = id;
        Body.Children.Add(Ui.Button("Volver", async () => { if (!Busy) await Navigation.PopAsync(); }, false));
        Body.Children.Add(Ui.Button("Actualizar", async () => await LoadAsync(), false));
        Body.Children.Add(_content);
    }
    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    protected override void OnDisappearing() { _content.Children.Clear(); base.OnDisappearing(); }
    private Task LoadAsync() => RunAsync(async () =>
    {
        _content.Children.Clear();
        if(!Ui.CanOpenModule(Profile,_key))throw new ApiForbiddenException();
        var data = await ApiService.Shared.GetModuleAsync(_endpoint);
        var card = Ui.Stack();
        var row = ModuleDetails.Child(data, "row");
        switch (_key)
        {
            case "personal":
                ModuleDetails.Fields(card, row, ("nombre","Nombre"),("ap_paterno","Apellido paterno"),("ap_materno","Apellido materno"),("grado","Grado"),("puesto","Puesto"),("area","Área"),("turno","Turno"),("categoria","Categoría"),("estatus","Estatus"));
                var personalConfig = await ApiService.Shared.GetModuleAsync("settings/personal");
                var personalGrants = ModuleDetails.Child(personalConfig, "grants");
                if (ModuleDetails.Flag(personalGrants,"resguardos_patrullas")) AddResguardos(card, 1, 2);
                if (ModuleDetails.Flag(personalGrants,"resguardos_armamentos")) AddResguardos(card, 2, 2);
                break;
            case "patrols":
                ModuleDetails.Fields(card, row, ("numero_economico","Número económico"),("tipo","Tipo"),("marca","Marca"),("modelo","Modelo"),("linea","Línea"),("placas","Placas"),("color","Color"),("activa","Activa"),("observaciones","Observaciones"));
                var patrolConfig = await ApiService.Shared.GetModuleAsync("settings/patrullas");
                if (ModuleDetails.Flag(ModuleDetails.Child(patrolConfig,"grants"),"resguardos")) AddResguardos(card, 1, 1);
                break;
            case "weapons":
                ModuleDetails.Fields(card, row, ("matricula","Matrícula"),("tipo","Tipo"),("clase","Clase"),("marca","Marca"),("modelo","Modelo"),("calibre","Calibre"),("estatus","Estatus"),("observaciones","Observaciones"));
                var weaponConfig = await ApiService.Shared.GetModuleAsync("settings/armamentos");
                if (ModuleDetails.Flag(ModuleDetails.Child(weaponConfig,"grants"),"resguardos")) AddResguardos(card, 2, 1);
                break;
            case "citizen":
                ModuleDetails.Fields(card, data, ("id","Identificador"),("status","Estado"),("assigned","Operador asignado"),("window_open","Ventana abierta"),("opt_out","Solicitó no recibir mensajes"));
                card.Children.Add(Ui.Text("Canal confidencial. No sustituye al 911.",12,false,Ui.Muted));
                if (Ui.Has(Profile,"atencion_ciudadana.datos_sensibles"))
                {
                    ModuleDetails.Fields(card,data,("phone","Contacto"));
                    var messages = ModuleDetails.Child(data,"messages");
                    if (messages.ValueKind == JsonValueKind.Array)
                    foreach (var message in messages.EnumerateArray().Reverse())
                    {
                        var entry = Ui.Stack(Ui.Text(ModulePage.Value(message,"direction")=="in"?"Recibido":"Enviado",12,true,Ui.Violet));
                        ModuleDetails.Fields(entry,message,("text","Mensaje"),("state","Estado"));
                        card.Children.Add(Ui.Card(entry));
                    }
                }
                break;
            case "gender":
                ModuleDetails.Fields(card,ModuleDetails.Child(data,"case"),("folio","Folio"),("status","Estado"),("urgency","Valoración humana de riesgo"),("source","Origen"),("created","Creación"),("updated","Actualización"));
                if (Ui.Has(Profile,"violencia_genero.datos_sensibles"))
                {
                    ModuleDetails.Fields(card,ModuleDetails.Child(data,"data"),("name","Nombre"),("contact","Contacto"),("safe_contact","Contacto seguro"),("municipality","Municipio"),("description","Descripción"),("needs","Necesidades"));
                    var events = ModuleDetails.Child(data,"events");
                    if (events.ValueKind == JsonValueKind.Array)
                    foreach (var item in events.EnumerateArray())
                    {
                        var entry = Ui.Stack(Ui.Text("Intervención",14,true));
                        ModuleDetails.Fields(entry,item,("kind","Tipo"),("created","Fecha de registro"));
                        ModuleDetails.Fields(entry,ModuleDetails.Child(item,"data"),("note","Nota"),("institution","Institución"),("date","Fecha"));
                        card.Children.Add(Ui.Card(entry));
                    }
                }
                break;
        }
        if (card.Children.Count == 0) card.Children.Add(Ui.Text("No hay información disponible para tu perfil."));
        _content.Children.Add(Ui.Card(card));
    });
    private void AddResguardos(VerticalStackLayout card, int kind, int scope)
    {
        if(!Ui.CanOpenModule(Profile,"resguardos"))return;
        var title = kind == 1 ? "Resguardos de patrullas" : "Resguardos de armamento";
        card.Children.Add(Ui.Button(title, async () =>
        {
            if (!Busy) await Navigation.PushAsync(new ModulePage(Profile,"resguardos",title,$"settings/resguardos/{kind}/{scope}/{_id}","rows",25,("nombre","Elemento"),("bien","Identificador"),("fecha","Asignación"),("devolucion","Devolución"),("folio","Folio"),("observaciones","Observaciones"),("cierre","Cierre")));
        },false));
    }
}
