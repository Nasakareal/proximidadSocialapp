using System.Text.Json;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class ModulePage : InstitutionalPage
{
    public string Key { get; }

    private readonly string _endpoint;
    private readonly string _collection;
    private readonly int _pageSize;
    private readonly (string Key, string Label)[] _fields;

    private readonly VerticalStackLayout _items = new()
    {
        Spacing = 12
    };

    private readonly Label _summary = Ui.Text("", 13, true);
    private readonly Button _previous;
    private readonly Button _next;

    private int _page = 1;

    public ModulePage(
        MobileProfile profile,
        string key,
        string title,
        string endpoint,
        string collection,
        int pageSize,
        params (string Key, string Label)[] fields
    ) : base(profile, title)
    {
        Key = key;
        _endpoint = endpoint;
        _collection = collection;
        _pageSize = pageSize;
        _fields = fields;

        Body.Children.Add(_summary);

        Body.Children.Add(
            Ui.Button(
                "Actualizar",
                async () => await LoadAsync(_page),
                false
            )
        );

        Body.Children.Add(_items);

        _previous = Ui.Button(
            "Anterior",
            async () => await LoadAsync(_page - 1),
            false
        );

        _next = Ui.Button(
            "Siguiente",
            async () => await LoadAsync(_page + 1),
            false
        );

        _previous.IsEnabled = false;
        _next.IsEnabled = false;

        var pagination = new Grid
        {
            ColumnSpacing = 10,
            IsVisible = pageSize > 0,
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new() { Width = GridLength.Star },
                new() { Width = GridLength.Star }
            }
        };

        pagination.Add(_previous, 0, 0);
        pagination.Add(_next, 1, 0);

        Body.Children.Add(pagination);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync(_page);
    }

    internal static string Value(JsonElement item, string key)
    {
        if (item.ValueKind != JsonValueKind.Object ||
            !item.TryGetProperty(key, out var value))
            return "";

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.ToString(),
            JsonValueKind.True => "Sí",
            JsonValueKind.False => "No",
            _ => ""
        };
    }

    internal static JsonElement[] Rows(
        JsonElement root,
        string collection
    )
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(collection, out var rows))
            throw new InvalidOperationException(
                "La respuesta no contiene " + collection
            );

        if (rows.ValueKind == JsonValueKind.Null)
            return [];

        if (rows.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException(
                "Formato de registros inesperado."
            );

        return rows.EnumerateArray().ToArray();
    }

    private Page CatalogForm(string path,JsonElement row)
    {
        var id=ModuleDetails.Id(row);
        return new InstitutionalFormPage(Profile,id>0?"Editar catálogo":"Nuevo registro",id>0?$"{path}/{id}":path,id>0?HttpMethod.Put:HttpMethod.Post,row,new System.Text.Json.Nodes.JsonObject(),new("name","Nombre","text",true),new("is_active","Activo","bool"));
    }

    private Task LoadAsync(int requestedPage) => RunAsync(async () =>
    {
        SetCreateAction("Nuevo registro",null);
        _items.Children.Clear();
        _previous.IsEnabled=false;_next.IsEnabled=false;
        requestedPage = Math.Max(1, requestedPage);

        var endpoint = _endpoint;

        if (_pageSize > 0)
        {
            var separator = endpoint.Contains('?') ? "&" : "?";
            endpoint += $"{separator}page={requestedPage}";
        }

        if(!Ui.CanOpenModule(Profile,Key))throw new ApiForbiddenException();
        var data = await ApiService.Shared.GetModuleAsync(endpoint);
        var rows = Rows(data, _collection);

        _items.Children.Clear();
        var catalog = Key == "sectors" || Key == "types";
        var catalogPath = "settings/activity-catalogs/" + Key;
        SetCreateAction("Nuevo registro",catalog && Ui.Has(Profile,"catalogos_actividades.crear") && ModuleDetails.Flag(data,"canCreate") ? () => Navigation.PushAsync(CatalogForm(catalogPath,default)) : null);

        foreach (var row in rows)
        {
            var card = new VerticalStackLayout
            {
                Spacing = 7
            };

            foreach (var field in _fields)
            {
                var value = Value(row, field.Key);

                if (string.IsNullOrWhiteSpace(value))
                    continue;

                card.Children.Add(
                    Ui.Text(field.Label, 11, true, Ui.Muted)
                );

                card.Children.Add(
                    Ui.Text(value, 15, true)
                );
            }

            if (catalog && Ui.Has(Profile,"catalogos_actividades.editar") && ModuleDetails.Flag(data,"canEdit") && ModuleDetails.Id(row)>0)
                card.Children.Add(Ui.Button("Editar",async()=>{if(!Busy)await Navigation.PushAsync(CatalogForm(catalogPath,row));},false));
            var detail = ModuleDetails.Create(Profile, Key, row);
            if (detail is not null)
                card.Children.Add(Ui.Button("Consultar detalle", async () =>
                {
                    if (!Busy) await Navigation.PushAsync(detail());
                }, false));
            if (card.Children.Count > 0)
                _items.Children.Add(Ui.Card(card));
        }

        if (rows.Length > 0 && _items.Children.Count == 0)
            _items.Children.Add(Ui.Text("No se reconocieron los campos de la respuesta."));

        if (rows.Length == 0)
            _items.Children.Add(
                Ui.Text("No hay registros disponibles.")
            );

        _page = requestedPage;

        var hasCount = int.TryParse(
            Value(data, "count"),
            out var count
        );

        var pages = _pageSize > 0 && hasCount
            ? Math.Max(1, (int)Math.Ceiling((double)count / _pageSize))
            : 1;

        _summary.Text = _pageSize > 0
            ? $"Página {_page} · {rows.Length} registros mostrados"
            : $"{rows.Length} registros";

        _previous.IsEnabled = _pageSize > 0 && _page > 1;

        _next.IsEnabled = _pageSize > 0 &&
            (hasCount ? _page < pages : rows.Length == _pageSize);
    });
}