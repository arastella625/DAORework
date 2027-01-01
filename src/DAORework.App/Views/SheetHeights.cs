using Avalonia.Data.Converters;

namespace DAORework.App.Views;

/// <summary>
/// How tall the part of a preview that scrolls can be, in a window of any height, so the buttons under it always show
/// (ADR-0066 §4). Checked at the smallest window by RealScaleKeepEachTests and PreviewSheetScreenTests.
/// </summary>
public static class SheetHeights
{
    /// <summary>What the sheet's frame, its buttons and the room around it take up.</summary>
    private const double TakenUp = 150;
    private const double PlanShare = 0.3;
    private const double SmallestPlan = 130;
    private const double TallestPlan = 220;
    private const double Between = 8;

    /// <summary>Gets the height for all of a preview.</summary>
    public static FuncValueConverter<double, double> All { get; } = new(window => window - TakenUp);

    /// <summary>Gets the height for a plan with a long list under it, enough for its summary, notes and <i>Show details</i>.</summary>
    public static FuncValueConverter<double, double> PlanFor { get; } = new(Plan);

    /// <summary>Gets the height for that list.</summary>
    public static FuncValueConverter<double, double> ListFor { get; } = new(window => window - TakenUp - Between - Plan(window));

    private static double Plan(double window) => Math.Clamp(window * PlanShare, SmallestPlan, TallestPlan);
}
