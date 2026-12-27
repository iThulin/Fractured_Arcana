using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// JsonData.cs
//
// Purpose:        The one way authored JSON under res://Data is read.
//                 Every loader had its own copy of the open, parse and
//                 report steps, and each failed in its own way. A file
//                 that cannot be parsed now always reads as nothing, and
//                 always says which loader wanted it and what is wrong.
//                 What is cached, and for how long, stays with the
//                 loader, as does any check of what the file says.
//
//                 Save files do not come through here (SaveFiles.cs).
// Layer:          Data
// Collaborators:  Every loader and registry of authored data
// ============================================================

public static class JsonData
{
    /// <summary>How authored data is read: camelCase names, public fields, and forgiving of
    /// letter case, comments and a comma after the last entry.</summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        IncludeFields = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>One file as <typeparamref name="T"/>, or its default (null) when the file is
    /// missing or cannot be parsed. Both are reported under the reader's name. A file that may
    /// rightly be missing is <paramref name="optional"/>, and its absence is only a note in the
    /// log.</summary>
    public static T Read<T>(string path, string reader, JsonSerializerOptions options = null, bool optional = false)
    {
        if (!FileAccess.FileExists(path))
        {
            if (optional)
            {
                GD.Print($"[{reader}] No file at {path}");
            }
            else
            {
                GD.PushError($"[{reader}] {path} is missing.");
            }
            return default;
        }
        try
        {
            using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PushError($"[{reader}] Cannot open {path}: {FileAccess.GetOpenError()}");
                return default;
            }
            return JsonSerializer.Deserialize<T>(file.GetAsText(), options ?? Options);
        }
        catch (Exception e)
        {
            GD.PushError($"[{reader}] Cannot read {path}: {e.Message}");
            return default;
        }
    }

    /// <summary>The names of the .json files in a folder, in the folder's own order, or by name
    /// when <paramref name="sorted"/>. Empty when there is no such folder, which is noted in the
    /// log. The folder is opened as res:// because GlobalizePath does not work in an exported
    /// build.</summary>
    public static List<string> Files(string folder, string reader, bool sorted = false)
    {
        var names = new List<string>();
        using var dir = DirAccess.Open(folder);
        if (dir == null)
        {
            GD.PrintErr($"[{reader}] No folder at {folder}");
            return names;
        }
        dir.ListDirBegin();
        for (string name = dir.GetNext(); name != ""; name = dir.GetNext())
        {
            if (!dir.CurrentIsDir() && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                names.Add(name);
            }
        }
        dir.ListDirEnd();
        if (sorted)
        {
            names.Sort(StringComparer.Ordinal);
        }
        return names;
    }
}
