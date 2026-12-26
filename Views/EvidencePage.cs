using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;
#if ANDROID || IOS
using Microsoft.Maui.Graphics.Platform;
#endif

namespace ProximidadSocialApp.Views;

public sealed class EvidencePage : InstitutionalPage
{
    private readonly long _activity;private readonly VerticalStackLayout _gallery=new(){Spacing=12};private readonly Button _more;private long _before;private bool _loaded;
    public EvidencePage(MobileProfile p,long activity,bool canEdit):base(p,"Evidencia fotográfica")
    {
        _activity=activity;Body.Children.Add(Ui.Text($"Folio {activity:D6}",13,true,Ui.Violet));Body.Children.Add(Ui.Button("Volver",async()=>{if(!Busy)await Navigation.PopAsync();},false));

        Body.Children.Add(Ui.Button("Actualizar",async()=>await Load(true),false));Body.Children.Add(_gallery);_more=Ui.Button("Cargar más fotografías",async()=>await Load(false),false);_more.IsVisible=false;Body.Children.Add(_more);
    }
    protected override async void OnAppearing(){base.OnAppearing();await Load(true);}
    private Task Load(bool reset)=>RunAsync(()=>LoadInner(reset));
    private async Task LoadInner(bool reset)
    {
        if(reset){_gallery.Children.Clear();_before=0;_more.IsVisible=false;SetCreateAction("Agregar evidencia fotográfica",null);}else if(_before==0)return;
        var activity=(await ApiService.Shared.ActivityAsync(_activity)).Activity;
        if(!Ui.CanViewRow(Profile,activity))throw new ApiForbiddenException();
        SetCreateAction("Agregar evidencia fotográfica",Ui.CanEditRow(Profile,activity)?ChoosePhotoAsync:null);
        var page=await ApiService.Shared.PhotosAsync(_activity,_before);var previous=_before;_before=page.NextBefore==previous?0:page.NextBefore;
        if(page.Photos.Count==0&&reset)_gallery.Children.Add(Ui.Text("No hay fotografías registradas.",13,false,Ui.Muted));
        foreach(var item in page.Photos){var card=Ui.Stack(Ui.Text($"Evidencia {item.Id}",12,true,Ui.Violet));var image=new Image{HeightRequest=180,Aspect=Aspect.AspectFit,BackgroundColor=Ui.Background};card.Children.Add(image);card.Children.Add(Ui.Button("Ampliar fotografía",async()=>{if(!Busy)await Navigation.PushAsync(new FullPhotoPage(Profile,_activity,item.Id));},false));_gallery.Children.Add(Ui.Card(card));try{var bytes=await ApiService.Shared.PhotoAsync(_activity,item.Id);image.Source=ImageSource.FromStream(()=>new MemoryStream(bytes,false));}catch(SessionExpiredException){throw;}catch{card.Children.Add(Ui.Text("No se pudo cargar la miniatura.",12,false,Ui.Muted));}}
        _more.IsVisible=_before>0;_loaded=true;
    }
    private async Task ChoosePhotoAsync()
    {
        var choice = await DisplayActionSheetAsync("Agregar evidencia", "Cancelar", null, "Tomar fotografía", "Seleccionar fotografía");
        if (choice == "Tomar fotografía") await Upload(true);
        else if (choice == "Seleccionar fotografía") await Upload(false);
    }
    private Task Upload(bool camera)=>RunAsync(async()=>{
#if ANDROID || IOS
        var current=(await ApiService.Shared.ActivityAsync(_activity)).Activity;
        if(!Ui.CanEditRow(Profile,current))throw new ApiForbiddenException();
        var options=new MediaPickerOptions{MaximumWidth=1600,MaximumHeight=1600,CompressionQuality=85,RotateImage=true,PreserveMetaData=false};
        FileResult? file;
        if(camera){if(!MediaPicker.Default.IsCaptureSupported)throw new InvalidOperationException("La cámara no está disponible.");file=await MediaPicker.Default.CapturePhotoAsync(options);}else{var files=await MediaPicker.Default.PickPhotosAsync(options);file=files.FirstOrDefault();}
        if(file is null)return;using var stream=await file.OpenReadAsync();using var source=PlatformImage.FromStream(stream);if(source is null)throw new InvalidOperationException("No se pudo leer la fotografía.");byte[]? result=null;
        foreach(var size in new[]{1600,1280,960}){using var reduced=source.Width>size||source.Height>size?source.Downsize(size):null;foreach(var quality in new[]{0.82f,0.65f,0.5f}){using var output=new MemoryStream();(reduced??source).Save(output,Microsoft.Maui.Graphics.ImageFormat.Jpeg,quality);if(output.Length>0&&output.Length<=700*1024){result=output.ToArray();break;}}if(result is not null)break;}
        if(result is null)throw new InvalidOperationException("No se pudo comprimir la fotografía a 700 KB.");await ApiService.Shared.UploadAsync(_activity,result);await LoadInner(true);Status("Fotografía enviada correctamente.");
#else
        await Task.CompletedTask;throw new InvalidOperationException("La captura de evidencias está disponible en Android e iOS.");
#endif
    });
}
public sealed class FullPhotoPage : InstitutionalPage
{
    private readonly long _activity,_photo;private readonly Image _image=new(){HeightRequest=450,Aspect=Aspect.AspectFit,BackgroundColor=Colors.Black};
    public FullPhotoPage(MobileProfile p,long activity,long photo):base(p,"Evidencia fotográfica"){_activity=activity;_photo=photo;Body.Children.Add(Ui.Button("Volver",async()=>{if(!Busy)await Navigation.PopAsync();},false));Body.Children.Add(_image);}
    protected override async void OnAppearing(){base.OnAppearing();await RunAsync(async()=>{var bytes=await ApiService.Shared.PhotoAsync(_activity,_photo,false);_image.Source=ImageSource.FromStream(()=>new MemoryStream(bytes,false));});}
    protected override void OnDisappearing(){_image.Source=null;base.OnDisappearing();}
}
