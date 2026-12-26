using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Views;

internal static class InstitutionalModules
{
    public static ModulePage CitizenAttention(MobileProfile p) =>
        new(
            p,
            "citizen",
            "Atención ciudadana",
            "citizen-attention/list?intake=all",
            "rows",
            30,
            ("id", "Identificador"),
            ("status", "Estado"),
            ("category", "Categoría"),
            ("bot_stage", "Etapa de atención"),
            ("updated", "Última actualización")
        );

    public static ModulePage GenderCases(MobileProfile p) =>
        new(
            p,
            "gender",
            "Atención a la violencia de género contra la mujer",
            "gender-cases/list",
            "rows",
            50,
            ("folio", "Folio"),
            ("status", "Estado"),
            ("urgency", "Valoración de riesgo"),
            ("source", "Origen"),
            ("updated", "Última actualización")
        );

    public static ModulePage Personal(MobileProfile p) =>
        new(
            p,
            "personal",
            "Personal",
            "settings/personal/list?archived=0",
            "rows",
            25,
            ("grado", "Grado"),
            ("nombre", "Nombre"),
            ("ap_paterno", "Apellido paterno"),
            ("ap_materno", "Apellido materno"),
            ("puesto", "Puesto"),
            ("area", "Área"),
            ("turno", "Turno"),
            ("estatus", "Estatus")
        );

    public static ModulePage Patrols(MobileProfile p) =>
        new(
            p,
            "patrols",
            "Patrullas",
            "settings/patrullas/list",
            "rows",
            25,
            ("numero_economico", "Número económico"),
            ("tipo", "Tipo de vehículo"),
            ("marca", "Marca"),
            ("modelo", "Modelo"),
            ("linea", "Línea"),
            ("placas", "Placas"),
            ("activa", "Activa")
        );

    public static ModulePage Weapons(MobileProfile p) =>
        new(
            p,
            "weapons",
            "Armamento",
            "settings/armamentos/list",
            "rows",
            25,
            ("matricula", "Matrícula"),
            ("tipo", "Tipo"),
            ("clase", "Clase"),
            ("marca", "Marca"),
            ("modelo", "Modelo"),
            ("calibre", "Calibre"),
            ("estatus", "Estatus")
        );

    public static ModulePage Users(MobileProfile p) =>
        new(
            p,
            "users",
            "Usuarios",
            "settings/users",
            "users",
            0,
            ("name", "Nombre"),
            ("email", "Correo electrónico"),
            ("role_names", "Rol")
        );

    public static ModulePage Roles(MobileProfile p) =>
        new(
            p,
            "roles",
            "Roles",
            "settings/roles",
            "records",
            0,
            ("display_name", "Rol"),
            ("description", "Descripción"),
            ("assigned_count", "Asignaciones"),
            ("is_active", "Activo")
        );

    public static ModulePage Permissions(MobileProfile p) =>
        new(
            p,
            "permissions",
            "Permisos",
            "settings/permissions",
            "records",
            0,
            ("display_name", "Permiso"),
            ("name", "Identificador"),
            ("module", "Módulo")
        );

    public static ModulePage Sectors(MobileProfile p) =>
        new(
            p,
            "sectors",
            "Sectores",
            "settings/activity-catalogs",
            "sectors",
            0,
            ("name", "Sector"),
            ("assigned_count", "Asignaciones"),
            ("is_active", "Activo")
        );

    public static ModulePage ActivityTypes(MobileProfile p) =>
        new(
            p,
            "types",
            "Tipos de actividad",
            "settings/activity-catalogs",
            "types",
            0,
            ("name", "Tipo de actividad"),
            ("assigned_count", "Asignaciones"),
            ("is_active", "Activo")
        );
}