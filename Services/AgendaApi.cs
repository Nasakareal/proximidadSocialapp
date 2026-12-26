using System.Text.Json;
using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Services;

public sealed partial class ApiService
{
    public async Task<AgendaResult> AgendaAsync()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "activities/agenda"
        );

        Prepare(request, true);

        using var response = await Client.SendAsync(request);

        EnsureSuccess(response, true);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        var root = document.RootElement;

        if (root.TryGetProperty("props", out var props))
            root = props;

        if (!root.TryGetProperty("activities", out _))
            throw new InvalidOperationException(
                "La respuesta de agenda tiene un formato inesperado."
            );

        return root.Deserialize(MobileJson.Default.AgendaResult)
            ?? throw new InvalidOperationException(
                "No se pudo interpretar la agenda."
            );
    }
}