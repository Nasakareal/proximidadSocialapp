using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;
using System.Text.Json;

namespace ProximidadSocialApp.Views;

public sealed class StatisticsPage : InstitutionalPage
{
    private readonly VerticalStackLayout _results = new()
    {
        Spacing = 12
    };

    private readonly DatePicker _from = new()
    {
        Date = new DateTime(DateTime.Today.Year, 1, 1)
    };

    private readonly DatePicker _to = new()
    {
        Date = DateTime.Today
    };

    public StatisticsPage(MobileProfile profile)
        : base(profile, "Estadísticas de actividades")
    {
        Body.Children.Add(
            Ui.Card(
                Ui.Stack(
                    Ui.Text("Periodo de consulta", 17, true),
                    Ui.Text("Desde"),
                    _from,
                    Ui.Text("Hasta"),
                    _to,
                    Ui.Button("Consultar", async () => await LoadAsync())
                )
            )
        );

        Body.Children.Add(_results);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private static long Number(JsonElement row, string key)
    {
        return row.TryGetProperty(key, out var value) &&
            value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt64(out var number)
            ? number
            : 0;
    }

    private Task LoadAsync() => RunAsync(async () =>
    {
        if(!Ui.CanView(Profile)||!Ui.Has(Profile,"actividades.estadisticas_ver"))throw new ApiForbiddenException();
        var from = ((DateTime?)_from.Date) ?? DateTime.Today;
        var to = ((DateTime?)_to.Date) ?? DateTime.Today;

        if (from > to)
            throw new InvalidOperationException(
                "El periodo seleccionado no es válido."
            );

        _results.Children.Clear();
        var data = await ApiService.Shared.GetModuleAsync(
            "activities/statistics"
        );

        var allRows = ModulePage.Rows(data, "rows");
        foreach (var row in allRows) InstitutionalActivityState.RequireCompleted("activities/statistics", ModulePage.Value(row, "status"));
        var rows = allRows
            .Where(row =>
                DateTime.TryParse(
                    ModulePage.Value(row, "day"),
                    out var date
                ) &&
                date.Date >= from.Date &&
                date.Date <= to.Date
            )
            .ToArray();

        var completed = rows;

        _results.Children.Clear();

        AddMetric("Actividades realizadas", completed.Length);

        AddMetric(
            "Asistencias registradas",
            completed.Sum(r => Number(r, "attendees"))
        );

        AddMetric(
            "Niños registrados",
            completed.Sum(r => Number(r, "children"))
        );

        AddMetric(
            "Alumnos registrados",
            completed.Sum(r => Number(r, "students"))
        );

        var municipalities = completed
            .GroupBy(r => ModulePage.Value(r, "municipality"))
            .Where(g => !string.IsNullOrWhiteSpace(g.Key))
            .OrderByDescending(g => g.Count())
            .ToArray();

        AddMetric("Municipios atendidos", municipalities.Length);

        var ranking = Ui.Stack(
            Ui.Text("Actividades realizadas por municipio", 17, true)
        );

        var maximum = municipalities.Length > 0
            ? municipalities.Max(g => g.Count())
            : 1;

        foreach (var group in municipalities)
        {
            ranking.Children.Add(
                Ui.Text($"{group.Key} · {group.Count():N0}", 14, true)
            );

            ranking.Children.Add(new ProgressBar
            {
                Progress = (double)group.Count() / maximum,
                ProgressColor = Ui.Violet
            });
        }

        _results.Children.Add(Ui.Card(ranking));
    });

    private void AddMetric(string title, long value)
    {
        _results.Children.Add(
            Ui.Card(
                Ui.Stack(
                    Ui.Text(title, 13, false, Ui.Muted),
                    Ui.Text($"{value:N0}", 30, true, Ui.Violet)
                )
            )
        );
    }
}