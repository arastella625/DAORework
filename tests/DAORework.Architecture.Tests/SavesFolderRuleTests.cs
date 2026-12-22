using System.Reflection;
using DAORework.Application.Abstractions;
using DAORework.Application.Saves;
using NetArchTest.Rules;
using Xunit;

namespace DAORework.Architecture.Tests;

/// <summary>
/// A player's saves are written in one place (ADR-0068 §4): only the put-back runner has the port that writes them, and
/// only the use cases that back up first, or settle one that stopped, have the runner.
/// </summary>
public sealed class SavesFolderRuleTests
{
    [Fact]
    public void OnlyTheRunner_HasTheSavesFolderWriter()
    {
        Assert.Equal([nameof(SavesPutBackRunner)], WhoTakes(typeof(ISavesFolderWriter)));
    }

    [Fact]
    public void OnlyPuttingBackAndSettling_HaveTheRunner()
    {
        Assert.Equal([nameof(KeepSavesAsTheyAre), nameof(PutSavesBack), nameof(RecoverSavesPutBack)], WhoTakes(typeof(SavesPutBackRunner)));
    }

    [Fact]
    public void NothingAsksTheContainerForEither()
    {
        // A factory or a service locator would get round the constructors, and its code would name the type.
        string[] allowed = [nameof(SavesPutBackRunner), nameof(PutSavesBack), nameof(RecoverSavesPutBack), nameof(KeepSavesAsTheyAre), "DependencyInjection", "SavesFolderWriter", nameof(ISavesFolderWriter)];
        var named = new[] { Layers.Application, Layers.Infrastructure, Layers.App, Layers.Cli }
            .SelectMany(assembly => Types.InAssembly(assembly).That().HaveDependencyOnAny(typeof(ISavesFolderWriter).FullName, typeof(SavesPutBackRunner).FullName).GetTypes())
            .Select(type => type.FullName.Split('/', '+')[0].Split('.')[^1]) // An async method is a type of its own inside its class.
            .Distinct();

        Assert.Empty(named.Except(allowed));
    }

    private static IEnumerable<string> WhoTakes(Type port) =>
        new[] { Layers.Core, Layers.Application, Layers.Infrastructure, Layers.App, Layers.Cli }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(c => c.GetParameters().Any(p => p.ParameterType == port)))
            .Select(type => type.Name)
            .Order(StringComparer.Ordinal);
}
