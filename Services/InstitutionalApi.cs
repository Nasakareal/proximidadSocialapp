using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProximidadSocialApp.Services;

public sealed partial class ApiService
{
    public Task<JsonElement> GetModuleAsync(string endpoint) => ModuleRequestAsync(HttpMethod.Get, endpoint);

    public async Task<JsonElement> ModuleRequestAsync(HttpMethod method, string endpoint, JsonObject? payload = null)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.StartsWith('/') || Uri.TryCreate(endpoint, UriKind.Absolute, out _) || endpoint.Contains(".."))
            throw new InvalidOperationException("Ruta institucional inválida.");
        using var request = new HttpRequestMessage(method, endpoint);
        if (payload is not null)
            request.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
        var session = _token;
        Prepare(request, true);
        using var response = await Client.SendAsync(request);
        if (session != _token) throw new SessionExpiredException();
        if ((int)response.StatusCode == 422)
        {
            var validation = await ReadValidationAsync(response);
            throw new InvalidOperationException(validation.Errors.Count == 0 ? validation.Message : string.Join("\n", validation.Errors.Values));
        }
        EnsureSuccess(response, true);
        var body = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(body) && method != HttpMethod.Get) return default;
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("props", out var props)) root = props;
            return root.Clone();
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("El servidor no devolvió una respuesta JSON válida.");
        }
    }
}
