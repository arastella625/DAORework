using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

public sealed class PictureOrderTests
{
    private static readonly string[] _pictures = ["shots/front.png", "shots/side.jpg", "pictures/mine.png"];

    [Fact]
    public void AnAddedPicture_Leads()
    {
        Assert.Equal(["pictures/new.png", .. _pictures], PictureOrder.WithAdded(_pictures, "pictures/new.png"));
    }

    [Fact]
    public void AddingAPictureAlreadyThere_OnlyMovesItFirst()
    {
        Assert.Equal(["PICTURES/MINE.png", "shots/front.png", "shots/side.jpg"], PictureOrder.WithAdded(_pictures, "PICTURES/MINE.png"));
    }

    [Fact]
    public void APickedPicture_LeadsAndTheRestKeepTheirOrder()
    {
        Assert.Equal(["shots/side.jpg", "shots/front.png", "pictures/mine.png"], PictureOrder.WithLead(_pictures, "Shots/Side.JPG"));
    }

    [Fact]
    public void APictureTheModDoesntHave_CantLead()
    {
        Assert.Null(PictureOrder.WithLead(_pictures, "shots/other.png"));
    }
}
