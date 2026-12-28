using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class ActivitiesPage : InstitutionalPage
{
    private readonly VerticalStackLayout _rows=new(){Spacing=10};
    private readonly SearchBar _search=new(){Placeholder="Buscar en las actividades cargadas",BackgroundColor=Colors.White,TextColor=Ui.Ink,PlaceholderColor=Ui.Muted};
    private readonly List<ActivityRow> _data=[];
    private readonly Button _more;
    private long _before;
    public ActivitiesPage(MobileProfile p):base(p,"Actividades")
    {
        Body.Children.Add(Ui.Text("Consulta y registro de actividades institucionales",13,false,Ui.Muted));
        Body.Children.Add(_search);_search.TextChanged+=(_,_)=>Render();Body.Children.Add(Ui.Button("Actualizar",async()=>await Load(true),false));Body.Children.Add(_rows);
        _more=Ui.Button("Cargar más actividades",async()=>await Load(false),false);_more.IsVisible=false;Body.Children.Add(_more);
    }
    protected override async void OnAppearing(){base.OnAppearing();await Load(true);}
    private Task Load(bool refresh)=>RunAsync(async()=>{if(refresh){_data.Clear();_before=0;_more.IsVisible=false;SetCreateAction("Registrar actividad",null);Render();}else if(_before==0)return;var result=refresh?await LocalActivities.ConfigAsync(Profile,false):await ApiService.Shared.ActivitiesAsync(_before);var seen=_data.Select(x=>x.Id).ToHashSet();foreach(var a in result.Activities)if(Ui.CanViewRow(Profile,a)&&seen.Add(a.Id))_data.Add(a);_before=result.NextBefore==_before?0:result.NextBefore;SetCreateAction("Registrar actividad",result.CanCreate && Ui.Has(Profile,"actividades.crear") ? () => ActivityFormPage.OpenNewAsync(this, Profile) : null);_more.IsVisible=_before>0;Render();});
    private void Render()
    {
        _rows.Children.Clear();var q=_search.Text?.Trim()??"";var filtered=_data.Where(a=>$"{a.Id} {a.TypeName} {a.Municipality} {a.SectorName} {a.Description} {a.OwnerName}".Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
        if(filtered.Count==0)_rows.Children.Add(Ui.Text("No hay actividades para mostrar.",13,false,Ui.Muted));
        foreach(var a in filtered){var card=Ui.Stack(Ui.Text($"FOLIO {a.Id:D6} · {Ui.Status(a.Status)}",11,true,Ui.StatusColor(a.Status)),Ui.Text(a.TypeName,17,true),Ui.Text($"{a.Municipality} · {a.SectorName}",13,false,Ui.Muted),Ui.Text(Ui.Date(a.ActivityAt),12,false,Ui.Muted),Ui.Button("Ver detalle",async()=>{if(!Busy)await Navigation.PushAsync(new ActivityDetailPage(Profile,a.Id));},false));_rows.Children.Add(Ui.Card(card));}
    }
}

public sealed class ActivityDetailPage : InstitutionalPage
{
    private readonly long _id;private readonly VerticalStackLayout _details=new(){Spacing=11};
    public ActivityDetailPage(MobileProfile p,long id):base(p,$"Actividad {id:D6}"){_id=id;Body.Children.Add(Ui.Button("Volver",async()=>await Navigation.PopAsync(),false));Body.Children.Add(Ui.Card(_details));}
    protected override async void OnAppearing(){base.OnAppearing();await Load();}
    private Task Load()=>RunAsync(async()=>{_details.Children.Clear();var a=(await ApiService.Shared.ActivityAsync(_id)).Activity;if(!Ui.CanViewRow(Profile,a))throw new ApiForbiddenException();_details.Children.Add(Ui.Text(Ui.Status(a.Status),12,true,Ui.StatusColor(a.Status)));_details.Children.Add(Ui.Text(a.TypeName,20,true));void Field(string label,string? value){if(!string.IsNullOrWhiteSpace(value)){_details.Children.Add(Ui.Text(label,11,true,Ui.Muted));_details.Children.Add(Ui.Text(value));}}Field("Sector",a.SectorName);Field("Fecha de realización",Ui.Date(a.ActivityAt));if(!string.IsNullOrWhiteSpace(a.ScheduledAt))Field("Fecha programada",Ui.Date(a.ScheduledAt));if(a.LegacyPoaFolio is long legacy)Field("Folio POA",legacy.ToString());Field("Municipio",a.Municipality);Field("Domicilio",a.Place);Field("Enlace",a.Liaison);Field("Célula / adscripción",a.OperationalCell);Field("Unidad oficial y placas",a.OfficialUnit);Field("Descripción",a.Description);Field("Registró",a.OwnerName);Field("Asistentes",a.Attendees?.ToString());Field("Niñas y niños",a.Children?.ToString());Field("Estudiantes",a.Students?.ToString());Field("Observaciones",a.AttendanceNotes);Field("Acuerdos",a.Agreements);Field("Contacto",a.Contact);Field("Coordenadas",a.Latitude is null?null:$"{a.Latitude:F6}, {a.Longitude:F6}");_details.Children.Add(Ui.Button("Compartir tarjeta",async()=>{if(!Busy)await RunAsync(()=>ActivityShare.ShareAsync(a));},false));_details.Children.Add(Ui.Button($"Evidencias fotográficas ({a.PhotoCount})",async()=>{if(!Busy)await Navigation.PushAsync(new EvidencePage(Profile,a.Id,Ui.CanEditRow(Profile,a)));},false));if(Ui.CanEditRow(Profile,a))_details.Children.Add(Ui.Button("Editar actividad",async()=>{if(!Busy)await Navigation.PushAsync(new ActivityFormPage(Profile,a));}));if(a.CanDelete&&Ui.IsAdmin(Profile))_details.Children.Add(Ui.Button("Eliminar actividad",async()=>await Delete(),false));});
    private async Task Delete(){if(Busy)return;var reason=await DisplayPromptAsync("Eliminar actividad","Indica el motivo de la eliminación lógica.","Eliminar","Cancelar",maxLength:500);if(string.IsNullOrWhiteSpace(reason))return;if(!await DisplayAlertAsync("Confirmar eliminación","La actividad dejará de aparecer en el sistema.","Eliminar","Cancelar"))return;await RunAsync(async()=>{if(!Ui.IsAdmin(Profile))throw new ApiForbiddenException();await ApiService.Shared.DeleteActivityAsync(_id,reason.Trim());await Navigation.PopAsync();});}
}
