using Api.Definitions.Generated;
using MudBlazor;
using MudBlazor.Services;
using Presentation.Web.Components;
using Presentation.Web.Services;
using Presentation.Web.State.Login;
using Presentation.Web.State.Messaging;
using Presentation.Web.State.User;

namespace Presentation.Web;

public static class WebModuleExtensions
{
    private const string BaseUrl = "http://core-server:8080/";

    public static void ConfigureWebApp(this WebApplication app)
    {
        app.UseDeveloperExceptionPage();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", true);
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();
    }

    extension(IServiceCollection services)
    {
        public void AddBlazorServices()
        {
            services.AddRazorComponents()
                .AddInteractiveServerComponents();

            services.AddMudServices(config =>
            {
                config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
                config.SnackbarConfiguration.VisibleStateDuration = 3000;
            });

            services.AddStateServices();
            services.AddGeneratedServices();
            services.AddUtilityServices();
        }

        private void AddGeneratedServices()
        {
            services.AddHttpClient<IApiClient, ApiHttpClient>(client => { client.BaseAddress = new Uri(BaseUrl); });
            services.AddGeneratedClientApiServices();
        }

        private void AddStateServices()
        {
            services.AddScoped<ILoginService, LoginService>();
            services.AddScoped<IMessageService, MessageService>();

            services.AddScoped<IUserService, UserService>();
        }

        private void AddUtilityServices()
        {
            services.AddTransient<IPasswordGenerator, PasswordGenerator>();
        }
    }
}