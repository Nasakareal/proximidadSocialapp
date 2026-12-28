using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;
using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Services;

public sealed partial class ApiService
{
    private async Task<T> GetAsync<T>(string path, JsonTypeInfo<T> type) where T:class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        return await SendAsync(request, type, true);
    }
    private async Task<T> WriteAsync<T,U>(HttpMethod method, string path, U value, JsonTypeInfo<U> input, JsonTypeInfo<T> output, CancellationToken cancellationToken = default) where T:class
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(value, input) };
        return await SendAsync(request, output, true, cancellationToken);
    }
    public async Task<ActivityPageResult> ActivitiesAsync(long before=0)
    {
        var result = await GetAsync(before>0?$"activities?before={before}":"activities", MobileJson.Default.ActivityPageResult);
        foreach (var activity in result.Activities) InstitutionalActivityState.RequireCompleted("activities", activity.Status, activity.Id);
        return result;
    }
    public async Task<ActivityDetailResult> ActivityAsync(long id)
    {
        var result = await GetAsync($"activities/{id}", MobileJson.Default.ActivityDetailResult);
        InstitutionalActivityState.RequireCompleted($"activities/{id}", result.Activity.Status, id);
        return result;
    }
    public Task<ActivitySaved> CompleteActivityAsync(ActivityInput form,long id) => WriteAsync(HttpMethod.Put,$"activities/agenda/{id}/complete",form,MobileJson.Default.ActivityInput,MobileJson.Default.ActivitySaved);
    public Task<ActivitySaved> SaveActivityAsync(ActivityInput form,long id=0) => WriteAsync(id>0?HttpMethod.Put:HttpMethod.Post,id>0?$"activities/{id}":"activities",form,MobileJson.Default.ActivityInput,MobileJson.Default.ActivitySaved);
    internal Task<ActivitySaved> SendLocalActivityAsync(MobileProfile owner, ActivityInput input, CancellationToken cancellationToken)
    {
        if (SessionProfile?.User.Id != owner.User.Id || SessionProfile.DemoMode != owner.DemoMode || string.IsNullOrWhiteSpace(input.ClientUuid)) throw new SessionExpiredException();
        return WriteAsync(HttpMethod.Post, "activities", input, MobileJson.Default.ActivityInput, MobileJson.Default.ActivitySaved, cancellationToken);
    }
    public Task<ActivitySaved> DeleteActivityAsync(long id,string reason) => WriteAsync(HttpMethod.Delete,$"activities/{id}",new DeleteInput(reason),MobileJson.Default.DeleteInput,MobileJson.Default.ActivitySaved);
    public Task<GeoAddress> GeocodeAsync(double latitude,double longitude) => WriteAsync(HttpMethod.Post,"activities/reverse-geocode",new GeoInput(latitude,longitude),MobileJson.Default.GeoInput,MobileJson.Default.GeoAddress);
    public Task<MapConfig> CatalogsAsync() => GetAsync("catalogs",MobileJson.Default.MapConfig);
    public Task<MapConfig> MapConfigAsync() => GetAsync("activities/map",MobileJson.Default.MapConfig);
    public async Task<MapResult> MapPointsAsync(string municipality="")
    {
        var result = await GetAsync("activities/map/points?south=17.8&north=21.0&west=-104&east=-99.8&status=realizada" + (municipality.Length>0?"&municipality="+Uri.EscapeDataString(municipality):""),MobileJson.Default.MapResult);
        foreach (var point in result.Points) InstitutionalActivityState.RequireCompleted("activities/map/points", point.Status, point.Id);
        return result;
    }
    public Task<PhotoPageResult> PhotosAsync(long id,long before=0) => GetAsync($"activities/{id}/photos"+(before>0?$"?before={before}":""),MobileJson.Default.PhotoPageResult);
    public Task<PhotoItem> UploadAsync(long id,byte[] data, CancellationToken cancellationToken = default) => WriteAsync(HttpMethod.Post,$"activities/{id}/photos",new PhotoInput(Convert.ToBase64String(data)),MobileJson.Default.PhotoInput,MobileJson.Default.PhotoItem,cancellationToken);
    public async Task<byte[]> PhotoAsync(long activityId,long photoId,bool thumbnail=true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,$"activities/{activityId}/photos/{photoId}"+(thumbnail?"?thumbnail=1":""));
        Prepare(request,true);
        request.Headers.Accept.Clear();
        request.Headers.Accept.ParseAdd("image/jpeg");
        using var response=await Client.SendAsync(request);
        EnsureSuccess(response,true);
        if(response.Content.Headers.ContentType?.MediaType!="image/jpeg") throw new InvalidOperationException("Fotografía no disponible.");
        return await response.Content.ReadAsByteArrayAsync();
    }
}
