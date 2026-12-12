using System.Windows;

namespace VeLoPlayer.Services;

public static class ThemeService
{
    private static readonly Dictionary<string, string> ThemeFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Midnight Ember"] = "MidnightEmber.xaml",
        ["Graphite Blue"] = "GraphiteBlue.xaml",
        ["Porcelain"] = "Porcelain.xaml"
    };

    public static IReadOnlyList<string> Themes => ThemeFiles.Keys.ToList();

    public static void Apply(string? themeName)
    {
        if (!ThemeFiles.TryGetValue(themeName ?? string.Empty, out var file)) file = ThemeFiles["Midnight Ember"];
        var dictionary = new ResourceDictionary { Source = new Uri($"/VeLoPlayer;component/Themes/{file}", UriKind.Relative) };
        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count == 0) merged.Add(dictionary);
        else merged[0] = dictionary;
    }
}
