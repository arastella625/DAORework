using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>The primary button takes the accent, and only a destructive confirm is filled red (ADR-0016 rule 3).</summary>
public sealed class ButtonStyleTests
{
    [AvaloniaTheory]
    [InlineData("accent", "Accent", "OnAccent")]
    [InlineData("danger", "Danger", "TextPrimary")]
    public void ClassedButton_IsFilledWithItsTokenAndLabelledToPass(string buttonClass, string fill, string label)
    {
        var button = new Button { Content = buttonClass, Classes = { buttonClass } };
        var window = new Window { Content = button, Width = 200, Height = 80 };
        window.Show();

        var presenter = button.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");
        Assert.Equal(ThemeDictionaries.ColorOf(AppThemes.Default, fill), Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color);
        Assert.Equal(ThemeDictionaries.ColorOf(AppThemes.Default, label), Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Foreground).Color);
        window.Close();
    }

    /// <summary>Its style was lost once, when the name stopped being a toggle button, and every mod's name became a framed box.</summary>
    [AvaloniaFact]
    public void AModsName_ReadsAsText_UntilItHasTheFocus()
    {
        var button = new Button { Content = "Ashen Braids", Classes = { "rowName" } };
        var window = new Window { Content = button, Width = 200, Height = 80 };
        window.Show();

        var presenter = button.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color);
        Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(presenter.BorderBrush).Color);
        Assert.Equal(0, presenter.BoxShadow.Count);

        button.Focus(NavigationMethod.Tab);
        Assert.Equal(ThemeDictionaries.ColorOf(AppThemes.Default, "FocusGlow"), Assert.IsAssignableFrom<ISolidColorBrush>(presenter.BorderBrush).Color);
        window.Close();
    }
}
