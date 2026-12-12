using System.Windows;

namespace VeLoPlayer.Services;

/// <summary>VeLo Player ships with one interface language: English (left-to-right).</summary>
public static class LanguageService
{
    public static bool IsPersian => false;
    public static FlowDirection CurrentFlowDirection => FlowDirection.LeftToRight;

    public static void Apply(string? language)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var english = new ResourceDictionary
        {
            Source = new Uri("/VeLoPlayer;component/Languages/English.xaml", UriKind.Relative)
        };

        var existingIndex = -1;
        for (var index = 0; index < dictionaries.Count; index++)
        {
            var source = dictionaries[index].Source?.OriginalString ?? string.Empty;
            if (source.Contains("/Languages/", StringComparison.OrdinalIgnoreCase))
            {
                existingIndex = index;
                break;
            }
        }

        if (existingIndex >= 0) dictionaries[existingIndex] = english;
        else dictionaries.Insert(Math.Min(1, dictionaries.Count), english);
    }

    public static string Text(string key)
        => Application.Current?.TryFindResource(key)?.ToString() ?? key;
}
