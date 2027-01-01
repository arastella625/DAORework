using System.Text.Json.Nodes;

namespace DAORework.Infrastructure.Persistence.Migrations;

/// <summary>
/// v1 → v2 for a search for the problem mod (ADR-0042): adds <c>leftOn</c>, the mods kept out of it. A first round not
/// yet answered still has every mod it tests as a suspect, so what was on but isn't one was left on. Later than that,
/// a ruled-out mod looks the same, so nothing is said to be left on, as before version 2.
/// </summary>
public sealed class LeftOnMigration : IJsonMigration
{
    public int FromVersion => 1;

    public void Apply(JsonObject document, string fileStem)
    {
        ArgumentNullException.ThrowIfNull(document);
        var firstRound = document["round"] is null || (int?)document["round"] == 1;
        var underWay = document["end"] is null || (string?)document["end"] == "None";
        if (!firstRound || !underWay || document["original"] is not JsonArray original || document["suspects"] is not JsonArray suspects)
        {
            return;
        }

        var tested = suspects.Select(id => (string?)id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        document["leftOn"] = new JsonArray([.. original.Select(id => (string?)id).Where(id => !tested.Contains(id)).Select(id => JsonValue.Create(id))]);
    }
}
