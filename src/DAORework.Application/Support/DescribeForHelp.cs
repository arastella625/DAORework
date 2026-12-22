using System.Globalization;
using System.Text;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Launching;
using DAORework.Core.Profiles;
using DAORework.Core.Support;

namespace DAORework.Application.Support;

/// <summary>
/// The details a player pastes when asking for help (MOCK-PASSES M7): the profile's folders, the mods that are on in
/// their order, and what the last check found, as plain text with the user's name taken out. Nothing is sent: the
/// window copies it, and the player chooses where it goes. A part that can't be read says so, and the rest still comes.
/// </summary>
public sealed class DescribeForHelp
{
    private readonly GetProfile _getProfile;
    private readonly IDeploymentRecordStore _records;
    private readonly IModLibrary _library;
    private readonly IKnownFolders _knownFolders;

    public DescribeForHelp(GetProfile getProfile, IDeploymentRecordStore records, IModLibrary library, IKnownFolders knownFolders)
    {
        _getProfile = getProfile;
        _records = records;
        _library = library;
        _knownFolders = knownFolders;
    }

    public async Task<Result<string>> ExecuteAsync(DescribeForHelpRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure<string>(error);
        }

        var documents = DocumentsDirectoryResolver.Resolve(profile, _knownFolders);
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"DAORework {typeof(DescribeForHelp).Assembly.GetName().Version?.ToString(3) ?? "(no version)"}");
        DescribeProfile(text, profile, documents);
        text.AppendLine();
        await DescribeModsAsync(text, documents, cancellationToken);
        text.AppendLine();
        DescribeCheck(text, request.LastCheck);
        return Result.Success(PathRedactor.ForUserProfile(_knownFolders.UserProfile).Redact(text.ToString()));
    }

    private static void DescribeProfile(StringBuilder text, RuntimeProfile profile, string documents)
    {
        text.AppendLine(CultureInfo.InvariantCulture, $"Profile: {profile.Name}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Game folder: {Or(profile.InstallDirectory)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Saves and mods folder: {Or(documents)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Play starts: {(profile.LaunchTarget == LaunchTarget.OfficialLauncher ? "the launcher" : "the game")}");
    }

    private async Task DescribeModsAsync(StringBuilder text, string documents, CancellationToken cancellationToken)
    {
        if (documents.Length == 0 || !(await _records.LoadAsync(documents, cancellationToken)).TryGetValue(out var record, out _))
        {
            text.AppendLine("Mods on: couldn't be read.");
            return;
        }

        if (record.ActiveModIds.Count == 0)
        {
            text.AppendLine("Mods on: none.");
            return;
        }

        var names = (await _library.ListAsync(cancellationToken)).ToDictionary(entry => entry.Mod.Id, entry => entry.Mod.Name, StringComparer.Ordinal);
        text.AppendLine(record.ActiveModIds.Count == 1 ? "1 mod on:" : $"{record.ActiveModIds.Count} mods on, in order:");
        foreach (var id in record.ActiveModIds)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- {names.GetValueOrDefault(id, id)}"); // One no longer in the Library is named by its id.
        }
    }

    private static void DescribeCheck(StringBuilder text, IReadOnlyList<DiagnosticIssue>? issues)
    {
        if (issues is null || issues.Count == 0)
        {
            text.AppendLine(issues is null ? "The last check: not run yet." : "The last check: found nothing.");
            return;
        }

        text.AppendLine("The last check:");
        foreach (var issue in issues.OrderByDescending(issue => issue.Severity))
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- {issue.Severity}: {issue.Message} ({issue.Code})");
        }
    }

    private static string Or(string? path) => string.IsNullOrWhiteSpace(path) ? "not set" : path;
}
