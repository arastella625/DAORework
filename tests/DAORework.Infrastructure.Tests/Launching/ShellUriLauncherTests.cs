using DAORework.Infrastructure.Launching;
using Xunit;

namespace DAORework.Infrastructure.Tests.Launching;

/// <summary>What to try when a link won't open (ADR-0022): a folder's path isn't said in the first line (VOICE.md 2).</summary>
public sealed class ShellUriLauncherTests
{
    [Theory]
    [InlineData("https://www.nexusmods.com/dragonage/mods/1", "Check that a default browser is set.")]
    [InlineData("steam://rungameid/17450", "Check that Steam is installed, or start the game from Steam.")]
    [InlineData("file:///C:/Users/Player/AppData/Roaming/DAORework/save-backups/Default/", "Open it from your file manager.")]
    public void AdviceFor_EachKindOfLink(string link, string advice)
    {
        Assert.Equal(advice, ShellUriLauncher.AdviceFor(new Uri(link)));
    }
}
