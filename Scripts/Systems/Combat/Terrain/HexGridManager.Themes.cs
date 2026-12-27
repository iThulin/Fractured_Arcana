using Godot;
using System;
using System.Collections.Generic;

// HexGridManager.Themes.cs: lighting and fog by overworld terrain
// Partial of HexGridManager. Split out for navigability; behaviour-neutral.
public partial class HexGridManager
{
    /// <summary>Optional per-theme lighting + fog. No-op unless a sun / WorldEnvironment is assigned.</summary>
    private void ApplyThemeAtmosphere()
    {
        if (ThemeSun == null && ThemeWorldEnvironment == null)
            return;

        Color sunColor;
        float sunEnergy;
        Color ambient;
        float ambientEnergy;
        Color fogColor;
        float fogDensity;

        switch (Theme)
        {
            case OverworldHex.TerrainType.Snow:
            case OverworldHex.TerrainType.Tundra:
                sunColor = new Color(0.85f, 0.92f, 1.0f);
                sunEnergy = 1.1f;
                ambient = new Color(0.70f, 0.80f, 1.0f);
                ambientEnergy = 0.6f;
                fogColor = new Color(0.85f, 0.90f, 1.0f);
                fogDensity = 0.02f;
                break;

            case OverworldHex.TerrainType.Volcanic:
                sunColor = new Color(1.0f, 0.70f, 0.45f);
                sunEnergy = 1.0f;
                ambient = new Color(0.50f, 0.35f, 0.30f);
                ambientEnergy = 0.5f;
                fogColor = new Color(0.60f, 0.30f, 0.20f);
                fogDensity = 0.03f;
                break;

            case OverworldHex.TerrainType.Ruins:
            case OverworldHex.TerrainType.Swamp:
                sunColor = new Color(0.80f, 0.95f, 0.75f);
                sunEnergy = 0.9f;
                ambient = new Color(0.50f, 0.60f, 0.45f);
                ambientEnergy = 0.5f;
                fogColor = new Color(0.60f, 0.70f, 0.55f);
                fogDensity = 0.015f;
                break;

            case OverworldHex.TerrainType.ArcaneGround:
            default:
                // Retuned 2026-07-15 for the Forward+ renderer (linear lighting):
                // ambient carries more of the lift than on Compatibility, whose
                // sRGB-space blending brightened shadowed blade faces for free.
                // Rough conversion used: ambient energy ×~1.8, sun ×1.2, fog ×0.6.
                sunColor = new Color(0.95f, 0.95f, 1.0f);
                sunEnergy = 1.2f;
                ambient = new Color(0.60f, 0.60f, 0.80f);
                ambientEnergy = 0.8f;
                fogColor = new Color(0.70f, 0.70f, 0.90f);
                fogDensity = 0.006f;
                break;
        }

        if (ThemeSun != null)
        {
            ThemeSun.LightColor = sunColor;
            ThemeSun.LightEnergy = sunEnergy;
        }

        if (ThemeWorldEnvironment?.Environment is Godot.Environment env)
        {
            env.AmbientLightColor = ambient;
            env.AmbientLightEnergy = ambientEnergy;
            env.FogEnabled = true;
            env.FogLightColor = fogColor;
            env.FogDensity = fogDensity;
        }

        // Outer vista rings + the backdrop plane melt toward this fog colour
        // (see HexGridManager.Vista.cs).
        ApplyHorizon(fogColor);
    }
}
