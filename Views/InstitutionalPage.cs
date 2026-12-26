using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

internal static class Ui
{
    public static readonly Color Navy=Color.FromArgb("#101C30"), Ink=Color.FromArgb("#152238"), Violet=Color.FromArgb("#79529B"), Muted=Color.FromArgb("#64748B"), Background=Color.FromArgb("#F0F2F5"), Line=Color.FromArgb("#E2E8F0");
    public static Label Text(string text,int size=14,bool bold=false,Color? color=null) => new(){Text=text,FontSize=size,TextColor=color??Ink,FontAttributes=bold?FontAttributes.Bold:FontAttributes.None};
    public static Button Button(string text,Action action,bool primary=true)
    {
        var b=new Button{Text=text,BackgroundColor=primary?Violet:Colors.White,TextColor=primary?Colors.White:Violet,BorderColor=primary?Violet:Line,BorderWidth=1,CornerRadius=9,MinimumHeightRequest=44,FontAttributes=FontAttributes.Bold,FontSize=13};
        b.Clicked+=(_,_)=>action(); return b;
    }
    public static Border Card(View view) => new(){BackgroundColor=Colors.White,Stroke=Line,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12},Padding=15,Content=view};
    public static VerticalStackLayout Stack(params View[] views) {var s=new VerticalStackLayout{Spacing=10};foreach(var v in views)s.Children.Add(v);return s;}
    public static bool IsAdmin(MobileProfile p)=>p.SuperAdmin && !p.DemoMode && p.Role.Name=="super_admin";
    public static bool Has(MobileProfile p,string permission)=>IsAdmin(p)||p.Permissions.Contains(permission);
    public static bool CanView(MobileProfile p)=>Has(p,"actividades.ver")||(!p.DemoMode&&(Has(p,"actividades.ver_equipo")||Has(p,"actividades.ver_todas")));
    public static bool CanViewRow(MobileProfile p,ActivityRow a)=>
        (a.IsOwn && Has(p,"actividades.ver")) || (!p.DemoMode && (Has(p,"actividades.ver_todas") || (a.IsTeam && Has(p,"actividades.ver_equipo"))));
    public static bool CanEditRow(MobileProfile p,ActivityRow a)=>a.CanEdit && CanViewRow(p,a) &&
        ((a.IsOwn && Has(p,"actividades.editar")) || (!p.DemoMode && (Has(p,"actividades.editar_todas") || (a.IsTeam && Has(p,"actividades.editar_equipo")))));
    public static bool CanOpenModule(MobileProfile p,string key)=>!p.DemoMode && (key switch
    {
        "citizen"=>Has(p,"atencion_ciudadana.ver")&&Has(p,"atencion_ciudadana.datos_sensibles"),
        "gender"=>Has(p,"violencia_genero.ver"),
        "personal"=>Has(p,"configuracion.ver")&&Has(p,"personal.ver"),
        "patrols"=>Has(p,"configuracion.ver")&&Has(p,"patrullas.ver"),
        "weapons"=>Has(p,"configuracion.ver")&&Has(p,"armamentos.ver"),
        "users"=>Has(p,"configuracion.ver")&&Has(p,"usuarios.ver"),
        "roles"=>Has(p,"configuracion.ver")&&Has(p,"roles.ver"),
        "permissions"=>Has(p,"configuracion.ver")&&IsAdmin(p),
        "sectors" or "types"=>Has(p,"configuracion.ver")&&Has(p,"catalogos_actividades.ver"),
        "resguardos"=>Has(p,"resguardos.ver"),
        _=>false
    });
    public static string Date(string? date)=>DateTimeOffset.TryParse(date,out var d)?d.ToOffset(TimeSpan.FromHours(-6)).ToString("dd MMM yyyy · HH:mm",System.Globalization.CultureInfo.GetCultureInfo("es-MX")):"No registrada";
    public static string Status(string? s)=>InstitutionalActivityState.Normalize(s) switch{"realizada"=>"Realizada","programada"=>"Programada","cancelada"=>"Cancelada","pospuesta"=>"Pospuesta",_=>string.IsNullOrWhiteSpace(s)?"Estado no informado":s};
    public static Color StatusColor(string? s)=>Color.FromArgb(InstitutionalActivityState.Normalize(s) switch{"realizada"=>"#167D63","programada"=>"#2563EB","cancelada"=>"#B91C1C","pospuesta"=>"#A16207",_=>"#64748B"});
    public static void Login(ContentPage p){if(p.Window is {} w)w.Page=new MainPage();}
}

public abstract class InstitutionalPage : ContentPage
{
    protected readonly MobileProfile Profile;
    protected readonly Grid Root = new(){RowDefinitions=new RowDefinitionCollection{new(){Height=GridLength.Auto},new(){Height=GridLength.Star}}};
    protected readonly VerticalStackLayout Body = new(){Spacing=12,Padding=new Thickness(14,16)};
    protected readonly Label Notice=Ui.Text("",13,false,Ui.Muted);
    protected readonly ActivityIndicator Indicator=new(){Color=Ui.Violet,IsVisible=false};
    protected bool Busy;
    private Button? _createButton;
    private Func<Task>? _createAction;
    private bool _openingCreate;
    private bool _visible;
    private bool _checkingAccess;
    private bool _accessVerified;
    protected virtual bool AllowOfflineCapture => false;
    private readonly Label _accessWarning=Ui.Text("No se pudieron verificar tus permisos. Comprueba la conexión y abre el menú para reintentar.",14,true,Ui.Muted);
    protected InstitutionalPage(MobileProfile profile,string title)
    {
        Profile=profile;Title=title;BackgroundColor=Ui.Background;SafeAreaEdges=new Microsoft.Maui.SafeAreaEdges(Microsoft.Maui.SafeAreaRegions.Container);
        NavigationPage.SetHasNavigationBar(this,false);
        var header=new Grid{BackgroundColor=Ui.Navy,Padding=new Thickness(10,8),ColumnSpacing=8,ColumnDefinitions=new ColumnDefinitionCollection{new(){Width=44},new(){Width=40},new(){Width=GridLength.Star},new(){Width=44}}};
        var menu=Ui.Button("☰",async()=>{if(!ApiService.Offline&&!Busy&&!InstitutionalMenu.Close(Root))await RunAsync(()=>{InstitutionalMenu.Show(this,Root,Profile);return Task.CompletedTask;});});menu.Text="";menu.ImageSource="nav_menu.png";menu.BackgroundColor=Colors.Transparent;menu.BorderWidth=0;menu.FontSize=22;menu.Padding=0;
        var account=Ui.Button(profile.User.Initials,async()=>{if(!ApiService.Offline&&!Busy&&!InstitutionalMenu.Close(Root))await RunAsync(()=>{InstitutionalMenu.ShowAccount(this,Root,Profile);return Task.CompletedTask;});});account.CornerRadius=22;account.Padding=0;
        header.Add(menu,0);header.Add(new Image{Source="proximidad_escudo.png",HeightRequest=40,WidthRequest=40},1);
        var name=Ui.Stack(Ui.Text("PROXIMIDAD SOCIAL",12,true,Colors.White),Ui.Text("Guardia Civil · Michoacán",10,false,Color.FromArgb("#C4A9E0")));name.Spacing=2;name.VerticalOptions=LayoutOptions.Center;header.Add(name,2);header.Add(account,3);
        Root.Add(header);Root.Add(new ScrollView{Content=Body},0,1);
        _accessWarning.IsVisible=false;_accessWarning.Margin=new Thickness(20);_accessWarning.VerticalOptions=LayoutOptions.Start;
        Root.Add(_accessWarning,0,1);Content=Root;
        if(profile.DemoMode){var demo=Ui.Text(string.IsNullOrWhiteSpace(profile.DemoLabel)?"MODO DE PRUEBAS":profile.DemoLabel,13,true,Colors.White);demo.HorizontalTextAlignment=TextAlignment.Center;demo.BackgroundColor=Color.FromArgb("#A16207");demo.Padding=new Thickness(10,7);Body.Children.Add(demo);}
        Body.Children.Add(Ui.Text(title,23,true));Body.Children.Add(Indicator);Notice.IsVisible=false;Body.Children.Add(Notice);
    }
    protected void SetCreateAction(string label, Func<Task>? action)
    {
        _createAction = action;
        if (_createButton is null && action is null) return;
        if (_createButton is null)
        {
            _createButton = new Button
            {
                Text = "+", FontSize = 32, FontAttributes = FontAttributes.None,
                BackgroundColor = Ui.Violet, TextColor = Colors.White,
                BorderWidth = 0, CornerRadius = 29, Padding = 0,
                WidthRequest = 58, HeightRequest = 58,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0, 0, 18, 18), ZIndex = 10
            };
            _createButton.Clicked += async (_, _) =>
            {
                if (Busy || _checkingAccess || !_accessVerified || _openingCreate || _createAction is not { } open) return;
                _openingCreate = true;
                _createButton.IsEnabled = false;
                try { if (await VerifyAccessAsync()) await open(); }
                catch (SessionExpiredException) { Ui.Login(this); }
                catch (Exception e) { Status(ApiService.ErrorMessage(e)); }
                finally { _openingCreate = false; _createButton.IsEnabled = _accessVerified && !Busy && _createAction is not null; }
            };
            Root.Add(_createButton, 0, 1);
        }
        SemanticProperties.SetDescription(_createButton, label);
        _createButton.IsVisible = _accessVerified && action is not null;
        _createButton.IsEnabled = _accessVerified && action is not null && !Busy && !_openingCreate;
        Body.Padding = new Thickness(14, 16, 14, action is null ? 16 : 92);
    }
    private void SetAccessVerified(bool verified)
    {
        _accessVerified=verified;Body.IsVisible=verified;_accessWarning.IsVisible=!verified;
        if(!verified)_accessWarning.Text="No se pudieron verificar tus permisos. Comprueba la conexión y abre el menú para reintentar.";
        if(_createButton is not null)
        {
            _createButton.IsVisible=verified&&_createAction is not null;
            _createButton.IsEnabled=verified&&!Busy&&!_openingCreate&&_createAction is not null;
        }
        if(!verified)InstitutionalMenu.Close(Root);
    }
    private async Task<bool> VerifyAccessAsync()
    {
        try
        {
            if (AllowOfflineCapture && ApiService.Offline && ApiService.Shared.SessionProfile?.User.Id == Profile.User.Id) { SetAccessVerified(true); return true; }
            var valid=await AccessRefresh.VerifyAsync(this,Profile);
            SetAccessVerified(valid);return valid;
        }
        catch (Exception e) when (AllowOfflineCapture && ApiService.NetworkFailure(e) && ApiService.Shared.SessionProfile?.User.Id == Profile.User.Id)
        { SetAccessVerified(true); return true; }
        catch {SetAccessVerified(false);throw;}
    }
    protected void Status(string text){Notice.Text=text;Notice.IsVisible=text.Length>0;}
    protected async Task RunAsync(Func<Task> work)
    {
        if(Busy||_checkingAccess)return;Busy=true;if(_createButton is not null)_createButton.IsEnabled=false;Indicator.IsVisible=true;Indicator.IsRunning=true;Status("");
        try{if(await VerifyAccessAsync())await work();}catch(SessionExpiredException){Ui.Login(this);}catch(Exception e) when (e is ApiForbiddenException or ApiUnavailableException){SetCreateAction("",null);InstitutionalMenu.Close(Root);if(Window is {} w)w.Page=new NavigationPage(new DashboardPage(Profile,"La operación ya no está autorizada."));}catch(Exception e){Status(ApiService.ErrorMessage(e));}finally{Busy=false;if(_createButton is not null)_createButton.IsEnabled=_accessVerified&&_createAction is not null&&!_openingCreate;Indicator.IsRunning=false;Indicator.IsVisible=false;}
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _visible=true;
        SetAccessVerified(false);
        _accessWarning.Text="Verificando permisos…";
        PushEvents.AccessChanged += OnAccessChanged;
    }
    private async void OnAccessChanged()
    {
        if (!_visible || _checkingAccess) return;
        _checkingAccess = true;
        try { await VerifyAccessAsync(); }
        catch (SessionExpiredException) { Ui.Login(this); }
        catch { }
        finally { _checkingAccess = false; }
    }
    protected override void OnDisappearing()
    {
        _visible=false;
        PushEvents.AccessChanged -= OnAccessChanged;
        InstitutionalMenu.Close(Root);
        base.OnDisappearing();
    }
    protected override bool OnBackButtonPressed(){if(InstitutionalMenu.Close(Root))return true;return base.OnBackButtonPressed();}
}

public sealed class AccountPage : InstitutionalPage
{
    private readonly VerticalStackLayout _details=new(){Spacing=10};private bool _loaded;
    public AccountPage(MobileProfile p):base(p,"Mi cuenta")
    {
        Body.Children.Add(Ui.Card(_details));Body.Children.Add(Ui.Button("Actualizar perfil",async()=>await Load()));Body.Children.Add(Ui.Button("Cerrar sesión",async()=>await Logout(),false));
    }
    protected override async void OnAppearing(){base.OnAppearing();await Load();}
    private Task Load()=>RunAsync(async()=>{var p=await ApiService.Shared.ProfileAsync();_details.Children.Clear();_details.Children.Add(Ui.Text(p.User.Name,22,true));_details.Children.Add(Ui.Text(p.User.Email,14,false,Ui.Muted));_details.Children.Add(Ui.Text(p.Role.DisplayName,15,true,Ui.Violet));_details.Children.Add(Ui.Text(p.DemoMode?"MODO DE PRUEBAS":"Cuenta institucional",12,p.DemoMode,p.DemoMode?Color.FromArgb("#A16207"):Ui.Muted));_details.Children.Add(Ui.Text("Permisos asignados",15,true));foreach(var permission in p.Permissions)_details.Children.Add(Ui.Text(permission,12));_loaded=true;});
    private async Task Logout(){if(Busy||!await DisplayAlertAsync("Cerrar sesión","¿Deseas cerrar la sesión de este dispositivo?","Cerrar sesión","Cancelar"))return;await RunAsync(async()=>{await ApiService.Shared.LogoutAsync();Ui.Login(this);});}
}
