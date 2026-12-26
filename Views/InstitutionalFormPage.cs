using System.Text.Json;
using System.Text.Json.Nodes;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

internal sealed record InstitutionalField(string Key, string Label, string Kind = "text", bool Required = false, (string Value, string Label)[]? Options = null);

internal sealed class InstitutionalFormPage : InstitutionalPage
{
    private readonly List<(InstitutionalField Field, Func<JsonNode?> Read)> _fields = new();
    private readonly JsonObject _fixed;
    private readonly string _path;
    private readonly HttpMethod _method;
    protected override async void OnAppearing() { base.OnAppearing(); await RunAsync(VerifyFormAccess); }
    private async Task VerifyFormAccess()
    {
        var creating=_method==HttpMethod.Post;
        if(_path.StartsWith("activities/agenda",StringComparison.Ordinal))
        {
            if(!Ui.CanView(Profile)||!Ui.Has(Profile,"agenda.ver")||!Ui.Has(Profile,creating?"agenda.programar":"agenda.editar"))throw new ApiForbiddenException();
            var data=await ApiService.Shared.GetModuleAsync("activities/agenda");
            if(creating)
            {
                if(!ModuleDetails.Flag(data,"canCreateActivities"))throw new ApiForbiddenException();
            }
            else
            {
                if(!long.TryParse(_path.Split('/').Last(),out var id))throw new ApiForbiddenException();
                var row=ModulePage.Rows(data,"activities").FirstOrDefault(r=>ModuleDetails.Id(r)==id);
                if(!ModuleDetails.Flag(row,"can_edit")||InstitutionalActivityState.IsCompleted(ModulePage.Value(row,"status")))throw new ApiForbiddenException();
            }
        }
        else if(_path.StartsWith("activities/goals",StringComparison.Ordinal))
        {
            if(!Ui.Has(Profile,"metas_poa.ver")||!Ui.Has(Profile,creating?"metas_poa.crear":"metas_poa.editar"))throw new ApiForbiddenException();
        }
        else if(_path.StartsWith("settings/activity-catalogs/",StringComparison.Ordinal))
        {
            if(!Ui.CanOpenModule(Profile,"sectors")||!Ui.Has(Profile,creating?"catalogos_actividades.crear":"catalogos_actividades.editar"))throw new ApiForbiddenException();
        }
        else throw new ApiForbiddenException();
    }
    public InstitutionalFormPage(MobileProfile profile, string title, string path, HttpMethod method, JsonElement initial, JsonObject fixedValues, params InstitutionalField[] fields) : base(profile,title)
    {
        _fixed = fixedValues;
        _path=path;_method=method;
        var card = Ui.Stack();
        foreach (var field in fields)
        {
            var value = ModulePage.Value(initial,field.Key);
            card.Children.Add(Ui.Text(field.Label + (field.Required ? " *" : ""),13,true));
            if (field.Options is { } choices)
            {
                var picker = new Picker { Title = "Seleccionar" };
                foreach (var option in choices) picker.Items.Add(option.Label);
                picker.SelectedIndex = Array.FindIndex(choices, item => item.Value == value);
                card.Children.Add(picker);
                _fields.Add((field, () =>
                {
                    if (picker.SelectedIndex < 0)
                    {
                        if (field.Required) throw new InvalidOperationException("Selecciona " + field.Label);
                        return field.Kind == "number" ? JsonValue.Create(0) : JsonValue.Create("");
                    }
                    var selected = choices[picker.SelectedIndex].Value;
                    return field.Kind == "number" ? JsonValue.Create(long.Parse(selected)) : JsonValue.Create(selected);
                }));
            }
            else if (field.Kind == "bool")
            {
                var toggle = new Switch { IsToggled = value == "Sí" || initial.ValueKind == JsonValueKind.Undefined };
                card.Children.Add(toggle);
                _fields.Add((field, () => JsonValue.Create(toggle.IsToggled)));
            }
            else
            {
                var entry = new Entry { Text = value, Keyboard = field.Kind == "number" ? Keyboard.Numeric : Keyboard.Default };
                card.Children.Add(entry);
                _fields.Add((field, () =>
                {
                    var text = entry.Text?.Trim() ?? "";
                    if (field.Required && text.Length == 0) throw new InvalidOperationException("Completa " + field.Label);
                    if (field.Kind != "number") return JsonValue.Create(text);
                    if (text.Length == 0 && !field.Required) return JsonValue.Create(0);
                    if (!long.TryParse(text,out var number) || number < 0) throw new InvalidOperationException("Valor inválido: " + field.Label);
                    return JsonValue.Create(number);
                }));
            }
        }
        Body.Children.Add(Ui.Card(card));
        Body.Children.Add(Ui.Button("Guardar", async () => await RunAsync(async () =>
        {
            await VerifyFormAccess();
            var payload = (JsonObject)_fixed.DeepClone();
            foreach (var field in _fields) payload[field.Field.Key] = field.Read();
            await ApiService.Shared.ModuleRequestAsync(method,path,payload);
            await Navigation.PopAsync();
        })));
        Body.Children.Add(Ui.Button("Cancelar",async () => { if (!Busy) await Navigation.PopAsync(); },false));
    }
}
