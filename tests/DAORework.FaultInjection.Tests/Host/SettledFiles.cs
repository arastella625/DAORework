using System.IO.Abstractions;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DAORework.FaultInjection.Tests.Host;

/// <summary>
/// Every file has settled (ADR-0062 §4), so each run saves its hashes. With the real clock a run saves them only when two
/// seconds have passed since a file was written, so how many writes it makes, and so where a kill lands, would depend on
/// how busy the machine is.
/// </summary>
internal sealed class SettledFiles : TimeProvider
{
    private readonly DateTimeOffset _anHourOn = System.GetUtcNow().AddHours(1);

    /// <summary>Only for the hashes: backups and journals keep the real time.</summary>
    public static void Use(IServiceCollection services) =>
        services.Replace(ServiceDescriptor.Singleton(sp =>
            new RememberedHashes(sp.GetRequiredService<IFileSystem>(), new SettledFiles(), sp.GetRequiredService<SavedHashes>())));

    public override DateTimeOffset GetUtcNow() => _anHourOn;
}
