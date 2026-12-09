using Autofac.Extensions.DependencyInjection;
using Backlot.Demo.Web;
using Backlot.Http;
using Backlot.Http.DependencyInjection.Autofac;
using Backlot.Http.Middleware;
// optional: using Backlot.Scheduling;
using Backlot.Services.Filesystem.LocalDiskStorage;
using Backlot.WebApp;

var builder = WebApplication.CreateBuilder(args);

// Plays all due IScheduler records, see Scenarios/Heartbeat.cs
// optional: builder.Services.AddScheduler<AutofacScopedPlayer>(
// optional:    interval:  TimeSpan.FromSeconds(1)); // default = 2 minutes, advicable to keep this as long as your use-case can accept.

// The solution's own Razor Pages (Pages/Portal) share the Studio's sign-in: one login for both.
builder.Services.AddRazorPages(
        // o => 
        // default = "/" the root or add your own area to required signin. o.Conventions.RequireBacklotSignIn("/Portal")
    );

// Backlot Studio is mounted by BuildWebApp; it is configured through the "BacklotStudio" section of
// appsettings.json. There is no separate Studio process.
var app = builder.BuildWebApp(hostBuilder =>
{
    hostBuilder.UseServiceProviderFactory(new AutofacServiceProviderFactory());
    hostBuilder.ConfigureBacklotWeb((c, b) =>
    {
        var fs = new LocalDiskStorage();
        return new WebDirector(
            fileSystem: fs,
            configurationManager: new JsonSettingsManager(c["Backlot.Environment"] ?? "local", fs),
            // new DuplexConfigurationSettingsManager(context.Configuration, jsonSettingsManager);
            builder: b);
    });
});

app.UseMiddleware<AspNetMiddleware<AutofacScopeExecutor>>();
app.UseMiddleware<AspNetMiddleware<Defender>>();
app.UseMiddleware<AspNetMiddleware<AuthenticationInitializer>>();
app.UseMiddleware<AspNetMiddleware<SerilogContextEnrichment>>();

app.Run();