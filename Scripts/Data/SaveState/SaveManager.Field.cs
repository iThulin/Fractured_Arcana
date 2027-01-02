using Godot;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

// See docs/save_and_session_v1.md. Only the main thread may snapshot or publish.
// The worker owns the two buffers until both files have passed readback.
public static partial class SaveManager
{
    private static Task _fieldWrite;
    private static SaveSlotFiles _fieldFiles;
    private static Action _publishField;
    private static long _dirtyRevision;
    private static long _slotRevision;
    private static readonly MemoryStream _fieldLedger = new();
    private static readonly MemoryStream _fieldCycle = new();

    internal static void PrepareFieldBuffers()
    {
        if (ActiveSlot < 0 || _fieldWrite != null || Rehearsing) return;
        SaveSlotFiles files = Files(ActiveSlot);
        // Reserve from the last known sizes during setup. Bound speculative
        // allocation even if the slot contains an oversized file.
        void Reserve(MemoryStream stream, string path)
        {
            long size = SaveFiles.Size(path);
            if (size <= 0) return;
            int capacity = (int)Math.Min(size + 65536, 16 * 1024 * 1024);
            if (stream.Capacity < capacity) stream.Capacity = capacity;
        }
        Reserve(_fieldLedger, files.Ledger);
        Reserve(_fieldCycle, files.Cycle);
    }

    // A site checkpoint cannot be coalesced into an earlier travel snapshot.
    internal static void SaveFieldCheckpoint()
    {
        if (!SaveIdleField()) SaveIfDirty();
    }

    internal static bool SaveIdleField()
    {
        if (!_isDirty) return true;
        if (_fieldWrite != null) return false;
        if (ActiveSave == null || ActiveSlot < 0 || Rehearsing || SceneMoments.Current != null)
            return Save();

        PrepareActiveSave();
        GuildSaveData data = ActiveSave;
        int slot = ActiveSlot;
        SaveSlotFiles files = Files(slot);
        EnsureSaveDirectory();
        long ledger = data.Ledger.SaveSerial;
        long cycle = data.Cycle.SaveSerial;
        long serial = Math.Max(ledger, cycle) + 1;
        long dirty = _dirtyRevision;
        long revision = _slotRevision;
        SlotInfo info = SlotInfo.Of(slot, data);
        string a = ProjectSettings.GlobalizePath(files.Ledger + SaveFiles.FieldSuffix);
        string b = ProjectSettings.GlobalizePath(files.Cycle + SaveFiles.FieldSuffix);
        try
        {
            data.Ledger.SaveVersion = data.Cycle.SaveVersion = CURRENT_VERSION;
            data.Ledger.SaveSerial = data.Cycle.SaveSerial = serial;
            _fieldLedger.SetLength(0);
            _fieldCycle.SetLength(0);
            JsonSerializer.Serialize(_fieldLedger, data.Ledger, JsonOptions);
            JsonSerializer.Serialize(_fieldCycle, data.Cycle, JsonOptions);
        }
        finally
        {
            data.Ledger.SaveSerial = ledger;
            data.Cycle.SaveSerial = cycle;
        }

        _fieldFiles = files;
        _publishField = () =>
        {
            if (revision != _slotRevision || slot != ActiveSlot || data != ActiveSave ||
                Rehearsing || SceneMoments.Current != null || data.Cycle.SaveSerial != cycle ||
                data.Ledger.SaveSerial != ledger) return;
            KeepPreviousMoon(files, info);
            if (!SaveFiles.PublishField(files))
            {
                GD.PrintErr($"SaveManager: Could not publish field save for slot {slot}.");
                return;
            }
            data.Ledger.SaveSerial = data.Cycle.SaveSerial = serial;
            WriteInfo(files, info);
            if (dirty == _dirtyRevision) _isDirty = false;
            GD.Print($"SaveManager: Saved field slot {slot} (save {serial}).");
        };
        _fieldWrite = Task.Run(() =>
        {
            StageField<EternalLedger>(a, _fieldLedger);
            StageField<CycleState>(b, _fieldCycle);
        });
        return true;
    }

    private static void StageField<T>(string path, MemoryStream buffer)
    {
        using (var output = new FileStream(path, FileMode.Create, System.IO.FileAccess.Write, FileShare.None))
            buffer.WriteTo(output);
        using FileStream input = File.OpenRead(path);
        if (JsonSerializer.Deserialize<T>(input, JsonOptions) is null)
            throw new InvalidDataException($"Field save could not be read back from {path}.");
    }

    internal static void FinishFieldWrite(bool leaving = false)
    {
        if (_fieldWrite == null || (!leaving && !_fieldWrite.IsCompleted)) return;
        try
        {
            _fieldWrite.GetAwaiter().GetResult();
            _publishField();
        }
        catch (Exception error)
        {
            GD.PrintErr($"SaveManager: Field save failed. {error.Message}");
        }
        finally
        {
            _fieldWrite = null;
            _publishField = null;
            // A superseding checkpoint or failed readback can leave private files.
            SaveFiles.Delete(_fieldFiles.Ledger + SaveFiles.FieldSuffix);
            SaveFiles.Delete(_fieldFiles.Cycle + SaveFiles.FieldSuffix);
            _fieldFiles = null;
        }
    }
}
