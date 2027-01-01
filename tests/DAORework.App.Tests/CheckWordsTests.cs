using System.Reflection;
using System.Text.RegularExpressions;
using DAORework.App.Tests.Themes;
using DAORework.App.ViewModels;
using DAORework.Core.Diagnostics;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The check in the window's own plain words (owner, 2026-12-19; docs/VOICE.md), the check's own under Details.</summary>
public sealed class CheckWordsTests
{
    public static TheoryData<string> Codes() =>
        new(typeof(DiagnosticCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)); // Every const there is a code string.

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryCodesWords_AreAboutTheGame_WithNoPathFileNameCodeOrHedgedPlural(string code)
    {
        foreach (var severity in Enum.GetValues<DiagnosticSeverity>())
        {
            if (CheckWords.For(new DiagnosticIssue(severity, code, "The rule's words.")) is not { } said)
            {
                continue;
            }

            foreach (var words in new[] { said.Says, said.Advice }.OfType<string>())
            {
                Assert.DoesNotContain("DAO_", words, StringComparison.Ordinal);
                Assert.DoesNotContain("(s)", words, StringComparison.Ordinal);
                Assert.DoesNotContain('\\', words);
                Assert.DoesNotMatch(@"\.(exe|xml|ini|dll|das)\b", words); // A file's name is a detail.
                Assert.DoesNotMatch(@"\b(executable|directory|runtime profile|large-address|bin_ship|WinSxS|LaunchTarget)\b", words);
                Assert.EndsWith(".", words, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>
    /// Every code a check rule names, and those it passes on from what it reads (each listed with where from), has the
    /// window's words or is written for players: a new code can't reach the window with a path in its first line.
    /// </summary>
    [Fact]
    public void EveryCodeTheCheckCanFind_HasTheWindowsWords_OrIsWrittenForPlayers()
    {
        string[] passedOn =
        [
            DiagnosticCodes.AddInsListUnreadable, // AddInClashRule, from DocumentsAddInsReader.
            DiagnosticCodes.InstallOverrideUnreadable, // InstallOverrideRule, from ReadInstallOverride.
            DiagnosticCodes.ModRecordUnreadable, // BinShipProgramsRule, from JsonDeploymentRecordStore.
            DiagnosticCodes.CatalogInvalid, // KnownItemsRule, from DetectKnownItems and the catalog.
            DiagnosticCodes.KnownItemUnreadable, // KnownItemsRule, from GameFileMatcher.
            DiagnosticCodes.KnownItemUnrecognized, // KnownItemsRule, from GameFileMatcher.
        ];
        var rules = Path.Combine(ViewsUseTokensTests.RepositoryRoot(), "src", "DAORework.Application", "Diagnostics", "Rules");
        var named = Directory.EnumerateFiles(rules, "*.cs")
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"DiagnosticCodes\.(\w+)").Select(match => match.Groups[1].Value))
            .Select(name => (string)typeof(DiagnosticCodes).GetField(name)!.GetRawConstantValue()!); // Each name is a const.

        var unsaid = named.Concat(passedOn).Distinct()
            .Where(code => !CheckWords.InTheirOwnWords.Contains(code))
            .Where(code => Enum.GetValues<DiagnosticSeverity>().Any(severity => CheckWords.For(new DiagnosticIssue(severity, code, "x")) is null));

        Assert.Empty(unsaid);
    }

    [Fact]
    public void OneCodeTwoFindings_TheProgramsFound_AndAFolderThatCouldntBeLookedIn_AreSaidApart()
    {
        var found = CheckWords.For(new DiagnosticIssue(DiagnosticSeverity.Info, DiagnosticCodes.InstallProgramFound, "The game's bin_ship folder holds 2 program(s)."));
        var unread = CheckWords.For(new DiagnosticIssue(DiagnosticSeverity.Warning, DiagnosticCodes.InstallProgramFound, "The game's bin_ship folder could not be read: denied"));

        Assert.StartsWith("Some programs in your game folder start with the game.", found?.Says, StringComparison.Ordinal);
        Assert.Equal("DAORework couldn't look in your game's program folder.", unread?.Says);
    }

    [Fact]
    public void FindingsSaidTheSameWay_ShareALine_WithEachOnesOwnWordsAndCodeUnderDetails()
    {
        DiagnosticIssue[] issues =
        [
            new(DiagnosticSeverity.Warning, DiagnosticCodes.InstallOverrideShared, "hair.dds is in both the install folder's override and the documents folder's.", "Keep one copy."),
            new(DiagnosticSeverity.Warning, DiagnosticCodes.SavesMany, "212 saved games; the load screen slows down past about 200."),
            new(DiagnosticSeverity.Warning, DiagnosticCodes.InstallOverrideShared, "3 more file name(s) are in both overrides."),
        ];

        var wrong = CheckOutcome.From(issues).Wrong;

        Assert.Equal(2, wrong.Count);
        Assert.Equal(CheckWords.For(issues[0])?.Says, wrong[0].Says);
        Assert.Equal(2, wrong[0].Found.Count);
        Assert.Equal(
            $"hair.dds is in both the install folder's override and the documents folder's. Keep one copy. ({DiagnosticCodes.InstallOverrideShared})\n"
                + $"3 more file name(s) are in both overrides. ({DiagnosticCodes.InstallOverrideShared})",
            wrong[0].Details);
        Assert.Equal("You have a lot of saves, which makes the load screen slow.", wrong[1].Says);
    }

    [Fact]
    public void ACodeWithoutWindowWords_IsSaidInItsOwn_WhichAreWrittenForPlayers()
    {
        var issue = new DiagnosticIssue(DiagnosticSeverity.Warning, DiagnosticCodes.KnownItemConflict, "Qwinn's Fixes and Dain's Fixes are both installed. They change the same quests.", "Source: example");

        var line = Assert.Single(CheckOutcome.From([issue]).Wrong);

        Assert.Equal((issue.Message, issue.Recommendation), (line.Says, line.Advice));
    }
}
