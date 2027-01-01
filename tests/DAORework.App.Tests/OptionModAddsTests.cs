using DAORework.App.ViewModels;
using DAORework.Core.Mods.Combining;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>What each mod in a preview's choices adds, by name (P2.11-16, ADR-0069 §5).</summary>
public sealed class OptionModAddsTests
{
    private static readonly IReadOnlyList<ChargenMorphKindNames> _hair =
        [new(ChargenMorphKind.Hairstyle, "1 hairstyle", [new ChargenMorphNameGroup("Human, female", ["hf_har_long"])])];

    private readonly OptionModAdds _adds = new() { NamesOf = id => id.StartsWith("hair", StringComparison.OrdinalIgnoreCase) ? _hair : [] };

    [Fact]
    public void AModWithTwoChoices_IsListedOnce_AndOneThatAddsNothingNotAtAll()
    {
        _adds.Show([Choice("hair", "length"), Choice("HAIR", "colour"), Choice("weapons", "rules")], id => $"Mod {id}");

        var added = Assert.Single(_adds.Mods);
        Assert.Equal(("hair", "What Mod hair adds"), (added.ModId, added.Title));
        Assert.Same(_hair, added.Kinds);
    }

    [Fact]
    public void ShownAgain_ListsOnlyTheNewChoicesMods()
    {
        _adds.Show([Choice("hair", "length")], id => id);

        _adds.Show([Choice("hair-two", "length")], id => id);

        Assert.Equal(["hair-two"], _adds.Mods.Select(m => m.ModId));
    }

    [Fact]
    public void BeforeAnythingIsCounted_NothingIsListed()
    {
        var uncounted = new OptionModAdds();

        uncounted.Show([Choice("hair", "length")], id => id);

        Assert.Empty(uncounted.Mods);
    }

    private static PlanChoice Choice(string mod, string key) =>
        new(mod, new ModChoice(key, key, [new ModOption("A", $"{key}/A"), new ModOption("B", $"{key}/B")], [key]), Picked: null);
}
