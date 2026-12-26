using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private string _email = "", _password = "", _status = "";
    private bool _isBusy;
    private bool _restoreAttempted;
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<MobileProfile>? SignedIn;
    public string Email { get => _email; set { _email = value; Notify(); } }
    public string Password { get => _password; set { _password = value; Notify(); } }
    public string Status { get => _status; set { _status = value; Notify(); } }
    public bool IsBusy { get => _isBusy; private set { _isBusy = value; Notify(); Notify(nameof(CanLogin)); } }
    public bool CanLogin => !IsBusy;
    public ICommand LoginCommand { get; }
    public ICommand RestoreCommand { get; }
    public LoginViewModel()
    {
        LoginCommand = new Command(async () => await LoginAsync());
        RestoreCommand = new Command(async () => await RestoreAsync(true));
    }
    public async Task RestoreAsync(bool retry = false)
    {
        if (IsBusy || (_restoreAttempted && !retry)) return;
        _restoreAttempted = true;
        IsBusy = true;
        try
        {
            var profile = await ApiService.Shared.RestoreAsync();
            if (profile is not null) SignedIn?.Invoke(profile);
            else Status = "";
        }
        catch (Exception error) { Status = ApiService.ErrorMessage(error); }
        finally { IsBusy = false; }
    }
    private async Task LoginAsync()
    {
        if (IsBusy) return;
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Password)) { Status = "Ingresa tu correo y contraseña."; return; }
        IsBusy = true;
        Status = "Verificando credenciales…";
        try
        {
            var profile = await ApiService.Shared.LoginAsync(Email, Password);
            Password = "";
            Status = "";
            SignedIn?.Invoke(profile);
        }
        catch (Exception error) { Status = ApiService.ErrorMessage(error); }
        finally { Password = ""; IsBusy = false; }
    }
    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
