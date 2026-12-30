#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CampusLooksWalk.cs  (partial of SceneMomentDrill)
//
// Purpose:        Check what the campus looks like: every building and
//                 landmark has a model for each tier it can reach, no two
//                 tiers are the same, none reaches past its own ground,
//                 and a project shows its foundation, its scaffold, its
//                 finished shell and, after an attack, its ruin. Run as a
//                 part of the campus walk (--verify-campus-projects,
//                 FA_PART=looks).
// Layer:          Debug tools
// Collaborators:  CampusProjectDrill.cs (the walk), BuildingMeshLibrary.cs,
//                 CampusScaffold.cs, tools/generate_campus_buildings.py
// See:            docs/eternal_academy_v1.md section 17
// ============================================================

public partial class SceneMomentDrill
{
    private const float HexReach = 1.0f;   // a hex's corner
    private const int MostSurfaces = 16;   // paints in one tier: each is one more thing to draw

    private async Task WalkLooks(CampusGridManager grounds)
    {
        var wrong = new List<string>();
        foreach (Building building in BuildingDatabase.LoadAll())
        {
            float reach = CampusGridManager.GetFootprintHexes(building, Vector2I.Zero, 0).Max(h => FromMiddle(h)) + HexReach;
            CheckLooks(building.Id, building.Tiers.Count, reach, wrong);
        }
        foreach (CampusLandmarkData landmark in CampusLandmarkRegistry.All)
        {
            CheckLooks(landmark.Id, landmark.Id == CampusLandmarkRegistry.CeremonyHallId ? 1 : 3, HexReach, wrong);
        }
        Check("every building and landmark has its own look at every tier", wrong.Count == 0, string.Join("; ", wrong));

        // A foundation, a scaffold and a shell, in that order, on three buildings.
        GuildSaveData save = SaveManager.ActiveSave;
        CampusMapSaveData map = save.Ledger.CampusMap;
        for (int i = 0; i < 4; i++)
        {
            CampusDistrict next = map.Districts.First(d => map.CanAnnex(d.Q, d.R));
            map.UnlockDistrict(next.Q, next.R);
        }
        grounds.LoadFromSave(map, save.Buildings);
        save.Cycle.Gold = save.Cycle.BuildMaterials = 2000;
        string[] shown = { "scriptorum", "scribes_tower", "embassy", "courier_station", "undercroft", "enchanters_workshop", "dissolution_chamber", "scrying_chambers",
                           "teleport_sigil", SchoolSeats.HoursId, SchoolSeats.ManufactoryId, "crucible_of_storms" };
        int tier = 0;
        foreach (string id in shown.Reverse())
        {
            BuildingSaveData entry = CampusBuildings.Find(save, id);
            entry.Tier = 1 + tier++ % 3;
            entry.CurrentIntegrity = entry.MaxIntegrity;
            Building template = BuildingDatabase.GetTemplate(id);
            Vector2I at = map.Tiles.Select(t => new Vector2I(t.Q, t.R)).FirstOrDefault(c => grounds.CanPlaceBuilding(template, c, 0), new Vector2I(99, 99));
            if (at.X == 99)
            {
                entry.Tier = 0;   // the big circle may find no room
                continue;
            }
            grounds.PlaceBuilding(id, at, 0, save.Buildings);
        }
        CampusBuildings.Find(save, "arcane_library").Tier = 1;
        CampusBuildings.Find(save, "training_grounds").Tier = 1;
        CampusProjectDefinition library = CampusProjects.Get("arcane_library_2");
        CampusProjectDefinition yard = CampusProjects.Get("training_grounds_2");
        CampusProjects.TryContribute(save, library.Id, 10, 0);
        CampusProjects.TryContribute(save, yard.Id, CampusProjects.Remaining(save, yard).gold, CampusProjects.Remaining(save, yard).materials);
        Check("one project has just begun and one is paid", CampusProjects.PaidShare(save, library) is > 0f and < 0.5f && CampusProjects.PaidShare(save, yard) >= 1f);

        // An attack brings the workshop down.
        BuildingSaveData fallen = CampusBuildings.Find(save, "enchanters_workshop");
        fallen.ApplyDamage(fallen.CurrentIntegrity);
        CampusBlight.MarkRubble(save, fallen);
        SaveManager.Save();
        grounds.QueueFree();

        StrategicView city = await City();
        await Frames(30);
        Check("a building in ruins shows what is left of it, and its name", GetTree().Root.FindChildren("PoiLabel", nameof(Label3D), true, false).OfType<Label3D>()
            .Any(l => l.Text.EndsWith("(ruin)") && l.GetParent().GetNodeOrNull(BuildingMeshLibrary.InstanceName) != null));
        Check("a started project has its stakes or planks up", GetTree().Root.FindChildren(CampusScaffold.InstanceName, "", true, false).Count == 2);
        await Shot("60_looks");
        city.OpenTestCard("training_grounds");
        await Frames(20);
        await Shot("61_shell");
        city.OpenTestCard("arcane_library");
        await Frames(20);
        await Shot("62_foundation");
    }

    private static float FromMiddle(Vector2I hex)
        => new Vector2(1.5f * hex.X, Mathf.Sqrt(3f) * (hex.Y + hex.X / 2f)).Length();

    private static void CheckLooks(string id, int tiers, float reach, List<string> wrong)
    {
        int before = 0;
        for (int tier = 1; tier <= tiers; tier++)
        {
            Node3D look = BuildingMeshLibrary.TryInstantiate(id, tier, 0);
            if (look == null)
            {
                wrong.Add($"{id} has no scene");
                return;
            }
            int points = 0;
            foreach (MeshInstance3D part in look.GetChildren().OfType<MeshInstance3D>())
            {
                Vector3[] corners = part.Mesh.GetFaces().Select(p => part.Transform * p).ToArray();
                points += corners.Length;
                float far = corners.Max(p => new Vector2(p.X, p.Z).Length());
                float low = corners.Min(p => p.Y);
                if (far > reach || low < -0.02f)
                {
                    wrong.Add($"{id} tier {tier} reaches {far:0.00} of {reach:0.00}, down to {low:0.00}");
                }
                if (part.Mesh.GetSurfaceCount() > MostSurfaces)
                {
                    wrong.Add($"{id} tier {tier} has {part.Mesh.GetSurfaceCount()} paints");
                }
            }
            if (points <= before)
            {
                wrong.Add($"{id} tier {tier} adds nothing to tier {tier - 1}");
            }
            before = tiers == 3 && CampusLandmarkRegistry.Get(id) != null ? 0 : points;   // a restored ruin may be simpler than its rubble
            look.Free();
        }
        BuildingMeshLibrary.TryInstantiateRuin(id, tiers, 0)?.Free();
    }
}
#endif
