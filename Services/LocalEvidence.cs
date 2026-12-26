using Microsoft.Maui.Storage;
using Microsoft.Maui.Media;
using System.Security.Cryptography;
using System.Text;
using ProximidadSocialApp.Models;
#if ANDROID || IOS
using Microsoft.Maui.Graphics.Platform;
#endif

namespace ProximidadSocialApp.Services;

internal static class LocalEvidence
{
    private static readonly SemaphoreSlim KeyGate = new(1,1);
    private static string KeyName(MobileProfile p) => $"activity_evidence_key_v1_{p.User.Id}_{p.DemoMode}";
    private static string PathFor(MobileProfile p, string uuid)
    {
        if (!Guid.TryParseExact(uuid, "D", out _)) throw new InvalidOperationException("Identificador de evidencia inválido.");
        var folder = Path.Combine(FileSystem.AppDataDirectory, "activity-evidence", $"{p.User.Id}_{p.DemoMode}");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, uuid + ".enc");
    }
    private static async Task<byte[]> KeyAsync(MobileProfile p, bool create)
    {
        await KeyGate.WaitAsync();
        try
        {
            var stored = await SecureStorage.Default.GetAsync(KeyName(p));
            if (stored is not null) return Convert.FromBase64String(stored);
            if (!create) throw new InvalidOperationException("No está disponible la clave de la evidencia local.");
            var key = RandomNumberGenerator.GetBytes(32);
            await SecureStorage.Default.SetAsync(KeyName(p), Convert.ToBase64String(key));
            return key;
        }
        finally { KeyGate.Release(); }
    }
    internal static async Task<string> StoreAsync(MobileProfile p, byte[] image)
    {
        var uuid = Guid.NewGuid().ToString("D"); var key = await KeyAsync(p,true);
        var nonce = RandomNumberGenerator.GetBytes(12); var tag = new byte[16]; var cipher = new byte[image.Length];
        using (var aes = new AesGcm(key,16)) aes.Encrypt(nonce,image,cipher,tag,Encoding.UTF8.GetBytes($"{p.User.Id}:{p.DemoMode}:{uuid}"));
        var path = PathFor(p,uuid); var packed = new byte[28+cipher.Length];
        Buffer.BlockCopy(nonce,0,packed,0,12); Buffer.BlockCopy(tag,0,packed,12,16); Buffer.BlockCopy(cipher,0,packed,28,cipher.Length);
        await File.WriteAllBytesAsync(path + ".tmp",packed); File.Move(path+".tmp",path);
        return uuid;
    }
    internal static async Task<byte[]> ReadAsync(MobileProfile p,string uuid)
    {
        var packed = await File.ReadAllBytesAsync(PathFor(p,uuid)); if(packed.Length<29 || packed.Length>700*1024+28) throw new InvalidOperationException("Evidencia local inválida.");
        var key=await KeyAsync(p,false);var bytes=new byte[packed.Length-28];
        using(var aes=new AesGcm(key,16)) aes.Decrypt(packed.AsSpan(0,12),packed.AsSpan(28),packed.AsSpan(12,16),bytes,Encoding.UTF8.GetBytes($"{p.User.Id}:{p.DemoMode}:{uuid}"));
        return bytes;
    }
    internal static void Delete(MobileProfile p,string uuid) { try { File.Delete(PathFor(p,uuid)); } catch {} }
    internal static async Task<byte[]?> CaptureAsync(bool camera)
    {
#if ANDROID || IOS
        var options=new MediaPickerOptions{MaximumWidth=1600,MaximumHeight=1600,CompressionQuality=85,RotateImage=true,PreserveMetaData=false};
        FileResult? file;
        if(camera){if(!MediaPicker.Default.IsCaptureSupported)throw new InvalidOperationException("La cámara no está disponible.");file=await MediaPicker.Default.CapturePhotoAsync(options);}else{var files=await MediaPicker.Default.PickPhotosAsync(options);file=files.FirstOrDefault();}
        if(file is null)return null;
        using var stream=await file.OpenReadAsync();using var source=PlatformImage.FromStream(stream);if(source is null)throw new InvalidOperationException("No se pudo leer la fotografía.");
        foreach(var size in new[]{1600,1280,960}){using var reduced=source.Width>size||source.Height>size?source.Downsize(size):null;foreach(var quality in new[]{0.82f,0.65f,0.5f}){using var output=new MemoryStream();(reduced??source).Save(output,Microsoft.Maui.Graphics.ImageFormat.Jpeg,quality);if(output.Length>0&&output.Length<=700*1024)return output.ToArray();}}
        throw new InvalidOperationException("No se pudo comprimir la fotografía.");
#else
        await Task.CompletedTask;throw new InvalidOperationException("La captura fotográfica está disponible en Android e iOS.");
#endif
    }
}
