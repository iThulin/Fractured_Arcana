#if DEBUG
using Godot;

// AshfeldSeedProbe.cs
// Generate isolated field fixtures without touching a player's slots.
// Called only from the local performance runner.
public partial class AshfeldSeedProbe : Node
{
    public void Generate()
    {
        string folder = ProjectSettings.GlobalizePath("user://").Replace('\\', '/');
        if (!folder.Contains("/Codex outputs/ash-seeds-") || System.IO.Directory.Exists(folder + "/saves"))
            throw new System.InvalidOperationException("The seed probe requires a fresh scratch profile.");

        int slot = 0;
        foreach (int seed in new[] { 9, 20261, 104729 })
        {
            GD.Seed(5);
            SaveManager.NewGame(slot, "Field review", "Chronomancer");
            GuildSaveData save = SaveManager.ActiveSave;
            CycleState cycle = save.Cycle;
            cycle.WorldSeed = seed;
            save.Ledger.FoundingScenario = StartScenarioLoader.Load("ashfeld_reach");
            PrologueDirector.ForceComplete(save);
            CycleInitializer.EnsureSaveSeeded();
            CycleInitializer.EnsureCycleWorld();
            ExpeditionAnchors.EnsureCastleSited(cycle);
            ExpeditionAnchors.EnsureFieldPartySited(cycle);
            ExpeditionAnchors.EnsurePrimaryParty(cycle);
            ExpeditionAnchors.ReconcilePostings(cycle);
            SaveManager.Save();
            GD.Print($"PROBE seed {cycle.WorldSeed} slot {slot} home {cycle.World.HomeX},{cycle.World.HomeY}");
            slot++;
        }
    }
}
#endif
