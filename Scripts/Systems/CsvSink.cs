using Godot;
using System.Text;

// ============================================================
// CsvSink.cs
//
// Purpose:        The one way a telemetry file grows by a line: make the
//                 folder, write the header into a new file, append, and
//                 quote the fields that need it. The writers keep their
//                 own columns and their own on and off switch. The
//                 dashboard in tools/combat_playtest reads these files,
//                 so column names stay as they are.
// Layer:          System (write-only; nothing in play reads it)
// Collaborators:  CombatTelemetry, RunEventLog, NegotiationTelemetry,
//                 CombatManager.EnemyActions
// ============================================================

public static class CsvSink
{
    /// <summary>Append one line. A file that does not exist yet starts with the header, when
    /// there is one. A file that cannot be opened is reported under the writer's name and
    /// never stops play.</summary>
    public static void AppendLine(string path, string header, string line, string writer)
    {
        using var file = OpenAppend(path, header, writer);
        file?.StoreLine(line);
    }

    internal static FileAccess OpenAppend(string path, string header, string writer)
    {
        string dir = path.GetBaseDir();
        if (!DirAccess.DirExistsAbsolute(dir))
        {
            DirAccess.MakeDirRecursiveAbsolute(dir);
        }

        bool existed = FileAccess.FileExists(path);
        var file = FileAccess.Open(path,
            existed ? FileAccess.ModeFlags.ReadWrite : FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PrintErr($"[{writer}] Cannot open {path}: {FileAccess.GetOpenError()}");
            return null;
        }
        if (existed)
        {
            file.SeekEnd();
        }
        else if (header != null)
        {
            file.StoreLine(header);
        }
        return file;
    }

    /// <summary>Joins fields into a CSV line, quoting anything containing a comma, quote, or
    /// newline.</summary>
    public static string Row(params string[] fields)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < fields.Length; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }
            string v = fields[i] ?? "";
            if (v.IndexOfAny(new[] { ',', '"', '\n' }) >= 0)
            {
                sb.Append('"').Append(v.Replace("\"", "\"\"")).Append('"');
            }
            else
            {
                sb.Append(v);
            }
        }
        return sb.ToString();
    }
}
