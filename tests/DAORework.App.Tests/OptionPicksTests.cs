using DAORework.App.ViewModels;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>When a preview planned again keeps its option rows, and so the player's place (ADR-0053 §5).</summary>
public sealed class OptionPicksTests
{
    private static readonly ModOption _vanilla = new("Vanilla", "rules/Vanilla");
    private static readonly ModOption _tweaks = new("Combat Tweaks", "rules/Combat Tweaks");
    private readonly OptionPicks _picks = new();

    [Fact]
    public void ThePickThePlayerMade_KeepsTheRows()
    {
        Show(Choice());
        var row = _picks.Choices.Single();
        row.Pick = _tweaks;

        Show(Choice(picked: "RULES/Combat Tweaks"));

        Assert.Same(row, _picks.Choices.Single());
    }

    [Fact]
    public void AnythingElse_MakesThemAnew()
    {
        PlanChoice[][] others = [[Choice(mod: "b")], [Choice(key: "other")], [Choice(picked: _vanilla.Folder)], [Choice(options: [_vanilla])], [Choice(), Choice(key: "other")], []];

        foreach (var other in others)
        {
            Show(Choice());
            var row = _picks.Choices.Single();

            Show(other);

            Assert.DoesNotContain(row, _picks.Choices);
            Assert.Equal(other.Select(c => (c.ModId, c.Choice.Key, c.Picked)), _picks.Choices.Select(r => (r.ModId, r.Key, r.Pick?.Folder)));
        }
    }

    private static PlanChoice Choice(string mod = "a", string key = "rules", string? picked = null, IReadOnlyList<ModOption>? options = null) =>
        new(mod, new ModChoice("Rules", "rules", options ?? [_vanilla, _tweaks], [key]), picked);

    private void Show(params PlanChoice[] choices) => _picks.Show(choices, id => id, () => { });
}
