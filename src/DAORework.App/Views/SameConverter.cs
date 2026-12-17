using Avalonia.Data.Converters;

namespace DAORework.App.Views;

/// <summary>Whether every value bound is the same, such as a tile's kind and the kind picked.</summary>
public static class SameConverter
{
    public static FuncMultiValueConverter<object?, bool> Instance { get; } = new(values => values.Distinct().Count() == 1);
}
