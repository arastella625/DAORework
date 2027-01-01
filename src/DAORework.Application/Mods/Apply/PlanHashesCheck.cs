using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Apply;

/// <summary>
/// Reads again, right before a change starts, every file whose hash its plan relied on (ADR-0062). The plan may have
/// taken a hash from memory. A writer checks the files it changes, but nothing else checks the ones the plan records
/// without touching: those already as the mod has them, and those adopted where they are. So one of those that no
/// longer has its hash stops the change before anything is backed up or written. Reading again also corrects what is
/// remembered, so a plan made after a refused change sees each file as it is. A file the plan only carries over from
/// the record, as it was, the plan never read: one changed outside DAORework, such as a <c>d3d9.dll</c> another tool
/// replaced, doesn't stop a change that leaves it alone. One the plan drops from the record without touching it, as changed or
/// gone, must really be so: else it would stay in the folder with nothing left to say DAORework put it there.
/// </summary>
public sealed class PlanHashesCheck(IFreshHashes hashes)
{
    private static readonly StringComparer _paths = StringComparer.OrdinalIgnoreCase;

    public async Task<Result> ExecuteAsync(string folder, ModActivationPlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var (untouched, dropped) = OnlyRecorded(plan);
        var relied = untouched.Concat(dropped).Select(f => f.TargetPath)
            .Concat(plan.Operations.Where(o => o.ExpectedSha256 is not null).Select(o => o.MovedFrom ?? o.TargetPath))
            .Distinct(_paths)
            .ToList();
        if (relied.Count == 0)
        {
            return Result.Success();
        }

        if (!(await hashes.ReadAgainAsync(folder, relied, cancellationToken)).TryGetValue(out var found, out var error))
        {
            return Result.Failure(error);
        }

        var changed = untouched.Find(f => !IsAsRecorded(f)) ?? dropped.Find(IsAsRecorded);
        return changed is null
            ? Result.Success()
            : Result.Failure(new Error(
                DiagnosticCodes.ModApplyFailed,
                $"{changed.TargetPath} changed after the plan was made, so nothing was changed.",
                "Look at the change again, then apply it."));

        bool IsAsRecorded(RecordedFile file) =>
            found.TryGetValue(file.TargetPath, out var sha256) && string.Equals(sha256, file.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The files the plan touches none of: those the next record has anew, and those it no longer has.</summary>
    private static (List<RecordedFile> Untouched, List<RecordedFile> Dropped) OnlyRecorded(ModActivationPlan plan)
    {
        var touched = plan.Operations.SelectMany(o => new[] { o.TargetPath, o.MovedFrom ?? o.TargetPath }).ToHashSet(_paths);
        var carried = plan.CurrentRecord.Files.DistinctBy(f => f.TargetPath, _paths).ToDictionary(f => f.TargetPath, _paths);
        var untouched = plan.NextRecord.Files
            .Where(f => !touched.Contains(f.TargetPath) && !(carried.TryGetValue(f.TargetPath, out var was) && SameEntry(was, f)))
            .ToList();
        var next = plan.NextRecord.Files.Select(f => f.TargetPath).ToHashSet(_paths);
        var dropped = plan.CurrentRecord.Files.Where(f => !touched.Contains(f.TargetPath) && !next.Contains(f.TargetPath)).ToList();
        return (untouched, dropped);
    }

    private static bool SameEntry(RecordedFile was, RecordedFile next) =>
        string.Equals(was.Sha256, next.Sha256, StringComparison.OrdinalIgnoreCase)
        && string.Equals(was.ModId, next.ModId, StringComparison.OrdinalIgnoreCase);
}
