namespace DAORework.App.Themes;

/// <summary>Where a layer of the backdrop fades out, so nothing in it ends in a line.</summary>
public enum HeaderFade
{
    None,

    /// <summary>Toward the band's top, so a wood, smoke or wisps don't end in a line under the clear sky.</summary>
    Top,

    /// <summary>In at the band's bottom and out at its top, for what rises through it.</summary>
    TopAndBottom,
}
