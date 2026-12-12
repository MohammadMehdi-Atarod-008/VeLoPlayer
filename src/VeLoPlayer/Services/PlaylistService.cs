using System.IO;
using VeLoPlayer.Models;

namespace VeLoPlayer.Services;

public sealed class PlaylistService
{
    public IReadOnlyList<TrackItem> Load(string path)
    {
        string ext = global::System.IO.Path.GetExtension(path).ToLowerInvariant();
        var lines = global::System.IO.File.ReadAllLines(path);
        string baseFolder = global::System.IO.Path.GetDirectoryName(global::System.IO.Path.GetFullPath(path))!;
        IEnumerable<string> entries;
        if (string.Equals(ext, ".pls", StringComparison.OrdinalIgnoreCase))
            entries = ParsePls(lines, baseFolder);
        else
            entries = ParseM3u(lines, baseFolder);
        return entries.Where(IsPlayableLocation).Select(CreateTrack).ToList();
    }

    public void SaveM3u(string path, IEnumerable<TrackItem> tracks)
    {
        var lines = new List<string> { "#EXTM3U" };
        foreach (var track in tracks)
        {
            lines.Add($"#EXTINF:-1,{track.Title}");
            lines.Add(track.Location);
        }
        global::System.IO.File.WriteAllLines(path, lines, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public void SavePls(string path, IEnumerable<TrackItem> tracks)
    {
        var list = tracks.ToList();
        var lines = new List<string> { "[playlist]", $"NumberOfEntries={list.Count}", "Version=2" };
        for (var i = 0; i < list.Count; i++)
        {
            lines.Add($"File{i + 1}={list[i].Location}");
            lines.Add($"Title{i + 1}={list[i].Title}");
            lines.Add($"Length{i + 1}=-1");
        }
        global::System.IO.File.WriteAllLines(path, lines, new System.Text.UTF8Encoding(false));
    }

    private static IEnumerable<string> ParseM3u(IEnumerable<string> lines, string baseFolder)
    {
        foreach (var raw in lines)
        {
            var value = raw.Trim();
            if (value.Length == 0 || value.StartsWith('#')) continue;
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && !uri.IsFile) yield return value;
            else yield return global::System.IO.Path.GetFullPath(global::System.IO.Path.IsPathRooted(value) ? value : global::System.IO.Path.Combine(baseFolder, value));
        }
    }

    private static IEnumerable<string> ParsePls(IEnumerable<string> lines, string baseFolder)
    {
        var entries = new List<(int Index, string Location)>();
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (!line.StartsWith("File", StringComparison.OrdinalIgnoreCase)) continue;
            var separator = line.IndexOf('=');
            if (separator <= 4 || separator == line.Length - 1) continue;
            if (!int.TryParse(line.AsSpan(4, separator - 4), out var index) || index < 1) continue;
            var value = line[(separator + 1)..].Trim();
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && !uri.IsFile)
                entries.Add((index, value));
            else
                entries.Add((index, global::System.IO.Path.GetFullPath(global::System.IO.Path.IsPathRooted(value) ? value : global::System.IO.Path.Combine(baseFolder, value))));
        }
        return entries.OrderBy(item => item.Index).Select(item => item.Location);
    }

    private static bool IsPlayableLocation(string location) =>
        Uri.TryCreate(location, UriKind.Absolute, out var uri) && (!uri.IsFile || global::System.IO.File.Exists(uri.LocalPath));

    private static TrackItem CreateTrack(string location)
    {
        var name = Uri.TryCreate(location, UriKind.Absolute, out var uri) && uri.IsFile
            ? global::System.IO.Path.GetFileNameWithoutExtension(uri.LocalPath)
            : (global::System.IO.Path.GetFileNameWithoutExtension(location) is { Length: > 0 } title ? title : location);
        return new TrackItem { Location = location, Title = name };
    }
}
