using Avalonia;
using Avalonia.Headless.XUnit;
using DAORework.App.Themes;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// Every control says what can be done with it, in every look the kit draws (ADR-0067 §7 and §8), held to the art pass's
/// bar: what changes at a glance is at least a ring round the control, 1 px thick, or 2 px at 3:1 for the keyboard's.
/// </summary>
public sealed class ControlStatesTests : IDisposable
{
    private const int Reach = 14; // How far past the control its glow and its ring are looked for.

    // The window's lines before the kit (P2.11-05), which a plain look keeps: each control's edge and fill, at rest, pointed
    // at, pressed, with the keyboard on it and when it can't be used. Measured from the window as it was, at 2x, but for
    // the fills of the main button, the danger button and the switches pressed, which showed it only by shrinking.
    private static readonly Dictionary<string, string> _plain = new()
    {
        ["main button"] = "c9a96e 845dae | b9a3ff 6d45c4 | b9a3ff 553598 | e8dfcf 6d45c4 | 866f52 3b2c38",
        ["plain button"] = "8c7650 524045 | b9a3ff 322939 | b9a3ff a99bb8 | e8dfcf 2a1e38 | 352831 3b2c38",
        ["danger button"] = "9e2b2b a94a3b | e57373 9e2b2b | e57373 7b2121 | e8dfcf 9e2b2b | 802b2b 723232",
        ["toggle button"] = "2a1e38 2a1e38 | b9a3ff 322939 | b9a3ff a99bb8 | e8dfcf 2a1e38 | 241930 241930",
        ["text field"] = "a99bb8 120d18 | e8dfcf 120d18 | 6d45c4 120d18 | 6d45c4 120d18 | 2a1e38 2a1e38",
        ["number field"] = "a99bb8 120d18 | e8dfcf 120d18 | 6d45c4 120d18 | 6d45c4 120d18 | 2a1e38 2a1e38",
        ["dropdown"] = "a99bb8 120d18 | e8dfcf 120d18 | a99bb8 2a1e38 | 8467be 482e7f | 2a1e38 2a1e38",
        ["switch, off"] = "8c7650 120d18 | b9a3ff 120d18 | b9a3ff 2a1e38 | e8dfcf 120d18 | 57473a 16101f",
        ["switch, on"] = "c9a96e 120d18 | b9a3ff 120d18 | b9a3ff 2a1e38 | e8dfcf 120d18 | 78644a 16101f",
        ["check box, off"] = "a99bb8 1e1528 | e8dfcf 1e1528 | e8dfcf a99bb8 | e8dfcf 1e1528 | a99bb8 1e1528",
        ["check box, on"] = "6d45c4 6d45c4 | 54329e 9b80d7 | 9b80d7 54329e | e8dfcf 6d45c4 | a99bb8 a99bb8",
        ["radio button, off"] = "a99bb8 1e1528 | e8dfcf 1e1528 | e8dfcf a99bb8 | e8dfcf 1e1528 | a99bb8 1e1528",
        ["radio button, on"] = "6d45c4 6d45c4 | 9b80d7 9b80d7 | 54329e 54329e | e8dfcf 6d45c4 | a99bb8 a99bb8",
    };

    public static TheoryData<string, bool, int> Kit =>
        new(from name in ControlSamples.Names from kind in Enumerable.Range(0, 4) select (name, kind % 2 == 1, 1 + (kind / 2)));

    public static TheoryData<string> Names => new(ControlSamples.Names);

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes;

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaTheory]
    [MemberData(nameof(Kit))]
    public void EachState_IsToldApart_AndOnlyDangerIsRed(string control, bool iron, int scale)
    {
        foreach (var theme in AppThemes.All.Where(theme => theme != AppThemes.Korcari))
        {
            Switcher.Apply(theme);
            var (rest, place, all) = ControlSamples.Draw(control, ControlState.Rest, iron, scale);
            var states = Enum.GetValues<ControlState>().ToDictionary(state => state, state => ControlSamples.Draw(control, state, iron, scale).Picture);
            var where = $"{control} in {theme.Name}";

            Assert.True(Seen(rest, states[ControlState.PointedAt], place, scale) >= 1, $"Pointed at, the {where} looks as it does at rest.");
            Assert.True(Glow(states[ControlState.PointedAt], rest, place, scale) >= 2.3, $"Pointed at, the {where} doesn't glow."); // Never by its tint alone (§7).
            Assert.True(Glow(states[ControlState.Pressed], rest, place, scale) < 2.3, $"Pressed, the {where} still glows.");
            Assert.True(Seen(states[ControlState.PointedAt], states[ControlState.Pressed], place, scale) >= 1, $"Pressed, the {where} looks as it does pointed at.");
            Assert.True(Seen(rest, states[ControlState.Disabled], place, scale) >= 1, $"The {where} doesn't show that it can't be used.");
            var ring = Rings(all, scale, (x, y) => ColorMath.Contrast(rest.GetPixel(x, y), states[ControlState.Keyboard].GetPixel(x, y)) >= 3);
            Assert.True(ring >= 2, $"The keyboard's ring round the {where} is {ring:0.00} px at 3:1, not 2.");
            var red = states.Values.Max(picture => Rings(place, scale, (x, y) => ColorMath.IsRed(picture.GetPixel(x, y))));
            Assert.True(control == "danger button" ? red >= 8 : red < 1, $"The {where} is red over {red:0.00} rings of it.");
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Names))]
    public void APlainLook_KeepsTheLinesItHad(string control)
    {
        Switcher.Apply(AppThemes.Korcari);
        var drawn = Enum.GetValues<ControlState>().Select(state =>
        {
            var (picture, place, _) = ControlSamples.Draw(control, state, iron: false, scale: 2);
            var left = (int)(place.X * 2);
            var down = control[0] is 'r' or 's' ? 10 : 6; // Inside what is round at its ends.
            return $"{Hex(picture.GetPixel(left + 1, (int)(place.Center.Y * 2)))} {Hex(picture.GetPixel(left + 10, (int)(place.Y * 2) + down))}";
        });

        Assert.Equal(_plain[control], string.Join(" | ", drawn));
    }

    /// <summary>It kept Fluent's lines but not its shrink, which was all that showed some of them pressed.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Names))]
    public void APlainLook_ShowsAPressAtAGlance(string control)
    {
        Switcher.Apply(AppThemes.Korcari);
        var (pointedAt, place, _) = ControlSamples.Draw(control, ControlState.PointedAt, iron: false);
        var pressed = ControlSamples.Draw(control, ControlState.Pressed, iron: false).Picture;

        Assert.True(Seen(pointedAt, pressed, place, 1) >= 1, $"It changes over {Seen(pointedAt, pressed, place, 1):0.00} rings of it.");
    }

    /// <summary>The jewels a plain look keeps, where the kit's would be.</summary>
    [AvaloniaTheory]
    [InlineData("switch, off", 11, 11, "bfb4ca")]
    [InlineData("switch, on", 35, 13, "b098f8")]
    [InlineData("check box, on", 8, 12, "9b7fc8")]
    [InlineData("radio button, on", 10, 10, "e8dfcf")]
    public void APlainLook_KeepsItsJewels(string control, int x, int y, string color)
    {
        Switcher.Apply(AppThemes.Korcari);
        var (picture, place, _) = ControlSamples.Draw(control, ControlState.Rest, iron: false, scale: 2);

        Assert.Equal(color, Hex(picture.GetPixel((int)((place.X + x) * 2), (int)((place.Y + y) * 2))));
    }

    private static string Hex(SKColor color) => color.ToString()[3..];

    // How much lighter it is 2 px outside the control, level with its middle.
    private static double Glow(SKBitmap picture, SKBitmap rest, Rect place, int scale)
    {
        var (x, y) = ((int)((place.X - 2) * scale), (int)(place.Center.Y * scale));
        return ColorMath.Apart(picture.GetPixel(x, y), rest.GetPixel(x, y));
    }

    private static double Seen(SKBitmap one, SKBitmap other, Rect place, int scale) =>
        Rings(place, scale, (x, y) => ColorMath.Apart(one.GetPixel(x, y), other.GetPixel(x, y)) >= 10);

    // How thick a ring round the control the pixels counted would make, in the window's own pixels.
    private static double Rings(Rect place, int scale, Func<int, int, bool> counts)
    {
        var area = place.Inflate(Reach) * scale;
        var count = Enumerable.Range((int)area.Y, (int)area.Height).Sum(y => Enumerable.Range((int)area.X, (int)area.Width).Count(x => counts(x, y)));
        return count / (2 * (place.Width + place.Height) * scale * scale);
    }
}
