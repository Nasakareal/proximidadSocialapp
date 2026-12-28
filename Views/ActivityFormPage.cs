using System.Text.Json;
using System.Globalization;
using System.Text;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class ActivityFormPage : InstitutionalPage
{
    private sealed record Field(VerticalStackLayout Layout, Border Border, Label Caption, Label Error);
    private static readonly Color Red = Color.FromArgb("#B91C1C");
    private static readonly Color FieldBackground = Color.FromArgb("#F8FAFC");
    private readonly bool _completing;
    private bool NeedsLocation => _old is null || _completing;
    private readonly Dictionary<string, Field> _fields = new();
    private readonly List<Field> _fieldOrder = new();
    private ActivityRow? _old;
    private readonly LocalActivityDraft? _draft;
    private bool _draftFrozen, _hasDraftContent;
    private LocalActivityDraft? _nextSnapshot;
    private Task _draftWrites = Task.CompletedTask;
    private string _lastField = "";
    private readonly List<string> _localPhotos = [];
    private readonly VerticalStackLayout _photoRows = new() { Spacing = 6 };
    protected override bool AllowOfflineCapture => _old is null && !_completing;

    private ActivityPageResult? _config;
    private readonly Picker _sector = new(), _type = new();
    private readonly Entry _municipality = new() { Placeholder = "Escribe para buscar un municipio" };
    private readonly VerticalStackLayout _matches = new() { Spacing = 0, IsVisible = false };
    private readonly Entry _street = new(), _number = new() { Placeholder = "Número o S/N" }, _neighborhood = new(), _liaison = new(), _operationalCell = new(), _officialUnit = new();
    private readonly Entry _attendees = new() { Keyboard = Keyboard.Numeric, Placeholder = "Cantidad de asistentes" }, _children = new() { Keyboard = Keyboard.Numeric, Placeholder = "Opcional" }, _students = new() { Keyboard = Keyboard.Numeric, Placeholder = "Opcional" };
    private readonly Entry _latitude = new(), _longitude = new(), _locationReason = new(), _locationReasonForGps = new(), _date = new() { Placeholder = "AAAA-MM-DDTHH:mm" }, _dateReason = new();
    private readonly Editor _description = new(), _notes = new(), _agreements = new(), _contact = new();
    private readonly Label _gps = Ui.Text("Ubicación no capturada", 13, false, Ui.Muted);
    private readonly Label _summary = Ui.Text("", 13, true, Red);
    private readonly Switch _manual = new(), _manualDate = new();
    private readonly VerticalStackLayout _manualFields = new() { Spacing = 12 }, _dateFields = new() { Spacing = 12 }, _form = new() { Spacing = 14 };
    private readonly Button _gpsButton;
    private string _source = "";
    private bool _loaded, _choosingMunicipality;
    private double? _lat, _lon, _accuracy;
    private Field? _gpsReasonField;

    public ActivityFormPage(MobileProfile p, ActivityRow? old = null, bool completing = false, LocalActivityDraft? draft = null) : base(p, completing ? "Registrar realización" : old is null ? "Registrar actividad" : "Editar actividad")
    {
        _old = old;
        _completing = completing;
        _draft = old is null && !completing ? draft ?? new LocalActivityDraft() : null;
        if (_draft?.Pending is not null || _draft?.ConfirmedId is not null) throw new InvalidOperationException("Este envío ya no es un borrador editable.");
        Body.Children.Add(Ui.Button("Volver", async () => { if (!Busy) await Navigation.PopAsync(); }, false));
        _summary.IsVisible = false;
        Body.Children.Add(_summary);
        Body.Children.Add(Ui.Card(_form));
        _form.IsVisible = false;
        _sector.Title = "Selecciona un sector";
        _type.Title = "Selecciona un tipo";
        _sector.ItemDisplayBinding = new Binding(nameof(CatalogOption.Name));
        _type.ItemDisplayBinding = new Binding(nameof(CatalogOption.Name));

        Heading("01 · Ubicación", "Obtén las coordenadas para completar el domicilio.");
        _gpsButton = Ui.Button("Obtener ubicación GPS", async () => await GetGps());
        AddField(_form, "location_source", "Coordenadas GPS", Ui.Stack(_gps, _gpsButton), NeedsLocation);
        var manualToggle = Ui.Stack(Ui.Text("Capturar coordenadas manualmente", 13, true), _manual);
        manualToggle.IsVisible = false;
        _form.Children.Add(manualToggle);
        AddField(_manualFields, "latitude", "Latitud", _latitude, true);
        AddField(_manualFields, "longitude", "Longitud", _longitude, true);
        AddField(_manualFields, "manual_location_reason", "Motivo de ubicación manual", _locationReason, true);
        _manualFields.IsVisible = false;
        _form.Children.Add(_manualFields);
        _gpsReasonField = AddField(_form, "gps_location_reason", "Motivo de corrección GPS", _locationReasonForGps, true);
        _gpsReasonField.Layout.IsVisible = false;

        var municipalityInput = Ui.Stack(_municipality, _matches);
        municipalityInput.Spacing = 3;
        AddField(_form, "municipality", "Municipio", municipalityInput, true);
        _municipality.TextColor = Ui.Ink;
        _municipality.BackgroundColor = Colors.Transparent;
        _municipality.TextChanged += (_, _) =>
        {
            ClearError("municipality");
            if (!_choosingMunicipality) ShowMunicipalities();
        };
        _municipality.Focused += (_, _) => ShowMunicipalities();
        _municipality.Completed += (_, _) => { var match = Municipality(); if (match is not null) SelectMunicipality(match); };
        AddField(_form, "street", "Calle", _street, true);
        AddField(_form, "street_number", "Número exterior", _number, true);
        var noNumber = Ui.Button("Sin número (S/N)", () => _number.Text = "S/N", false);
        _form.Children.Add(noNumber);
        AddField(_form, "neighborhood", "Colonia o localidad", _neighborhood, true);

        Heading("02 · Datos de la actividad", "Los campos con asterisco son obligatorios.");
        AddField(_form, "sector_id", "Sector", _sector, true);
        AddField(_form, "activity_type_id", "Tipo de actividad", _type, true);
        _form.Children.Add(Ui.Text("Estado de registro: Realizada", 13, true, Ui.StatusColor("realizada")));
        var dateToggle = Ui.Stack(Ui.Text("Capturar fecha manual", 13, true), _manualDate);
        dateToggle.IsVisible = false;
        _form.Children.Add(dateToggle);
        AddField(_dateFields, "activity_at", "Fecha y hora local", _date, true);
        AddField(_dateFields, "date_override_reason", "Motivo de fecha manual", _dateReason, true);
        _dateFields.IsVisible = false;
        _form.Children.Add(_dateFields);
        AddField(_form, "liaison", "Enlace o responsable", _liaison);
        AddField(_form, "operational_cell", "Célula / adscripción", _operationalCell);
        AddField(_form, "official_unit", "Unidad oficial y placas", _officialUnit);
        AddField(_form, "description", "Descripción", _description, true);

        Heading("03 · Asistencia y seguimiento", "Deja en blanco las cantidades opcionales si no se registraron.");
        AddField(_form, "attendees", "Total de asistentes", _attendees, true);
        AddField(_form, "children", "Niñas y niños", _children);
        AddField(_form, "students", "Estudiantes", _students);
        AddField(_form, "attendance_notes", "Observaciones de asistencia", _notes);
        AddField(_form, "agreements", "Acuerdos", _agreements);
        AddField(_form, "contact", "Contacto", _contact).Layout.IsVisible = false;
        if (_draft is not null)
        {
            Heading("04 · Evidencias", "Las fotografías se guardan localmente y se envían después de obtener el folio.");
            _form.Children.Add(_photoRows);
            _form.Children.Add(Ui.Button("Agregar fotografía", async () => await AddLocalPhoto(), false));
        }
        _form.Children.Add(Ui.Button(_draft is null ? "Guardar actividad" : "Enviar actividad", async () => await Save()));

        _manual.Toggled += (_, e) =>
        {
            _manualFields.IsVisible = e.Value;
            if (e.Value)
            {
                _source = "manual";
                _gps.Text = "Captura las coordenadas manualmente.";
            }
            else if (_source == "manual")
            {
                _source = "";
                _gps.Text = NeedsLocation ? "Obtén la ubicación GPS." : "Se conservará la ubicación registrada.";
            }
            ClearLocationErrors();
            UpdateGpsReason();
        };
        _manualDate.Toggled += (_, e) =>
        {
            _dateFields.IsVisible = e.Value;
            ClearError("activity_at");
            ClearError("date_override_reason");
        };
        _manualToggle = manualToggle;
        _dateToggle = dateToggle;
        if (_draft is not null)
        {
            Body.Children.Insert(1, Ui.Text("Autoguardado local · Puedes continuar sin Internet", 12, true, Ui.Violet));
            foreach (var (key, input) in DraftInputs())
            {
                input.TextChanged += (_, _) => QueueDraft();
                input.Focused += (_, _) => { _lastField = key; QueueDraft(); };
            }
            _sector.SelectedIndexChanged += (_, _) => { _lastField = "sector_id"; QueueDraft(); };
            _type.SelectedIndexChanged += (_, _) => { _lastField = "activity_type_id"; QueueDraft(); };
            _manual.Toggled += (_, _) => QueueDraft();
            _manualDate.Toggled += (_, _) => QueueDraft();
        }
    }

    internal static async Task OpenNewAsync(Page page, MobileProfile profile)
    {
        var draft = (await LocalActivities.ListAsync(profile))
            .Where(row => row.Pending is null && row.ConfirmedId is null && LocalActivities.HasCapture(row))
            .MaxBy(row => row.UpdatedAt);
        if (draft is not null)
        {
            const string create = "Crear nueva";
            const string resume = "Continuar borrador";
            var choice = await page.DisplayActionSheetAsync("Registrar actividad", "Cancelar", null, create, resume);
            if (choice == create) draft = null;
            else if (choice != resume) return;
        }
        await page.Navigation.PushAsync(new ActivityFormPage(profile, draft: draft));
    }

    private Dictionary<string, InputView> DraftInputs() => new()
    {
        ["municipality"] = _municipality, ["street"] = _street, ["street_number"] = _number, ["neighborhood"] = _neighborhood,
        ["liaison"] = _liaison, ["operational_cell"] = _operationalCell, ["official_unit"] = _officialUnit, ["attendees"] = _attendees, ["children"] = _children, ["students"] = _students,
        ["latitude"] = _latitude, ["longitude"] = _longitude, ["manual_location_reason"] = _locationReason,
        ["gps_location_reason"] = _locationReasonForGps, ["activity_at"] = _date, ["date_override_reason"] = _dateReason,
        ["description"] = _description, ["attendance_notes"] = _notes, ["agreements"] = _agreements, ["contact"] = _contact
    };

    private LocalActivityDraft Snapshot()
    {
        return new LocalActivityDraft
        {
            Uuid = _draft!.Uuid, CapturedAt = _draft.CapturedAt, UpdatedAt = DateTimeOffset.UtcNow,
            SectorId = (_sector.SelectedItem as CatalogOption)?.Id ?? 0, TypeId = (_type.SelectedItem as CatalogOption)?.Id ?? 0,
            Text = DraftInputs().ToDictionary(x => x.Key, x => x.Value.Text ?? ""),
            Manual = _manual.IsToggled, ManualDate = _manualDate.IsToggled, Source = _source,
            Latitude = _lat, Longitude = _lon, Accuracy = _accuracy, LastField = _lastField, PhotoUuids = _localPhotos.ToList()
        };
    }

    private void QueueDraft()
    {
        if (_draft is null || !_loaded || _draftFrozen) return;
        var snapshot = Snapshot();
        if (!_hasDraftContent && !LocalActivities.HasCapture(snapshot)) return;
        _hasDraftContent = true;
        _nextSnapshot = snapshot;
        if (_draftWrites.IsCompleted) _draftWrites = WriteDraftsAsync();
    }

    private async Task WriteDraftsAsync()
    {
        while (_nextSnapshot is { } snapshot)
        {
            _nextSnapshot = null;
            try { await LocalActivities.PutAsync(Profile, snapshot); }
            catch (Exception e) { Status("No se pudo guardar el borrador local: " + ApiService.ErrorMessage(e)); }
        }
    }

    private void RestoreDraft(List<CatalogOption> sectors, List<CatalogOption> types)
    {
        if (_draft is null) return;
        _sector.SelectedItem = sectors.FirstOrDefault(x => x.Id == _draft.SectorId);
        _type.SelectedItem = types.FirstOrDefault(x => x.Id == _draft.TypeId);
        foreach (var (key, input) in DraftInputs()) if (_draft.Text.TryGetValue(key, out var value)) input.Text = value;
        _manual.IsToggled = _draft.Manual && _config?.ManualLocation == true;
        _manualDate.IsToggled = _draft.ManualDate && _config?.ManualDate == true;
        _source = _draft.Source == "manual" && !_manual.IsToggled ? "" : _draft.Source;
        _lat = _draft.Latitude; _lon = _draft.Longitude; _accuracy = _draft.Accuracy;
        if (_source == "gps" && _lat is not null && _lon is not null) _gps.Text = FormattableString.Invariant($"GPS {_lat:F6}, {_lon:F6} · precisión {_accuracy:F0} m");
        _hasDraftContent = LocalActivities.HasCapture(_draft);
        _lastField = _draft.LastField;
        _localPhotos.Clear(); _localPhotos.AddRange(_draft.PhotoUuids);
        RenderLocalPhotos();
        _matches.IsVisible = false;
    }

    private void RenderLocalPhotos()
    {
        _photoRows.Children.Clear();
        for (var index = 0; index < _localPhotos.Count; index++)
        {
            var photo = _localPhotos[index];
            _photoRows.Children.Add(Ui.Button($"Quitar fotografía {index + 1}", async () =>
            {
                if (Busy || !await DisplayAlertAsync("Evidencia", "¿Quitar esta fotografía local?", "Quitar", "Cancelar")) return;
                _localPhotos.Remove(photo); RenderLocalPhotos(); QueueDraft(); await _draftWrites;
                var saved = (await LocalActivities.ListAsync(Profile)).FirstOrDefault(x => x.Uuid == _draft!.Uuid);
                if (saved is not null && !saved.PhotoUuids.Contains(photo)) LocalEvidence.Delete(Profile, photo);
            }, false));
        }
    }

    private Task AddLocalPhoto() => RunAsync(async () =>
    {
        if (_draft is null || _draftFrozen) return;
        if (_localPhotos.Count >= 10) throw new InvalidOperationException("Puedes guardar hasta 10 fotografías en cada borrador.");
        var choice = await DisplayActionSheetAsync("Agregar evidencia", "Cancelar", null, "Tomar fotografía", "Seleccionar fotografía");
        if (choice != "Tomar fotografía" && choice != "Seleccionar fotografía") return;
        var bytes = await LocalEvidence.CaptureAsync(choice == "Tomar fotografía"); if (bytes is null) return;
        var photo = await LocalEvidence.StoreAsync(Profile, bytes); _localPhotos.Add(photo); RenderLocalPhotos(); QueueDraft(); await _draftWrites;
    });

    protected override void OnDisappearing()
    {
        QueueDraft();
        base.OnDisappearing();
    }

    private readonly View _manualToggle, _dateToggle;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_loaded) await RunAsync(Initialize);
        else if (_draft is null) await RunAsync(VerifyActivityAccess); else await RunAsync(() => Task.CompletedTask);
    }

    private void Heading(string title, string description)
    {
        _form.Children.Add(Ui.Text(title, 17, true, Ui.Violet));
        _form.Children.Add(Ui.Text(description, 12, false, Ui.Muted));
    }

    private Field AddField(VerticalStackLayout parent, string key, string label, View view, bool required = false)
    {
        var caption = Ui.Text(label + (required ? " *" : ""), 13, true, Ui.Ink);
        var error = Ui.Text("", 12, false, Red);
        error.IsVisible = false;
        if (view is InputView input)
        {
            input.TextColor = Ui.Ink;
            input.BackgroundColor = Colors.Transparent;
            input.TextChanged += (_, _) => ClearError(key);
        }
        if (view is Picker picker)
        {
            picker.TextColor = Ui.Ink;
            picker.BackgroundColor = Colors.Transparent;
            picker.SelectedIndexChanged += (_, _) => ClearError(key);
        }
        if (view is Editor editor) editor.MinimumHeightRequest = 96;
        var border = new Border
        {
            BackgroundColor = FieldBackground,
            Stroke = new SolidColorBrush(Ui.Line),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 9 },
            Padding = new Thickness(10, 5),
            Content = view
        };
        var layout = Ui.Stack(caption, border, error);
        layout.Spacing = 5;
        var field = new Field(layout, border, caption, error);
        _fields.Add(key, field);
        _fieldOrder.Add(field);
        parent.Children.Add(layout);
        return field;
    }

    private void SetError(string key, string message)
    {
        if (!_fields.TryGetValue(key, out var field)) return;
        field.Border.Stroke = new SolidColorBrush(Red);
        field.Border.StrokeThickness = 2;
        field.Border.BackgroundColor = Color.FromArgb("#FEF2F2");
        field.Caption.TextColor = Red;
        field.Error.Text = message;
        field.Error.IsVisible = true;
    }

    private void ClearError(string key)
    {
        if (!_fields.TryGetValue(key, out var field)) return;
        field.Border.Stroke = new SolidColorBrush(Ui.Line);
        field.Border.StrokeThickness = 1;
        field.Border.BackgroundColor = FieldBackground;
        field.Caption.TextColor = Ui.Ink;
        field.Error.Text = "";
        field.Error.IsVisible = false;
        if (!_fieldOrder.Any(f => f.Error.IsVisible)) _summary.IsVisible = false;
    }

    private void ClearLocationErrors()
    {
        foreach (var key in new[] { "location_source", "latitude", "longitude", "manual_location_reason", "gps_location_reason" }) ClearError(key);
    }

    private static bool VisibleField(Field field)
    {
        for (Element? element = field.Layout; element is not null; element = element.Parent)
            if (element is VisualElement view && !view.IsVisible) return false;
        return true;
    }

    private async Task ShowErrorsAsync()
    {
        var first = _fieldOrder.FirstOrDefault(f => f.Error.IsVisible && VisibleField(f));
        if (first is null) return;
        _summary.Text = "Revisa los campos marcados en rojo.";
        _summary.IsVisible = true;
        _matches.IsVisible = false;
        _municipality.Unfocus();
        foreach (var field in _fieldOrder)
            if (field.Border.Content is InputView input && input.IsFocused) input.Unfocus();
        if (Root.Children.OfType<ScrollView>().FirstOrDefault() is { } scroll)
        {
            await Task.Delay(80);
            await scroll.ScrollToAsync(first.Layout, ScrollToPosition.Start, true);
        }
    }

    private static bool Matches(string text, string query) => CultureInfo.GetCultureInfo("es-MX").CompareInfo.IndexOf(text, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    private string? Municipality()
    {
        var text = T(_municipality);
        if (text.Length == 0) return null;
        return _config?.Municipalities.FirstOrDefault(m => CultureInfo.GetCultureInfo("es-MX").CompareInfo.Compare(m, text, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);
    }

    private void ShowMunicipalities()
    {
        if (_config is null || _choosingMunicipality) return;
        var text = T(_municipality);
        var matches = _config.Municipalities.Where(m => Matches(m, text)).OrderBy(m => m, StringComparer.Create(CultureInfo.GetCultureInfo("es-MX"), true)).ToList();
        _matches.Children.Clear();
        foreach (var municipality in matches.Take(8))
        {
            var option = Ui.Button(municipality, () => SelectMunicipality(municipality), false);
            option.BackgroundColor = Colors.White;
            option.TextColor = Ui.Ink;
            option.BorderWidth = 0;
            _matches.Children.Add(option);
            _matches.Children.Add(new BoxView { Color = Ui.Line, HeightRequest = 1 });
        }
        if (matches.Count > 8) _matches.Children.Add(Ui.Text($"{matches.Count} coincidencias. Sigue escribiendo para filtrar.", 12, false, Ui.Muted));
        if (matches.Count == 0) _matches.Children.Add(Ui.Text("No se encontraron municipios.", 12, false, Ui.Muted));
        _matches.Children.Add(Ui.Button("Cerrar sugerencias", () => _matches.IsVisible = false, false));
        _matches.IsVisible = true;
    }

    private void SelectMunicipality(string value)
    {
        _choosingMunicipality = true;
        try { _municipality.Text = value; _matches.IsVisible = false; _municipality.Unfocus(); ClearError("municipality"); }
        finally { _choosingMunicipality = false; }
    }

    private void UpdateGpsReason()
    {
        if (_gpsReasonField is not null) _gpsReasonField.Layout.IsVisible = !NeedsLocation && _source == "gps" && !_manual.IsToggled;
    }

    private async Task VerifyActivityAccess()
    {
        if (_old is null)
        {
            if (!Ui.Has(Profile,"actividades.crear") || !Ui.CanView(Profile)) throw new ApiForbiddenException();
            var config = await LocalActivities.ConfigAsync(Profile, true);
            if (!config.CanCreate) throw new ApiForbiddenException();
        }
        else if (_completing)
        {
            var data=await ApiService.Shared.GetModuleAsync("activities/agenda");
            var row=ModulePage.Rows(data,"activities").FirstOrDefault(r=>ModuleDetails.Id(r)==_old.Id);
            if (!Ui.Has(Profile,"agenda.realizar") || !ModuleDetails.Flag(row,"can_complete") || !InstitutionalActivityState.IsPending(ModulePage.Value(row,"status"))) throw new ApiForbiddenException();
            if(!_loaded)_old=row.Deserialize(MobileJson.Default.ActivityRow)??throw new ApiForbiddenException();
        }
        else
        {
            var current=(await ApiService.Shared.ActivityAsync(_old.Id)).Activity;
            if(!Ui.CanEditRow(Profile,current))throw new ApiForbiddenException();
            if(!_loaded)_old=current;
        }
    }

    private async Task Initialize()
    {
        if (_old is not null) await VerifyActivityAccess();
        _config = await LocalActivities.ConfigAsync(Profile, _old is null);
        if (_old is null && !_config.CanCreate) throw new InvalidOperationException("No tienes permiso para registrar actividades.");
        if (_completing && (_old is null || !_old.CanComplete || !InstitutionalActivityState.IsPending(_old.Status))) throw new InvalidOperationException("La actividad ya no está pendiente o no tienes permiso para registrar su realización.");
        if (!_completing && _old is not null && (!_old.CanEdit || !InstitutionalActivityState.IsCompleted(_old.Status))) throw new InvalidOperationException("No puedes editar esta actividad desde el listado de realizadas.");
        var sectors = _config.Sectors.Where(x => x.IsActive || x.Id == _old?.SectorId).ToList();
        var types = _config.Types.Where(x => x.IsActive || x.Id == _old?.TypeId).ToList();
        _sector.ItemsSource = sectors;
        _type.ItemsSource = types;
        if (_old is { } a)
        {
            _sector.SelectedItem = sectors.FirstOrDefault(x => x.Id == a.SectorId);
            _type.SelectedItem = types.FirstOrDefault(x => x.Id == a.TypeId);
            SelectMunicipality(a.Municipality);
            _street.Text = a.Street; _number.Text = a.StreetNumber; _neighborhood.Text = a.Neighborhood;
            _liaison.Text = a.Liaison; _operationalCell.Text = a.OperationalCell; _officialUnit.Text = a.OfficialUnit; _description.Text = a.Description;
            _attendees.Text = a.Attendees?.ToString(CultureInfo.InvariantCulture);
            _children.Text = a.Children?.ToString(CultureInfo.InvariantCulture);
            _students.Text = a.Students?.ToString(CultureInfo.InvariantCulture);
            _notes.Text = a.AttendanceNotes; _agreements.Text = a.Agreements; _contact.Text = a.Contact;
            _gps.Text = _completing ? "Obtén la ubicación de la realización." : a.Latitude is null ? "Sin ubicación registrada" : $"Ubicación registrada: {a.Latitude:F6}, {a.Longitude:F6}";
            _latitude.Text = a.Latitude?.ToString(CultureInfo.InvariantCulture);
            _longitude.Text = a.Longitude?.ToString(CultureInfo.InvariantCulture);
        }
        RestoreDraft(sectors, types);
        _fields["contact"].Layout.IsVisible = _config.ViewContact;
        _gpsButton.IsVisible = NeedsLocation || _config.ManualLocation;
        _manualToggle.IsVisible = _config.ManualLocation;
        _dateToggle.IsVisible = _config.ManualDate;
        _form.IsVisible = true;
        _loaded = true;
        QueueDraft();
        if (_draft is not null && _fields.TryGetValue(_lastField, out var last) && Root.Children.OfType<ScrollView>().FirstOrDefault() is { } scroll)
        {
            await Task.Delay(80);
            await scroll.ScrollToAsync(last.Layout, ScrollToPosition.Start, false);
        }
        if (ApiService.Offline && _draft is not null) Status("Sin Internet. Completa los campos y guarda en pendientes.");
    }

    private Task GetGps() => RunAsync(async () =>
    {
        if (!NeedsLocation && _config?.ManualLocation != true) return;
        var permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        if (permission != PermissionStatus.Granted) { SetError("location_source", "Autoriza el acceso a la ubicación del dispositivo."); await ShowErrorsAsync(); return; }
        _gpsButton.IsEnabled = false;
        _manual.IsEnabled = false;
        _gpsButton.Text = "Obteniendo ubicación…";
        try
        {
            var location = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(90)));
            if (location is null || !double.IsFinite(location.Latitude) || Math.Abs(location.Latitude) > 90
                || !double.IsFinite(location.Longitude) || Math.Abs(location.Longitude) > 180 || location.Accuracy is not double precision || !double.IsFinite(precision) || precision < 0)
            { SetError("location_source", "No se obtuvo una ubicación válida. Intenta nuevamente."); await ShowErrorsAsync(); return; }
            _manual.IsToggled = false;
            _source = "gps"; _lat = location.Latitude; _lon = location.Longitude; _accuracy = precision;
            _latitude.Text = location.Latitude.ToString(CultureInfo.InvariantCulture);
            _longitude.Text = location.Longitude.ToString(CultureInfo.InvariantCulture);
            _gps.Text = FormattableString.Invariant($"GPS {location.Latitude:F6}, {location.Longitude:F6} · precisión {precision:F0} m");
            _gps.TextColor = Color.FromArgb("#167D63");
            ClearLocationErrors(); UpdateGpsReason();
            QueueDraft();
            if (!ApiService.Offline && _config?.ReverseGeocoding == true)
            {
                var street = _street.Text; var number = _number.Text; var neighborhood = _neighborhood.Text; var municipality = _municipality.Text;
                try
                {
                    var address = await ApiService.Shared.GeocodeAsync(location.Latitude, location.Longitude);
                    if (!string.IsNullOrWhiteSpace(address.Street) && _street.Text == street) _street.Text = address.Street;
                    if (!string.IsNullOrWhiteSpace(address.StreetNumber) && _number.Text == number) _number.Text = address.StreetNumber;
                    if (!string.IsNullOrWhiteSpace(address.Neighborhood) && _neighborhood.Text == neighborhood) _neighborhood.Text = address.Neighborhood;
                    if (_config.Municipalities.Contains(address.Municipality) && _municipality.Text == municipality) SelectMunicipality(address.Municipality);
                    _gps.Text += "\nRevisa el domicilio sugerido. © OpenStreetMap contributors.";
                }
                catch (SessionExpiredException) { throw; }
                catch { _gps.Text += "\nCompleta el domicilio manualmente."; }
            }
        }
        catch (SessionExpiredException) { throw; }
        catch { SetError("location_source", "No se pudo obtener la ubicación. Revisa el GPS y vuelve a intentar."); await ShowErrorsAsync(); }
        finally { _gpsButton.Text = "Obtener ubicación GPS"; _gpsButton.IsEnabled = true; _manual.IsEnabled = true; QueueDraft(); }
    });

    private static string T(InputView v) => v.Text?.Trim() ?? "";

    private static int RuneCount(string text)
    {
        var count = 0;
        foreach (var rune in text.EnumerateRunes()) count++;
        return count;
    }

    private void ValidateText(string key, InputView input, int max, bool required = false)
    {
        var text = T(input);
        if (required && text.Length == 0) SetError(key, "Este campo es obligatorio.");
        else if (RuneCount(text) > max) SetError(key, $"Máximo {max} caracteres.");
    }

    private long? ValidateCount(string key, Entry input, bool required = false)
    {
        var text = T(input);
        if (text.Length == 0 && !required) return null;
        if (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < (required ? 1 : 0) || n > uint.MaxValue)
        {
            SetError(key, required ? "Registra al menos un asistente (número entero)." : "Escribe un número entero no negativo o deja vacío.");
            return null;
        }
        return n;
    }

    private static bool Coordinate(Entry entry, double limit, out double value) => double.TryParse(T(entry).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && Math.Abs(value) <= limit;

    private Task Save() => RunAsync(async () =>
    {
        if (_draft is null) await VerifyActivityAccess();
        else if (!Ui.Has(Profile, "actividades.crear") || !Ui.CanView(Profile)) throw new ApiForbiddenException();
        foreach (var key in _fields.Keys) ClearError(key);
        var sector = _sector.SelectedItem as CatalogOption;
        var type = _type.SelectedItem as CatalogOption;
        var municipality = Municipality();
        if (sector is null) SetError("sector_id", "Selecciona un sector.");
        if (type is null) SetError("activity_type_id", "Selecciona un tipo de actividad.");
        if (municipality is null) SetError("municipality", "Selecciona un municipio de la lista.");
        ValidateText("street", _street, 180, true);
        ValidateText("street_number", _number, 40, true);
        if (T(_number).Length == 0) SetError("street_number", "Captura el número exterior o pulsa Sin número (S/N).");
        ValidateText("neighborhood", _neighborhood, 180, true);
        ValidateText("liaison", _liaison, 255);
        ValidateText("operational_cell", _operationalCell, 180);
        ValidateText("official_unit", _officialUnit, 180);
        ValidateText("description", _description, 10000, true);
        ValidateText("attendance_notes", _notes, 10000);
        ValidateText("agreements", _agreements, 10000);
        if (_fields["contact"].Layout.IsVisible) ValidateText("contact", _contact, 4000);
        var attendees = ValidateCount("attendees", _attendees, true);
        var children = ValidateCount("children", _children);
        var students = ValidateCount("students", _students);
        var source = _source; var lat = _lat; var lon = _lon; var accuracy = _accuracy;
        var reason = "";
        if (_manual.IsToggled)
        {
            source = "manual"; accuracy = null;
            if (!Coordinate(_latitude, 90, out var a)) SetError("latitude", "Latitud válida entre -90 y 90."); else lat = a;
            if (!Coordinate(_longitude, 180, out var b)) SetError("longitude", "Longitud válida entre -180 y 180."); else lon = b;
            ValidateText("manual_location_reason", _locationReason, 500, true);
            reason = T(_locationReason);
        }
        else if (source == "gps")
        {
            if (lat is null || lon is null || !double.IsFinite(lat.Value) || !double.IsFinite(lon.Value) || Math.Abs(lat.Value) > 90 || Math.Abs(lon.Value) > 180 || accuracy is null || !double.IsFinite(accuracy.Value) || accuracy.Value < 0 || accuracy.Value > 99999999.99)
                SetError("location_source", "Obtén nuevamente la ubicación GPS.");
            if (!NeedsLocation) { ValidateText("gps_location_reason", _locationReasonForGps, 500, true); reason = T(_locationReasonForGps); }
        }
        else if (NeedsLocation) SetError("location_source", "Obtén la ubicación antes de guardar.");
        if (_manualDate.IsToggled)
        {
            if (!DateTime.TryParseExact(T(_date), "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) || parsed.Year < 1000 || parsed.Year > 9998) SetError("activity_at", "Escribe una fecha válida (AAAA-MM-DDTHH:mm).");
            ValidateText("date_override_reason", _dateReason, 500, true);
        }
        if (_fieldOrder.Any(f => f.Error.IsVisible)) { await ShowErrorsAsync(); return; }
        var form = new ActivityInput
        {
            SectorId = sector!.Id, TypeId = type!.Id, Municipality = municipality!, Status = "realizada",
            Street = T(_street), StreetNumber = T(_number), Neighborhood = T(_neighborhood), Liaison = T(_liaison), OperationalCell = T(_operationalCell), OfficialUnit = T(_officialUnit), Description = T(_description),
            Attendees = attendees, Children = children, Students = students, AttendanceNotes = T(_notes), Agreements = T(_agreements), Contact = T(_contact),
            Latitude = source == "" ? null : lat, Longitude = source == "" ? null : lon, LocationSource = source,
            LocationAccuracy = source == "gps" ? accuracy : null, LocationReason = reason,
            ActivityAt = _manualDate.IsToggled ? T(_date) : "", DateReason = _manualDate.IsToggled ? T(_dateReason) : ""
        };
        if (_draft is not null)
        {
            _draftFrozen = true;
            _form.IsEnabled = false;
            try
            {
                await _draftWrites;
                var pending = Snapshot();
                form.ClientUuid = pending.Uuid;
                form.CapturedAt = pending.CapturedAt;
                pending.Pending = form;
                await LocalActivities.PutAsync(Profile, pending);
                PendingSyncScheduler.Schedule();
            }
            catch { _draftFrozen = false; _form.IsEnabled = true; throw; }
            Status(ApiService.Offline ? "Guardada en pendientes. Se enviará al recuperar conexión." : "Guardada en el dispositivo. Sincronizando…");
            try { await LocalActivities.SyncAsync(Profile); } catch { }
            var rows = await LocalActivities.ListAsync(Profile);
            var saved = rows.FirstOrDefault(x => x.Uuid == _draft.Uuid);
            if (saved?.ConfirmedId is long id && saved.PhotoUuids.Count == 0 && Window?.Page is NavigationPage nav && nav.CurrentPage == this)
            {
                Navigation.InsertPageBefore(new ActivityDetailPage(Profile, id), this);
                await Navigation.PopAsync();
            }
            else if (Window?.Page is NavigationPage current && current.CurrentPage == this)
            {
                Navigation.InsertPageBefore(new OfflineActivitiesPage(Profile), this);
                await Navigation.PopAsync();
            }
            return;
        }
        ActivitySaved result;
        _form.IsEnabled = false;
        try { result = _completing ? await ApiService.Shared.CompleteActivityAsync(form, _old!.Id) : await ApiService.Shared.SaveActivityAsync(form, _old?.Id ?? 0); }
        catch (ApiValidationException e)
        {
            _form.IsEnabled = true;
            var unmatched = false;
            foreach (var (key, message) in e.Errors)
            {
                var mapped = key switch
                {
                    "location_override_reason" => _manual.IsToggled ? "manual_location_reason" : _source == "gps" && !NeedsLocation ? "gps_location_reason" : "location_source",
                    "location_accuracy_m" => "location_source",
                    "latitude" or "longitude" when !_manual.IsToggled => "location_source",
                    _ => key
                };
                if (_fields.TryGetValue(mapped, out var field) && VisibleField(field)) SetError(mapped, message);
                else unmatched = true;
            }
            if (_fieldOrder.Any(f => f.Error.IsVisible)) await ShowErrorsAsync();
            if (unmatched || e.Errors.Count == 0)
            {
                Status("El servidor rechazó algunos datos. Revisa el formulario.");
                if (!_fieldOrder.Any(f => f.Error.IsVisible) && Root.Children.OfType<ScrollView>().FirstOrDefault() is { } scroll) await scroll.ScrollToAsync(Notice, ScrollToPosition.Start, true);
            }
            return;
        }
        finally { _form.IsEnabled = true; }
        if (result.Id <= 0) throw new InvalidOperationException("No se confirmó el registro.");
        if (_old is null || _completing)
        {
            var page = new ActivityDetailPage(Profile, result.Id);
            Navigation.InsertPageBefore(page, this);
            await Navigation.PopAsync();
        }
        else await Navigation.PopAsync();
    });
}
