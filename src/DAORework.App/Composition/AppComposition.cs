using DAORework.Application;
using DAORework.Infrastructure;
using DAORework.Infrastructure.KnownFolders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace DAORework.App.Composition;

/// <summary>The composition root (SDD §9.2): the same layers as the CLI, plus the view models.</summary>
public static class AppComposition
{
    public static ServiceProvider Build()
    {
        var appDataDirectory = Path.Combine(new EnvironmentKnownFolders().LocalApplicationData, BuildKind.DataFolder);
        Log.Logger = AppLogging.Create(Path.Combine(appDataDirectory, "logs"));

        return Services(appDataDirectory)
            .AddLogging(builder => builder.ClearProviders().AddSerilog(dispose: true))
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>Everything this build is made of. Only the test build for Nexus can go online (ADR-0074 §7).</summary>
    public static IServiceCollection Services(string appDataDirectory)
    {
        var services = new ServiceCollection()
            .AddApplication()
            .AddInfrastructure(options => options.AppDataDirectory = appDataDirectory)
            .AddAppViewModels();
        return BuildKind.IsNexusTest ? services.AddNexusCheck() : services;
    }
}
