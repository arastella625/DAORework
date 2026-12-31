using DAORework.App.Composition;
using DAORework.App.ViewModels;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Nexus;
using DAORework.Infrastructure.Nexus;
using NetArchTest.Rules;
using Xunit;

namespace DAORework.Architecture.Tests;

/// <summary>DAORework goes online in one place, and only in the test build for Nexus (ADR-0074 §6 and §7).</summary>
public sealed class NetworkRuleTests
{
    [Fact]
    public void OnlyTheNexusClient_UsesTheNetwork()
    {
        var online = Types.InAssemblies([Layers.Core, Layers.Formats, Layers.Application, Layers.Infrastructure, Layers.Cli, Layers.App])
            .That().HaveDependencyOnAny("System.Net")
            .GetTypes().Select(t => t.FullName).Where(n => n is not null && !n.StartsWith(typeof(NexusModsClient).FullName!, StringComparison.Ordinal));

        Assert.Empty(online);
    }

    [Fact]
    public void ANormalBuild_HasNeitherTheCheckNorTheKeyBox()
    {
        var services = AppComposition.Services("unused").Select(s => s.ServiceType).ToList();

        Assert.False(BuildKind.IsNexusTest);
        Assert.Equal("DAORework", BuildKind.DataFolder);
        Assert.Contains(typeof(ModPageViewModel), services);
        Type[] nexus = [typeof(INexusFileLookup), typeof(NexusPersonalKey), typeof(INexusCheckStore), typeof(CheckDownloadWithNexus), typeof(NexusCheckViewModel)];
        Assert.Empty(services.Intersect(nexus));
    }
}
