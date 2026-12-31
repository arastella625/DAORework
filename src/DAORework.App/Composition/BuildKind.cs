namespace DAORework.App.Composition;

/// <summary>
/// Which DAORework this is. The test build for Nexus (ADR-0074 §7) is made only by
/// <c>scripts/publish-release.ps1 -NexusTest</c>: it is decided as it is compiled, so nothing a player does turns a release into one.
/// </summary>
public static class BuildKind
{
    /// <summary>Gets a value indicating whether this is the test build for Nexus.</summary>
    public static bool IsNexusTest =>
#if NEXUS_TEST_BUILD
        true;
#else
        false;
#endif

    /// <summary>
    /// Gets the name of the folder it keeps its data in. The test build has its own: what it saves may be newer than the
    /// DAORework a player uses can read.
    /// </summary>
    public static string DataFolder => IsNexusTest ? "DAORework test build for Nexus" : "DAORework";
}
