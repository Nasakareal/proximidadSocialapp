using ProximidadSocialApp.Models;
using ProximidadSocialApp.Services;

namespace ProximidadSocialApp.Views;

internal static class InstitutionalMenu
{
    private const string Marker = "institutional-drawer";
    private static readonly Color Lavender = Color.FromArgb("#C4A9E0");
    private static readonly Color Pale = Color.FromArgb("#CBD5E1");

    private sealed class Drawer : Grid
    {
        public BoxView Shade { get; } = new() { Color = Colors.Black, Opacity = 0 };
        public Grid Panel { get; } = new();
        public double Distance { get; }
        public bool Closing { get; set; }
        public bool Opening { get; set; } = true;
        public Task OpenTask { get; set; } = Task.CompletedTask;

        public Drawer(Grid root, bool right)
        {
            var width = Math.Min(320, Math.Max(1, (root.Width > 0 ? root.Width : 360) - 40));
            Distance = right ? width : -width;
            AutomationId = Marker;
            ZIndex = 100;
            IsClippedToBounds = true;
            HorizontalOptions = LayoutOptions.Fill;
            VerticalOptions = LayoutOptions.Fill;
            Panel.WidthRequest = width;
            Panel.HorizontalOptions = right ? LayoutOptions.End : LayoutOptions.Start;
            Panel.VerticalOptions = LayoutOptions.Fill;
            Panel.BackgroundColor = Ui.Ink;
            Panel.TranslationX = Distance;
            Panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
            Panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Children.Add(Shade);
            Children.Add(Panel);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Close(root);
            Shade.GestureRecognizers.Add(tap);
        }
    }

    private static Drawer? Find(Grid root) => root.Children.OfType<Drawer>().FirstOrDefault();

    public static bool Close(Grid root)
    {
        var drawer = Find(root);
        if (drawer is null) return false;
        _ = DismissAsync(root, drawer);
        return true;
    }

    private static async Task OpenAsync(Drawer drawer)
    {
        try
        {
            await Task.WhenAll(drawer.Panel.TranslateToAsync(0, 0, 240, Easing.CubicOut), drawer.Shade.FadeToAsync(0.44, 240, Easing.CubicOut));
        }
        finally { drawer.Opening = false; }
    }

    private static async Task DismissAsync(Grid root, Drawer drawer)
    {
        if (drawer.Closing) return;
        drawer.Closing = true;
        try
        {
            await drawer.OpenTask;
            await Task.WhenAll(drawer.Panel.TranslateToAsync(drawer.Distance, 0, 200, Easing.CubicIn), drawer.Shade.FadeToAsync(0, 200, Easing.CubicIn));
        }
        finally { root.Children.Remove(drawer); }
    }

    private static void Attach(Grid root, Drawer drawer)
    {
        Grid.SetRowSpan(drawer, Math.Max(1, root.RowDefinitions.Count));
        Grid.SetColumnSpan(drawer, Math.Max(1, root.ColumnDefinitions.Count));
        root.Children.Add(drawer);
        drawer.OpenTask = OpenAsync(drawer);
    }

    private static Grid Heading(Grid root, string eyebrow, string title)
    {
        var header = new Grid { Padding = new Thickness(20, 22, 12, 18), ColumnSpacing = 10, ColumnDefinitions = new ColumnDefinitionCollection { new() { Width = GridLength.Star }, new() { Width = 44 } } };
        header.Add(Ui.Stack(Ui.Text(eyebrow, 11, true, Lavender), Ui.Text(title, 22, true, Colors.White)), 0, 0);
        var close = Ui.Button("", () => Close(root));
        close.ImageSource = "nav_close.png";
        close.BackgroundColor = Colors.Transparent;
        close.BorderWidth = 0;
        close.Padding = 8;
        SemanticProperties.SetDescription(close, "Cerrar panel");
        header.Add(close, 1, 0);
        return header;
    }

    private static VerticalStackLayout MenuBody() => new() { Padding = new Thickness(14, 8, 14, 20), Spacing = 7 };
    private static void Section(VerticalStackLayout body, string title) => body.Children.Add(new Label { Text = title, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#94A3B8"), Margin = new Thickness(10, 15, 0, 5) });

    private static Border Item(string title, string icon, bool selected, Action action, bool danger = false)
    {
        var text = Ui.Text(title, 14, selected, danger ? Color.FromArgb("#FECACA") : Colors.White);
        text.VerticalOptions = LayoutOptions.Center;
        var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new() { Width = 24 }, new() { Width = GridLength.Star }, new() { Width = 16 } }, ColumnSpacing = 12 };
        row.Add(new Image { Source = icon, HeightRequest = 21, WidthRequest = 21, VerticalOptions = LayoutOptions.Center }, 0, 0);
        row.Add(text, 1, 0);
        row.Add(new Label { Text = selected ? "●" : "›", TextColor = selected ? Colors.White : Pale, FontSize = 17, VerticalOptions = LayoutOptions.Center }, 2, 0);
        var border = new Border { StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 }, Padding = new Thickness(13, 11), MinimumHeightRequest = 49, BackgroundColor = selected ? Ui.Violet : Colors.Transparent, Content = row };
        SemanticProperties.SetDescription(border, title);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => action();
        border.GestureRecognizers.Add(tap);
        return border;
    }

    private static async Task NavigateAsync(ContentPage page, Grid root, Drawer drawer, Func<Page>? target, bool selected)
    {
        if (drawer.Closing || drawer.Opening) return;
        await DismissAsync(root, drawer);
        if (selected) return;
        try
        {
            if (target is null) { await page.Navigation.PopToRootAsync(false); return; }
            var navigation = page.Navigation;
            var old = navigation.NavigationStack.Skip(1).ToArray();
            await navigation.PushAsync(target(), false);
            foreach (var entry in old) navigation.RemovePage(entry);
        }
        catch (Exception error)
        {
            if (page.Window?.Page is NavigationPage nav)
                await nav.CurrentPage.DisplayAlertAsync("Proximidad Social", ApiService.ErrorMessage(error), "Aceptar");
        }
    }

    private static void SetContent(Drawer drawer, View heading, View body, View footer)
    {
        drawer.Panel.Add(heading, 0, 0);
        drawer.Panel.Add(new ScrollView { Content = body }, 0, 1);
        drawer.Panel.Add(footer, 0, 2);
    }

    private static View Footer()
    {
        var stack = Ui.Stack(Ui.Text("Guardia Civil · Michoacán", 13, true, Colors.White), Ui.Text("Uso exclusivamente institucional", 11, false, Pale));
        stack.Padding = new Thickness(20, 12, 20, 20);
        return Ui.Stack(new BoxView { Color = Color.FromArgb("#334155"), HeightRequest = 1 }, stack);
    }

    public static void Show(
        ContentPage page,
        Grid root,
        MobileProfile profile
    )
    {
        if (Close(root)) return;

        var drawer = new Drawer(root, false);
        var body = MenuBody();

        bool IsModule(string key) =>
            page is ModulePage module && module.Key == key;

        void Add(
            string title,
            string icon,
            Func<Page>? target,
            bool selected = false
        )
        {
            body.Children.Add(
                Item(title, icon, selected,
                    async () => await NavigateAsync(
                        page, root, drawer, target, selected
                    )
                )
            );
        }

        Section(body, "GENERAL");

        Add("Inicio", "nav_home.png", null, page is DashboardPage);

        var canActivities = Ui.CanView(profile);

        var canGoals = Ui.Has(profile, "metas_poa.ver");

        var canCitizen = !profile.DemoMode &&
            Ui.Has(profile, "atencion_ciudadana.ver") &&
            Ui.Has(profile, "atencion_ciudadana.datos_sensibles");

        var canGender = !profile.DemoMode && Ui.Has(profile, "violencia_genero.ver");

        if (canActivities || canGoals || canCitizen || canGender)
        {
            Section(body, "OPERACIÓN");
        }

        if (canActivities || canGoals)
        {
            var active =
                page is ActivitiesPage ||
                page is ActivityMapPage ||
                page is AgendaPage ||
                page is StatisticsPage ||
                page is GoalsPage;

            var submenu = new VerticalStackLayout
            {
                Spacing = 4,
                Margin = new Thickness(18, 0, 0, 0),
                IsVisible = active
            };

            void AddChild(
                string title,
                string icon,
                Func<Page> target,
                bool selected
            )
            {
                submenu.Children.Add(
                    Item(
                        title,
                        icon,
                        selected,
                        async () => await NavigateAsync(
                            page, root, drawer, target, selected
                        )
                    )
                );
            }

            if (canActivities && Ui.Has(profile, "agenda.ver"))
            {
                AddChild(
                    "Agenda de actividades",
                    "nav_activities.png",
                    () => new AgendaPage(profile),
                    page is AgendaPage
                );
            }

            if (canActivities)
            {
                AddChild(
                    "Listado de actividades",
                    "nav_activities.png",
                    () => new ActivitiesPage(profile),
                    page is ActivitiesPage
                );
            }

            if (canActivities && Ui.Has(profile, "actividades.crear")) AddChild("Borradores y pendientes", "nav_activities.png", () => new OfflineActivitiesPage(profile), page is OfflineActivitiesPage);

            if (canActivities &&
                Ui.Has(profile, "actividades.mapa_ver"))
            {
                AddChild(
                    "Mapa de actividades",
                    "nav_map.png",
                    () => new ActivityMapPage(profile),
                    page is ActivityMapPage
                );
            }

            if (canActivities &&
                Ui.Has(profile, "actividades.estadisticas_ver"))
            {
                AddChild(
                    "Estadísticas de actividades",
                    "nav_activities.png",
                    () => new StatisticsPage(profile),
                    page is StatisticsPage
                );
            }

            if (canGoals)
            {
                AddChild(
                    "Metas y cumplimiento del POA",
                    "nav_activities.png",
                    () => new GoalsPage(profile),
                    page is GoalsPage
                );
            }

            var header = new Button
            {
                Text = active ? "Actividades  ▾" : "Actividades  ›",
                BackgroundColor = active ? Ui.Violet : Colors.Transparent,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                FontSize = 14,
                HorizontalOptions = LayoutOptions.Fill,
                CornerRadius = 10,
                HeightRequest = 49
            };

            header.Clicked += (_, _) =>
            {
                submenu.IsVisible = !submenu.IsVisible;
                header.Text = submenu.IsVisible
                    ? "Actividades  ▾"
                    : "Actividades  ›";
            };

            body.Children.Add(header);
            body.Children.Add(submenu);
        }

        if (canCitizen)
        {
            Add(
                "Atención ciudadana",
                "nav_user.png",
                () => InstitutionalModules.CitizenAttention(profile),
                IsModule("citizen")
            );
        }

        if (canGender)
        {
            Add(
                "Atención a la violencia de género",
                "nav_activities.png",
                () => InstitutionalModules.GenderCases(profile),
                IsModule("gender")
            );
        }

        Section(body, "CUENTA");
        Add("Notificaciones", "nav_home.png", () => new NotificationHistoryPage(profile), page is NotificationHistoryPage);

        Add(
            "Mi cuenta",
            "nav_user.png",
            () => new AccountPage(profile),
            page is AccountPage
        );

        if (Ui.Has(profile,"configuracion.ver") && !profile.DemoMode) Add(
            "Configuración",
            "nav_settings.png",
            () => new SettingsPage(profile),
            page is SettingsPage
        );

        SetContent(
            drawer,
            Heading(root, "MENÚ INSTITUCIONAL", "Panel de control"),
            body,
            Footer()
        );

        Attach(root, drawer);
    }
    public static void ShowAccount(ContentPage page, Grid root, MobileProfile profile)
    {
        if (Close(root)) return;
        var drawer = new Drawer(root, true);
        var body = MenuBody();
        var avatar = new Border { StrokeThickness = 0, BackgroundColor = Ui.Violet, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 30 }, WidthRequest = 60, HeightRequest = 60, HorizontalOptions = LayoutOptions.Start, Content = new Label { Text = profile.User.Initials, TextColor = Colors.White, FontSize = 23, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center } };
        var identity = Ui.Stack(avatar, Ui.Text(profile.User.Name, 20, true, Colors.White), Ui.Text(profile.User.Email, 12, false, Pale), Ui.Text(profile.Role.DisplayName, 12, true, Lavender));
        identity.Padding = new Thickness(10, 8, 10, 20);
        body.Children.Add(identity);
        body.Children.Add(Item("Ver perfil", "nav_user.png", page is AccountPage, async () => await NavigateAsync(page, root, drawer, () => new AccountPage(profile), page is AccountPage)));
        if (Ui.Has(profile,"configuracion.ver") && !profile.DemoMode) body.Children.Add(Item("Configuración", "nav_settings.png", page is SettingsPage, async () => await NavigateAsync(page, root, drawer, () => new SettingsPage(profile), page is SettingsPage)));
        var logout = Item("Cerrar sesión", "nav_logout.png", false, async () =>
        {
            if (drawer.Closing || drawer.Opening) return;
            await DismissAsync(root, drawer);
            if (!await page.DisplayAlertAsync("Cerrar sesión", "¿Deseas cerrar la sesión de este dispositivo?", "Cerrar sesión", "Cancelar")) return;
            try { await ApiService.Shared.LogoutAsync(); Ui.Login(page); }
            catch (SessionExpiredException) { Ui.Login(page); }
            catch (Exception error) { await page.DisplayAlertAsync("Proximidad Social", ApiService.ErrorMessage(error), "Aceptar"); }
        }, true);
        logout.Margin = new Thickness(14, 10, 14, 20);
        SetContent(drawer, Heading(root, "CUENTA INSTITUCIONAL", "Mi cuenta"), body, logout);
        Attach(root, drawer);
    }
}
