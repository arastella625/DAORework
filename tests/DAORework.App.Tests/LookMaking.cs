using DAORework.App.ViewModels;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Make your own</i> as a player answers it: the sheet asks a name, and <i>Make it</i> takes it.</summary>
internal static class LookMaking
{
    /// <summary>Makes a look named <paramref name="name"/>, or the free name the sheet fills in.</summary>
    public static async Task MakeYourOwnAsync(this LookListViewModel looks, string? name = null)
    {
        var making = looks.MakeYourOwnCommand.ExecuteAsync(null); // The sheet is up once this returns.
        Assert.True(looks.Naming.IsAsking, "Make your own didn't ask for a name.");
        if (name is not null)
        {
            looks.Naming.Name = name;
        }

        looks.Naming.MakeItCommand.Execute(null);
        Assert.False(looks.Naming.IsAsking, $"The sheet refused \"{looks.Naming.Name}\": {looks.Naming.Problem}"); // Fails, not waits.
        await making;
    }
}
