using System.Globalization;
using System.Text.Json;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class AgendaPage : InstitutionalPage
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-MX");
    private static DateTime Today => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-6)).Date;
    private readonly VerticalStackLayout _rows = new() { Spacing = 12 };
    private readonly Grid _calendar = new() { ColumnSpacing = 3, RowSpacing = 5 };
    private readonly Label _monthTitle = Ui.Text("",18,true);
    private readonly Label _dayTitle = Ui.Text("",17,true);
    private readonly Label _monthSummary = Ui.Text("",12,false,Ui.Muted);
    private DateTime _selected = Today;
    private DateTime _month = new(Today.Year,Today.Month,1);
    private JsonElement _data;
    private JsonElement[] _activities = [];

    public AgendaPage(MobileProfile profile) : base(profile,"Agenda de actividades")
    {
        Body.Children.Add(Ui.Text("Selecciona un día para consultar sus actividades programadas.",13,false,Ui.Muted));
        var header = new Grid { ColumnSpacing = 8, ColumnDefinitions = new ColumnDefinitionCollection { new() { Width = 44 }, new() { Width = GridLength.Star }, new() { Width = 44 } } };
        _monthTitle.HorizontalTextAlignment = TextAlignment.Center;
        _monthTitle.VerticalTextAlignment = TextAlignment.Center;
        header.Add(Ui.Button("‹",()=>MoveMonth(-1),false),0,0);
        header.Add(_monthTitle,1,0);
        header.Add(Ui.Button("›",()=>MoveMonth(1),false),2,0);
        for(var i=0;i<7;i++) _calendar.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Star });
        _calendar.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });
        for(var i=0;i<6;i++) _calendar.RowDefinitions.Add(new RowDefinition { Height=52 });
        var shortcuts=new Grid { ColumnSpacing=8,ColumnDefinitions=new ColumnDefinitionCollection { new(){Width=GridLength.Star},new(){Width=GridLength.Star} } };
        shortcuts.Add(Ui.Button("Hoy",()=>{if(Busy)return;_selected=Today;_month=new DateTime(_selected.Year,_selected.Month,1);Render();},false),0,0);
        shortcuts.Add(Ui.Button("Actualizar",async()=>await LoadAsync(),false),1,0);
        var legend=new FlexLayout { Wrap=Microsoft.Maui.Layouts.FlexWrap.Wrap, Direction=Microsoft.Maui.Layouts.FlexDirection.Row };
        foreach(var state in new[]{"programada","realizada","pospuesta","cancelada"})
        {
            var label=Ui.Text("● "+Ui.Status(state),11,true,Ui.StatusColor(state));
            label.Margin=new Thickness(0,0,10,4);legend.Children.Add(label);
        }
        Body.Children.Add(Ui.Card(Ui.Stack(header,shortcuts,_calendar,_monthSummary,legend)));
        Body.Children.Add(_dayTitle);
        Body.Children.Add(_rows);
        Render();
    }

    protected override async void OnAppearing(){base.OnAppearing();PushEvents.AgendaChanged += OnAgendaChanged;await LoadAsync();}
    protected override void OnDisappearing(){PushEvents.AgendaChanged -= OnAgendaChanged;base.OnDisappearing();}
    private async void OnAgendaChanged(){if(!Busy)await LoadAsync();}
    private static DateTime? ScheduledDay(JsonElement row)
    {
        var value=ModulePage.Value(row,"scheduled_at");
        if(string.IsNullOrWhiteSpace(value))value=ModulePage.Value(row,"activity_at");
        return DateTimeOffset.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var date)?date.ToOffset(TimeSpan.FromHours(-6)).Date:null;
    }
    private void MoveMonth(int amount)
    {
        if(Busy)return;
        _month=_month.AddMonths(amount);
        _selected=new DateTime(_month.Year,_month.Month,Math.Min(_selected.Day,DateTime.DaysInMonth(_month.Year,_month.Month)));
        Render();
    }
    private Task LoadAsync()=>RunAsync(async()=>
    {
        SetCreateAction("Programar actividad",null);
        _data=default;_activities=[];Render();
        if(!Ui.CanView(Profile)||!Ui.Has(Profile,"agenda.ver"))throw new ApiForbiddenException();
        _data=await ApiService.Shared.GetModuleAsync("activities/agenda");
        _activities=ModulePage.Rows(_data,"activities").Where(row=>
            (ModuleDetails.Flag(row,"is_own")&&Ui.Has(Profile,"actividades.ver")) ||
            (!Profile.DemoMode&&(Ui.Has(Profile,"actividades.ver_todas") || (ModuleDetails.Flag(row,"is_team")&&Ui.Has(Profile,"actividades.ver_equipo"))))).ToArray();
        Render();
    });
    private void Render()
    {
        _calendar.Children.Clear();
        _monthTitle.Text=Spanish.TextInfo.ToTitleCase(_month.ToString("MMMM yyyy",Spanish));
        var labels=new[]{"Lun","Mar","Mié","Jue","Vie","Sáb","Dom"};
        for(var i=0;i<7;i++)
        {
            var label=Ui.Text(labels[i],11,true,Ui.Muted);label.HorizontalTextAlignment=TextAlignment.Center;
            _calendar.Add(label,i,0);
        }
        var groups=_activities.Where(a=>ScheduledDay(a).HasValue).GroupBy(a=>ScheduledDay(a)!.Value).ToDictionary(g=>g.Key,g=>g.ToArray());
        var first=_month.AddDays(-(((int)_month.DayOfWeek+6)%7));
        for(var i=0;i<42;i++)
        {
            var day=first.AddDays(i);var inMonth=day.Month==_month.Month;var selected=day==_selected;
            var items=groups.TryGetValue(day,out var found)?found:Array.Empty<JsonElement>();
            var text=Ui.Text(day.Day.ToString(),14,selected||day==Today,selected?Colors.White:inMonth?Ui.Ink:Ui.Muted);
            text.HorizontalTextAlignment=TextAlignment.Center;
            var cellContent=Ui.Stack(text);cellContent.Spacing=2;cellContent.VerticalOptions=LayoutOptions.Center;
            if(items.Length>0)
            {
                var count=Ui.Text(items.Length.ToString(),10,true,selected?Colors.White:Ui.Violet);count.HorizontalTextAlignment=TextAlignment.Center;
                cellContent.Children.Add(count);
                var dots=new HorizontalStackLayout{Spacing=2,HorizontalOptions=LayoutOptions.Center};
                foreach(var state in items.Select(a=>InstitutionalActivityState.Normalize(ModulePage.Value(a,"status"))).Distinct())
                    dots.Children.Add(new BoxView{Color=selected?Colors.White:Ui.StatusColor(state),WidthRequest=4,HeightRequest=4,CornerRadius=2});
                cellContent.Children.Add(dots);
            }
            var cell=new Border { Padding=new Thickness(1,2),Stroke=day==Today?Ui.Violet:Ui.Line,StrokeThickness=day==Today?1.5:0.5,BackgroundColor=selected?Ui.Violet:inMonth?Colors.White:Ui.Background,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=8},Content=cellContent };
            SemanticProperties.SetDescription(cell,$"{day.ToString("dddd d MMMM",Spanish)}, {items.Length} actividades");
            var tap=new TapGestureRecognizer();tap.Tapped+=(_,_)=>{if(Busy)return;_selected=day;_month=new DateTime(day.Year,day.Month,1);Render();};cell.GestureRecognizers.Add(tap);
            _calendar.Add(cell,i%7,i/7+1);
        }
        var total=groups.Where(g=>g.Key.Year==_month.Year&&g.Key.Month==_month.Month).Sum(g=>g.Value.Length);
        _monthSummary.Text=$"{total} actividades en el mes";
        _dayTitle.Text=Spanish.TextInfo.ToTitleCase(_selected.ToString("dddd d 'de' MMMM",Spanish));
        SetCreateAction("Programar actividad",_data.ValueKind==JsonValueKind.Object&&Ui.Has(Profile,"agenda.programar")&&Ui.Has(Profile,"actividades.crear")&&ModuleDetails.Flag(_data,"canCreateActivities")?()=>Navigation.PushAsync(ActivityPlanningForms.Agenda(Profile,_data,default,_selected)):null);
        _rows.Children.Clear();
        var entries=groups.TryGetValue(_selected,out var selectedRows)?selectedRows:Array.Empty<JsonElement>();
        if(entries.Length==0){_rows.Children.Add(Ui.Card(Ui.Text("No hay actividades programadas para este día.",13,false,Ui.Muted)));return;}
        foreach(var activity in entries.OrderBy(a=>ModulePage.Value(a,"scheduled_at")))
        {
            var date=ModulePage.Value(activity,"scheduled_at");
            if(string.IsNullOrWhiteSpace(date))date=ModulePage.Value(activity,"activity_at");
            var status=InstitutionalActivityState.Normalize(ModulePage.Value(activity,"status"));
            var card=Ui.Stack(Ui.Text(Ui.Status(status),12,true,Ui.StatusColor(status)),Ui.Text(ModulePage.Value(activity,"activity_type_name"),18,true));
            card.Children.Add(Ui.Text("Programada para: "+Ui.Date(date),13,true,Ui.Violet));
            ModuleDetails.Fields(card,activity,("municipality","Municipio"),("sector_name","Sector"),("place","Lugar"),("description","Descripción"),("owner_name","Responsable"),("agenda_note","Observaciones"));
            if(!InstitutionalActivityState.IsCompleted(status)&&Ui.Has(Profile,"agenda.editar")&&ModuleDetails.Flag(activity,"can_edit"))card.Children.Add(Ui.Button("Editar programación",async()=>{if(!Busy)await Navigation.PushAsync(ActivityPlanningForms.Agenda(Profile,_data,activity));},false));
            if(InstitutionalActivityState.IsPending(status)&&Ui.Has(Profile,"agenda.realizar")&&ModuleDetails.Flag(activity,"can_complete"))card.Children.Add(Ui.Button("Registrar realización",async()=>{if(Busy)return;var item=activity.Deserialize(MobileJson.Default.ActivityRow);if(item is not null)await Navigation.PushAsync(new ActivityFormPage(Profile,item,true));}));
            if(InstitutionalActivityState.IsCompleted(status))card.Children.Add(Ui.Button("Ver actividad realizada",async()=>{if(!Busy)await Navigation.PushAsync(new ActivityDetailPage(Profile,ModuleDetails.Id(activity)));},false));
            _rows.Children.Add(Ui.Card(card));
        }
    }
}
