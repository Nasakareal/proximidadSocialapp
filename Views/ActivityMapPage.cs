using System.Globalization;
using System.Text.Json;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

public sealed class ActivityMapPage : InstitutionalPage
{
    private readonly Picker _municipality=new(){Title="Todos los municipios",TextColor=Ui.Ink,BackgroundColor=Colors.White};
    private readonly WebView _map=new(){HeightRequest=390,BackgroundColor=Ui.Background};
    private readonly VerticalStackLayout _points=new(){Spacing=9};
    private readonly Label _counts=Ui.Text("",13,false,Ui.Muted);
    private MapConfig? _config;private string? _css,_script;private bool _loaded;
    public ActivityMapPage(MobileProfile p):base(p,"Mapa de actividades")
    {
        Body.Children.Add(Ui.Text("Distribución territorial de actividades autorizadas",13,false,Ui.Muted));
        Body.Children.Add(Ui.Card(Ui.Stack(Ui.Text("Actividades realizadas",14,true),_municipality,Ui.Button("Aplicar filtros",async()=>await Load()))));
        _map.Navigating+=(_,e)=>{if(e.Url.StartsWith("http://",StringComparison.OrdinalIgnoreCase)||e.Url.StartsWith("https://",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
        Body.Children.Add(Ui.Card(_map));Body.Children.Add(_counts);Body.Children.Add(Ui.Text("Actividades en el mapa",18,true));Body.Children.Add(_points);
    }
    protected override async void OnAppearing(){base.OnAppearing();await Load();}
    private static async Task<string> Asset(string file){using var stream=await FileSystem.Current.OpenAppPackageFileAsync(file);using var reader=new StreamReader(stream);return await reader.ReadToEndAsync();}
    private Task Load()=>RunAsync(async()=>{
        _points.Children.Clear();_map.Source=new HtmlWebViewSource{Html="<html><body></body></html>"};_counts.Text="";
        if(!Ui.CanView(Profile)||!Ui.Has(Profile,"actividades.mapa_ver"))throw new ApiForbiddenException();
        if(_config is null){_config=await ApiService.Shared.MapConfigAsync();_municipality.ItemsSource=new[]{"Todos los municipios"}.Concat(_config.Municipalities).ToList();_municipality.SelectedIndex=0;}
        _css??=await Asset("map_leaflet_css.txt");_script??=await Asset("map_leaflet.txt");
        _points.Children.Clear();_map.Source=new HtmlWebViewSource{Html="<html><body></body></html>"};
        var city=_municipality.SelectedIndex>0?_municipality.SelectedItem?.ToString()??"":"";
        var data=await ApiService.Shared.MapPointsAsync(city);
        _counts.Text=$"{data.Points.Length} mostradas · {data.Counts.Located} geolocalizadas · {data.Counts.Total} registros";
        if(data.Counts.Visible>data.Points.Length)_counts.Text+=" · límite de consulta alcanzado";
        string tiles="";string origin="";
        var sample=_config.TileUrl.Replace("{z}","8").Replace("{x}","50").Replace("{y}","50");
        if(Uri.TryCreate(sample,UriKind.Absolute,out var parsed)&&parsed.Scheme=="https"&&string.IsNullOrEmpty(parsed.UserInfo)&&_config.TileUrl.Contains("{z}")&&_config.TileUrl.Contains("{x}")&&_config.TileUrl.Contains("{y}")){tiles=_config.TileUrl;origin=parsed.GetLeftPart(UriPartial.Authority);}
        var coords="["+string.Join(",",data.Points.Where(v=>double.IsFinite(v.Latitude)&&double.IsFinite(v.Longitude)).Select(v=>FormattableString.Invariant($"[{v.Latitude:R},{v.Longitude:R},{v.Id}]")))+"]";
        var tileJson=JsonSerializer.Serialize(tiles,MobileJson.Default.String);
        var attribution=tiles.Contains("openstreetmap.org",StringComparison.OrdinalIgnoreCase)?"© OpenStreetMap contributors":"Mapa base institucional";
        var attrJson=JsonSerializer.Serialize(attribution,MobileJson.Default.String);
        var html="<!doctype html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1,maximum-scale=1'><meta http-equiv='Content-Security-Policy' content=\"default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data: "+System.Net.WebUtility.HtmlEncode(origin)+"; connect-src 'none'; base-uri 'none'; form-action 'none'\"><style>html,body,#map{height:100%;width:100%;margin:0;background:#e2e8f0} "+_css+"</style></head><body><div id='map'></div><div id='notice' style='display:none;position:absolute;top:8px;left:52px;right:8px;z-index:1000;background:#fff;padding:8px;font:12px sans-serif'>No se pudo cargar el mapa base.</div><script>"+_script+"</script><script>const map=L.map('map',{minZoom:5,maxZoom:19}).setView([19.2,-101.7],7);const tiles="+tileJson+";if(tiles){L.tileLayer(tiles,{maxZoom:19,noWrap:true,attribution:"+attrJson+"}).on('tileerror',()=>document.getElementById('notice').style.display='block').addTo(map);}const points="+coords+";const group=L.featureGroup();for(const p of points){L.circleMarker([p[0],p[1]],{radius:6,color:'#ffffff',weight:2,fillColor:'#79529b',fillOpacity:1}).bindTooltip('Folio '+String(p[2]).padStart(6,'0')).addTo(group);}group.addTo(map);if(points.length)map.fitBounds(group.getBounds(),{padding:[20,20],maxZoom:15});</script></body></html>";
        _map.Source=new HtmlWebViewSource{Html=html};
        if(tiles.Length==0)Status("Mapa base no configurado o no compatible. Los puntos siguen disponibles.");
        if(data.Points.Length==0)_points.Children.Add(Ui.Text("No hay actividades geolocalizadas con estos filtros.",13,false,Ui.Muted));
        foreach(var point in data.Points){_points.Children.Add(Ui.Card(Ui.Stack(Ui.Text($"FOLIO {point.Id:D6} · {Ui.Status(point.Status)}",11,true,Ui.StatusColor(point.Status)),Ui.Text(point.ActivityType,15,true),Ui.Text($"{point.Municipality} · {point.Sector}",12,false,Ui.Muted),Ui.Button("Ver actividad",async()=>{if(!Busy)await Navigation.PushAsync(new ActivityDetailPage(Profile,point.Id));},false))));}
        _loaded=true;
    });
    protected override void OnDisappearing(){InstitutionalMenu.Close(Root);base.OnDisappearing();}
}
