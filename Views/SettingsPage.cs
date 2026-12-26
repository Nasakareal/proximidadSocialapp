using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;
using System.Text.Json;

namespace ProximidadSocialApp.Views;

public sealed class SettingsPage : InstitutionalPage
{
    private readonly VerticalStackLayout _sections = new()
    {
        Spacing = 14
    };

    private bool _loaded;
    private JsonElement _settings;

    public SettingsPage(MobileProfile profile)
        : base(profile, "Configuración")
    {
        Body.Children.Add(
            Ui.Text(
                "Preferencias y administración institucional",
                13,
                false,
                Ui.Muted
            )
        );

        Body.Children.Add(_sections);

        Body.Children.Add(
            Ui.Button(
                "Actualizar permisos",
                async () => await LoadAsync(),
                false
            )
        );

        Render(profile);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadAsync();
    }

    private Task LoadAsync() => RunAsync(async () =>
    {
        var current = await ApiService.Shared.ProfileAsync();

        _settings = !current.DemoMode && Ui.Has(current, "configuracion.ver")
            ? await ApiService.Shared.GetModuleAsync("settings")
            : default;

        Render(current);

        _loaded = true;
    });

    private bool Grant(string key)
    {
        return _settings.ValueKind == JsonValueKind.Object &&
            _settings.TryGetProperty(key, out var value) &&
            value.ValueKind == JsonValueKind.True;
    }

    private Button ModuleLink(string title, Func<Page> target)
    {
        return Ui.Button(
            title,
            async () =>
            {
                if (!Busy)
                    await Navigation.PushAsync(target());
            },
            false
        );
    }

    private void Render(MobileProfile profile)
    {
        _sections.Children.Clear();

        _sections.Children.Add(
            Ui.Card(
                Ui.Stack(
                    Ui.Text("Mi cuenta", 17, true),
                    Ui.Text(profile.User.Name, 15, true),
                    Ui.Text(
                        profile.Role.DisplayName,
                        13,
                        false,
                        Ui.Violet
                    ),
                    ModuleLink(
                        "Consultar perfil y permisos",
                        () => new AccountPage(profile)
                    )
                )
            )
        );

        if (!profile.DemoMode && Ui.Has(profile, "configuracion.ver"))
        {
            var resources = Ui.Stack(
                Ui.Text("Recursos institucionales", 17, true),
                Ui.Text(
                    "Administración de recursos humanos y materiales.",
                    13,
                    false,
                    Ui.Muted
                )
            );

            if (Grant("canViewPersonal") && Ui.CanOpenModule(profile,"personal"))
            {
                resources.Children.Add(
                    ModuleLink(
                        "Personal",
                        () => InstitutionalModules.Personal(profile)
                    )
                );
            }

            if (Grant("canViewPatrullas") && Ui.CanOpenModule(profile,"patrols"))
            {
                resources.Children.Add(
                    ModuleLink(
                        "Patrullas",
                        () => InstitutionalModules.Patrols(profile)
                    )
                );
            }

            if (Grant("canViewArmamentos") && Ui.CanOpenModule(profile,"weapons"))
            {
                resources.Children.Add(
                    ModuleLink(
                        "Armamento",
                        () => InstitutionalModules.Weapons(profile)
                    )
                );
            }

            if (resources.Children.Count > 2)
                _sections.Children.Add(Ui.Card(resources));

            var administration = Ui.Stack(
                Ui.Text("Administración del sistema", 17, true),
                Ui.Text(
                    "Gestión de usuarios y control de acceso.",
                    13,
                    false,
                    Ui.Muted
                )
            );

            if (Grant("canViewUsers") && Ui.CanOpenModule(profile,"users"))
            {
                administration.Children.Add(
                    ModuleLink(
                        "Usuarios",
                        () => InstitutionalModules.Users(profile)
                    )
                );
            }

            if (Grant("canViewRoles") && Ui.CanOpenModule(profile,"roles"))
            {
                administration.Children.Add(
                    ModuleLink(
                        "Roles",
                        () => InstitutionalModules.Roles(profile)
                    )
                );
            }

            if (Grant("canViewRoles") && Ui.IsAdmin(profile))
            {
                administration.Children.Add(
                    ModuleLink(
                        "Permisos",
                        () => InstitutionalModules.Permissions(profile)
                    )
                );
            }

            if (administration.Children.Count > 2)
                _sections.Children.Add(Ui.Card(administration));

            if (Grant("canViewActivityCatalogs") && Ui.CanOpenModule(profile,"sectors"))
            {
                _sections.Children.Add(
                    Ui.Card(
                        Ui.Stack(
                            Ui.Text("Catálogos", 17, true),
                            Ui.Text(
                                "Configuración de catálogos institucionales.",
                                13,
                                false,
                                Ui.Muted
                            ),
                            ModuleLink(
                                "Sectores",
                                () => InstitutionalModules.Sectors(profile)
                            ),
                            ModuleLink(
                                "Tipos de actividad",
                                () => InstitutionalModules.ActivityTypes(profile)
                            )
                        )
                    )
                );
            }
        }

        if (Ui.CanView(profile))
        {
            _sections.Children.Add(
                Ui.Card(
                    Ui.Stack(
                        Ui.Text("Catálogos operativos", 17, true),
                        Ui.Text(
                            "Consulta los sectores, tipos de actividad y municipios disponibles.",
                            13,
                            false,
                            Ui.Muted
                        ),
                        ModuleLink(
                            "Consultar catálogos",
                            () => new MobileCatalogPage(profile)
                        )
                    )
                )
            );
        }

        _sections.Children.Add(
            Ui.Card(
                Ui.Stack(
                    Ui.Text("Aplicación y dispositivo", 17, true),
                    Ui.Text(
                        $"Versión {AppInfo.Current.VersionString} · Compilación {AppInfo.Current.BuildString}",
                        13
                    ),
                    Ui.Text(
                        $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}",
                        13
                    ),
                    Ui.Text(
                        $"{DeviceInfo.Current.Platform} {DeviceInfo.Current.VersionString}",
                        13,
                        false,
                        Ui.Muted
                    ),
                    Ui.Text(
                        "Comunicación mediante HTTPS. Acceso exclusivo para personal autorizado.",
                        12,
                        false,
                        Ui.Muted
                    )
                )
            )
        );
    }
}

public sealed class MobileCatalogPage : InstitutionalPage
{
    private readonly VerticalStackLayout _items = new()
    {
        Spacing = 12
    };

    private bool _loaded;

    public MobileCatalogPage(MobileProfile profile)
        : base(profile, "Catálogos operativos")
    {
        Body.Children.Add(
            Ui.Text(
                "Consulta de catálogos institucionales",
                13,
                false,
                Ui.Muted
            )
        );

        Body.Children.Add(
            Ui.Button(
                "Volver",
                async () =>
                {
                    if (!Busy)
                        await Navigation.PopAsync();
                },
                false
            )
        );

        Body.Children.Add(
            Ui.Button(
                "Actualizar",
                async () => await LoadAsync(),
                false
            )
        );

        Body.Children.Add(_items);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadAsync();
    }

    private Task LoadAsync() => RunAsync(async () =>
    {
        var catalog = await ApiService.Shared.CatalogsAsync();

        _items.Children.Clear();

        AddGroup(
            "Sectores",
            catalog.Sectors.Select(item => item.Name)
        );

        AddGroup(
            "Tipos de actividad",
            catalog.Types.Select(item => item.Name)
        );

        AddGroup(
            "Municipios",
            catalog.Municipalities
        );

        _loaded = true;
    });

    private void AddGroup(string title, IEnumerable<string> names)
    {
        var stack = Ui.Stack(
            Ui.Text(title, 17, true)
        );

        foreach (var name in names)
            stack.Children.Add(Ui.Text(name, 13));

        _items.Children.Add(Ui.Card(stack));
    }
}