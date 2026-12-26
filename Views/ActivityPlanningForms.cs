using System.Text.Json;
using System.Text.Json.Nodes;
using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Views;

internal static class ActivityPlanningForms
{
    private static (string Value, string Label)[] Options(JsonElement data,string key, string current, bool optional=false)
    {
        var list = new List<(string Value,string Label)>();
        if(optional) list.Add(("0","Todos"));
        var rows = ModuleDetails.Child(data,key);
        if(rows.ValueKind == JsonValueKind.Array)
            foreach(var row in rows.EnumerateArray())
            {
                var id = ModulePage.Value(row,"id");
                if(ModuleDetails.Flag(row,"is_active") || id==current) list.Add((id,ModulePage.Value(row,"name")));
            }
        return list.ToArray();
    }
    private static (string Value,string Label)[] Cities(JsonElement data,bool optional)
    {
        var list=new List<(string Value,string Label)>();
        if(optional) list.Add(("","Todos"));
        var cities=ModuleDetails.Child(data,"municipalities");
        if(cities.ValueKind==JsonValueKind.Array)
            foreach(var city in cities.EnumerateArray()) if(city.ValueKind==JsonValueKind.String && city.GetString() is {} name) list.Add((name,name));
        return list.ToArray();
    }
    private static JsonElement Initial(JsonElement row, string defaults)
    {
        if(row.ValueKind==JsonValueKind.Object) return row;
        using var doc=JsonDocument.Parse(defaults); return doc.RootElement.Clone();
    }
    internal static Page Agenda(MobileProfile p,JsonElement data,JsonElement row,DateTime? selectedDay=null)
    {
        var id=ModuleDetails.Id(row);
        row=Initial(row,"{\"status\":\"programada\",\"scheduled_at\":\""+(selectedDay??DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd")+"T09:00\"}");
        var normalized = JsonNode.Parse(row.GetRawText())!.AsObject();
        var scheduled = ModulePage.Value(row,"scheduled_at");
        if(id>0 && DateTimeOffset.TryParse(scheduled,out var timestamp)) normalized["scheduled_at"]=timestamp.ToOffset(TimeSpan.FromHours(-6)).ToString("yyyy-MM-ddTHH:mm");
        using var normalizedDoc=JsonDocument.Parse(normalized.ToJsonString()); row=normalizedDoc.RootElement.Clone();
        var canCancel=ModuleDetails.Flag(data,"canCancelAgenda");
        var current=InstitutionalActivityState.Normalize(ModulePage.Value(row,"status"));
        var states=new List<(string,string)>();
        if(id==0) states.Add(("programada","Programada"));
        else if(current=="cancelada" && !canCancel) states.Add(("cancelada","Cancelada"));
        else
        {
            states.Add(("programada","Programada"));
            states.Add(("pospuesta","Pospuesta"));
            if(canCancel) states.Add(("cancelada","Cancelada"));
        }
        return new InstitutionalFormPage(p,id>0?"Editar agenda":"Programar actividad",id>0?$"activities/agenda/{id}":"activities/agenda",id>0?HttpMethod.Put:HttpMethod.Post,row,new JsonObject(),
            new("scheduled_at","Fecha y hora (AAAA-MM-DDTHH:mm)","text",true),
            new("status","Estado","text",true,states.ToArray()),
            new("sector_id","Sector","number",true,Options(data,"sectors",ModulePage.Value(row,"sector_id"))),
            new("activity_type_id","Tipo de actividad","number",true,Options(data,"types",ModulePage.Value(row,"activity_type_id"))),
            new("municipality","Municipio","text",true,Cities(data,false)),
            new("place","Lugar o institución","text",true),new("street","Calle"),new("street_number","Número exterior"),new("neighborhood","Colonia"),new("liaison","Enlace"),new("description","Descripción","text",true),new("agenda_note","Observaciones o motivo del cambio"));
    }
    internal static Page Goal(MobileProfile p,JsonElement data,JsonElement row,string year)
    {
        var id=ModuleDetails.Id(row);
        row=Initial(row,"{\"metric\":\"activities\",\"target\":1,\"start_date\":\""+year+"-01-01\",\"end_date\":\""+year+"-12-31\",\"sector_id\":0,\"activity_type_id\":0,\"municipality\":\"\"}");
        return new InstitutionalFormPage(p,id>0?"Editar meta":"Nueva meta",id>0?$"activities/goals/{id}":"activities/goals",id>0?HttpMethod.Put:HttpMethod.Post,row,new JsonObject(),
            new("title","Título","text",true),new("description","Descripción"),new("metric","Indicador","text",true,new[]{("activities","Actividades"),("attendees","Asistencias"),("children","Niños"),("students","Alumnos"),("municipalities","Municipios")}),new("target","Meta","number",true),new("start_date","Inicio (AAAA-MM-DD)","text",true),new("end_date","Fin (AAAA-MM-DD)","text",true),new("municipality","Municipio","text",false,Cities(data,true)),new("sector_id","Sector","number",false,Options(data,"sectors",ModulePage.Value(row,"sector_id"),true)),new("activity_type_id","Tipo de actividad","number",false,Options(data,"types",ModulePage.Value(row,"activity_type_id"),true)));
    }
}
