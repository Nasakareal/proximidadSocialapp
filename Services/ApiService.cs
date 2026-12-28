using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Services;

public sealed class SessionExpiredException : Exception { }

public sealed class ApiUnavailableException : InvalidOperationException
{
    public ApiUnavailableException() : base("El registro ya no está disponible para tu cuenta.") { }
}

public sealed class ApiForbiddenException : InvalidOperationException
{
    public ApiForbiddenException() : base("Acceso no autorizado.") { }
}

public sealed class ApiValidationException : InvalidOperationException
{
    public IReadOnlyDictionary<string, string> Errors { get; }

    public ApiValidationException(IReadOnlyDictionary<string, string> errors)
        : base("Verifica los datos ingresados.")
    {
        Errors = errors;
    }
}

public sealed partial class ApiService
{
    public static ApiService Shared { get; } = new();
    private const string TokenKey = "access_token";
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        BaseAddress = new Uri("https://proximidadsocial.com/api/v1/"),
        Timeout = TimeSpan.FromSeconds(25)
    };
    private string? _token;
    internal MobileProfile? SessionProfile { get; private set; }
    internal string? SessionToken => _token;
    private const string CachedProfileKey = "offline_profile_v1";
    internal static bool Offline => Connectivity.Current.NetworkAccess != NetworkAccess.Internet;
    internal static bool NetworkFailure(Exception e) => e is HttpRequestException or TaskCanceledException;
    private static string SessionHash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<MobileProfile> LoginAsync(string email, string password)
    {
        var deviceId = Preferences.Default.Get("device_id", "");
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            deviceId = Guid.NewGuid().ToString();
            Preferences.Default.Set("device_id", deviceId);
        }
        var device = new LoginRequest(email.Trim(), password, DeviceInfo.Current.Model, deviceId,
            DeviceInfo.Current.Platform.ToString().ToLowerInvariant(), AppInfo.Current.VersionString);
        using var request = new HttpRequestMessage(HttpMethod.Post, "login") { Content = JsonContent.Create(device, MobileJson.Default.LoginRequest) };
        var result = await SendAsync(request, MobileJson.Default.LoginResult, false);
        if (string.IsNullOrWhiteSpace(result.AccessToken)) throw new InvalidOperationException("Respuesta de sesión inválida.");
        _token = result.AccessToken;
        SessionProfile = null;
        SecureStorage.Default.Remove(CachedProfileKey);
        try
        {
            var profile = await ProfileAsync();
            await SecureStorage.Default.SetAsync(TokenKey, _token!);
            await PushEvents.RegisterIfNeededAsync();
            return profile;
        }
        catch
        {
            try { await LogoutAsync(); } catch { ClearSession(); }
            throw;
        }
    }
    public async Task<MobileProfile?> RestoreAsync(CancellationToken cancellationToken = default)
    {
        _token = await SecureStorage.Default.GetAsync(TokenKey);
        if (string.IsNullOrWhiteSpace(_token)) return null;
        try { if (Offline) throw new HttpRequestException(); var profile = await ProfileAsync(cancellationToken); await PushEvents.RegisterIfNeededAsync(); return profile; }
        catch (SessionExpiredException) { return null; }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested && NetworkFailure(e))
        {
            var raw = await SecureStorage.Default.GetAsync(CachedProfileKey);
            if (raw is null) throw;
            var cached = JsonSerializer.Deserialize(raw, MobileJson.Default.CachedMobileProfile);
            if (cached is null || cached.Profile.User.Id <= 0 || cached.VerifiedAt.AddDays(7) < DateTimeOffset.UtcNow || cached.SessionHash != SessionHash(_token!)) throw;
            SessionProfile = cached.Profile;
            return cached.Profile;
        }
    }
    public async Task<MobileProfile> ProfileAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "me");
        var session = _token;
        var profile = await SendAsync(request, MobileJson.Default.MobileProfile, true, cancellationToken);
        if (session != _token) throw new SessionExpiredException();
        SessionProfile = profile;
        try { await SecureStorage.Default.SetAsync(CachedProfileKey, JsonSerializer.Serialize(new CachedMobileProfile { Profile = profile, VerifiedAt = DateTimeOffset.UtcNow, SessionHash = SessionHash(session!) }, MobileJson.Default.CachedMobileProfile)); } catch { }
        return profile;
    }
    public async Task<DashboardResult> DashboardAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "dashboard");
        var result = await SendAsync(request, MobileJson.Default.DashboardResult, true);
        foreach (var post in result.Feed.Posts) InstitutionalActivityState.RequireCompleted("dashboard", post.Status, post.Id);
        return result;
    }
    public async Task<FeedPage> FeedAsync(string cursor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "dashboard/feed") { Content = JsonContent.Create(new FeedRequest(cursor), MobileJson.Default.FeedRequest) };
        var result = await SendAsync(request, MobileJson.Default.FeedPage, true);
        foreach (var post in result.Posts) InstitutionalActivityState.RequireCompleted("dashboard/feed", post.Status, post.Id);
        return result;
    }
    public async Task LogoutAsync()
    {
        if (string.IsNullOrEmpty(_token)) { ClearSession(); return; }
        using var request = new HttpRequestMessage(HttpMethod.Post, "logout");
        Prepare(request, true);
        using var response = await Client.SendAsync(request);
        if (response.StatusCode != HttpStatusCode.Unauthorized) EnsureSuccess(response, true);
        ClearSession();
    }
    internal void ForgetSession() => ClearSession();
    private void ClearSession()
    {
        _token = null;
        SessionProfile = null;
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(CachedProfileKey);
        PushEvents.ForgetRegistration();
        PendingSyncScheduler.Cancel();
    }
    private void Prepare(HttpRequestMessage request, bool authenticated)
    {
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.CacheControl = new CacheControlHeaderValue { NoStore = true };
        if (!authenticated) return;
        if (string.IsNullOrEmpty(_token)) throw new SessionExpiredException();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
    }
    private async Task<T> SendAsync<T>(HttpRequestMessage request, JsonTypeInfo<T> type, bool authenticated, CancellationToken cancellationToken = default) where T : class
    {
        var session = _token;
        Prepare(request, authenticated);
        using var response = await Client.SendAsync(request, cancellationToken);
        if (authenticated && session != _token) throw new SessionExpiredException();
        if ((int)response.StatusCode == 422)
            throw await ReadValidationAsync(response);
        EnsureSuccess(response, authenticated);
        return await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new InvalidOperationException("Respuesta del servidor inválida.");
    }
    private static async Task<ApiValidationException> ReadValidationAsync(HttpResponseMessage response)
    {
        var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("errors", out var fields) &&
                fields.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in fields.EnumerateObject())
                {
                    string? message = field.Value.ValueKind switch
                    {
                        JsonValueKind.String => field.Value.GetString(),
                        JsonValueKind.Array => string.Join(" ", field.Value.EnumerateArray()
                            .Where(item => item.ValueKind == JsonValueKind.String)
                            .Select(item => item.GetString())),
                        _ => null
                    };
                    if (!string.IsNullOrWhiteSpace(message)) errors[field.Name] = message;
                }
            }
        }
        catch (JsonException) { }
        return new ApiValidationException(errors);
    }

    private void EnsureSuccess(HttpResponseMessage response, bool authenticated)
    {
        if (response.IsSuccessStatusCode) return;
        if (authenticated && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            ClearSession();
            throw new SessionExpiredException();
        }
        if (authenticated && response.StatusCode == HttpStatusCode.Forbidden) throw new ApiForbiddenException();
        if (authenticated && response.StatusCode == HttpStatusCode.NotFound) throw new ApiUnavailableException();
        if ((int)response.StatusCode is 408 or 429 or >= 500)
            throw new HttpRequestException("El servidor no está disponible temporalmente.", null, response.StatusCode);
        throw new InvalidOperationException((int)response.StatusCode switch
        {
            401 => "Correo o contraseña incorrectos.",
            403 => "Acceso no autorizado.",
            422 => "Verifica los datos ingresados.",
            429 => "Demasiados intentos. Intenta más tarde.",
            _ => $"No se pudo completar la solicitud ({(int)response.StatusCode})."
        });
    }
    public static string ErrorMessage(Exception error) => error switch
    {
        HttpRequestException => "No se pudo conectar con el servidor.",
        TaskCanceledException => "El servidor tardó demasiado en responder.",
        SessionExpiredException => "Tu sesión terminó. Inicia sesión nuevamente.",
        InvalidOperationException => error.Message,
        _ => "No se pudo completar la operación. Intenta nuevamente."
    };
}
