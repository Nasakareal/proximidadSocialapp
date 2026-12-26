using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class GoalsPage : InstitutionalPage
{
    private readonly VerticalStackLayout _goals = new()
    {
        Spacing = 12
    };

    private readonly Picker _year = new()
    {
        Title = "Ejercicio"
    };

    public GoalsPage(MobileProfile profile)
        : base(profile, "Metas y cumplimiento del POA")
    {
        for (var year = DateTime.Today.Year + 1;
            year >= DateTime.Today.Year - 5;
            year--)
        {
            _year.Items.Add(year.ToString());
        }

        _year.SelectedIndex = 1;

        Body.Children.Add(
            Ui.Card(
                Ui.Stack(
                    Ui.Text("Ejercicio presupuestal", 15, true),
                    _year,
                    Ui.Button("Consultar metas",
                        async () => await LoadAsync())
                )
            )
        );

        Body.Children.Add(_goals);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task ArchiveAsync(long id)
    {
        if (Busy || !await DisplayAlertAsync("Archivar meta","¿Confirmas que deseas archivar esta meta?","Archivar","Cancelar")) return;
        var saved=false;
        await RunAsync(async()=>{await ApiService.Shared.ModuleRequestAsync(HttpMethod.Delete,$"activities/goals/{id}");saved=true;});
        if(saved)await LoadAsync();
    }

    private Task LoadAsync() => RunAsync(async () =>
    {
        SetCreateAction("Nueva meta",null);
        _goals.Children.Clear();
        var year = _year.SelectedItem?.ToString()
            ?? DateTime.Today.Year.ToString();

        var data = await ApiService.Shared.GetModuleAsync(
            $"activities/goals?year={year}"
        );

        _goals.Children.Clear();
        SetCreateAction("Nueva meta",Ui.Has(Profile,"metas_poa.crear") && ModuleDetails.Flag(data,"canCreate") ? () => Navigation.PushAsync(ActivityPlanningForms.Goal(Profile,data,default,year)) : null);
        var count = 0;

        foreach (var goal in ModulePage.Rows(data, "goals"))
        {
            count++;
            var title = ModulePage.Value(goal, "title");
            var description = ModulePage.Value(goal, "description");

            long.TryParse(
                ModulePage.Value(goal, "target"),
                out var target
            );

            long.TryParse(
                ModulePage.Value(goal, "actual"),
                out var actual
            );

            var archived = ModulePage.Value(goal, "archived") == "Sí";

            var progress = target > 0
                ? (double)actual / target
                : 0;

            var status = archived
                ? "Archivada"
                : target > 0 && actual >= target
                    ? "Cumplida"
                    : "Pendiente de cumplimiento";

            var color = archived
                ? Ui.Muted
                : progress >= 1
                    ? Color.FromArgb("#16845B")
                    : Ui.Violet;

            _goals.Children.Add(
                Ui.Card(
                    Ui.Stack(
                        Ui.Text(status, 12, true, color),
                        Ui.Text(title, 18, true),
                        Ui.Text(description, 13, false, Ui.Muted),
                        Ui.Text($"{progress:P1}", 30, true, color),
                        new ProgressBar
                        {
                            Progress = Math.Clamp(progress, 0, 1),
                            ProgressColor = color
                        },
                        Ui.Text($"{actual:N0} de {target:N0}", 14, true),
                        Ui.Text(
                            ModulePage.Value(goal, "start_date") +
                            " — " +
                            ModulePage.Value(goal, "end_date"),
                            12,
                            false,
                            Ui.Muted
                        )
                    )
                )
            );
            if (!archived && Ui.Has(Profile,"metas_poa.editar") && ModuleDetails.Flag(data,"canEdit"))
                _goals.Children.Add(Ui.Button("Editar · " + title,async()=>{if(!Busy)await Navigation.PushAsync(ActivityPlanningForms.Goal(Profile,data,goal,year));},false));
            if (!archived && Ui.Has(Profile,"metas_poa.archivar") && ModuleDetails.Flag(data,"canArchive") && ModuleDetails.Id(goal)>0)
                _goals.Children.Add(Ui.Button("Archivar · " + title,async()=>await ArchiveAsync(ModuleDetails.Id(goal)),false));
        }

        if (count == 0)
            _goals.Children.Add(
                Ui.Text("No hay metas registradas.")
            );
    });
}