using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CardFitVerifier.cs
//
// Purpose:        Lays out every card half at every upgrade tier on
//                 the real card scene and reports rules text that
//                 runs past the bottom of its box.
// Layer:          Dev tooling
// Collaborators:  CardUi.cs (the card face under test),
//                 CardUpgradeApplier.cs (the text at each tier),
//                 GameBootstrap.cs (--verify-card-fit)
// Usage:          godot --headless -- --verify-card-fit
// ============================================================

/// <summary>Checks that rules text fits on the card. Exit code 1 when any of it is cut off.</summary>
internal static class CardFitVerifier
{
    private const int MaxTier = 4;
    private const string CardScene = "res://Scenes/Cards/CardUI.tscn";

    internal static async void Run(Node host)
    {
        var tree = host.GetTree();
        var ui = GD.Load<PackedScene>(CardScene).Instantiate<CardUi>();
        ui.SetCard(CardDatabase.Blueprints[0].Prebuilt);
        host.AddChild(ui);
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        int halves = 0;
        var small = new List<string>();
        var cut = new List<string>();
        foreach (string id in CardDatabase.Blueprints.Select(bp => bp.Id).Distinct().OrderBy(id => id))
        {
            for (int tier = 0; tier <= MaxTier; tier++)
            {
                var card = CardUpgradeApplier.Apply(id, tier, tier);
                foreach (bool top in new[] { true, false })
                {
                    halves++;
                    var (needed, size) = ui.MeasureRules(top ? card.TopHalf : card.BottomHalf);
                    string where = $"{id} {(top ? "top" : "bottom")} T{tier}";
                    if (needed > UITheme.CardRulesMaxHeight)
                        cut.Add($"{where}: needs {needed:0} pixels, has {UITheme.CardRulesMaxHeight:0}");
                    else if (size < UITheme.CardRulesFontSize)
                        small.Add($"{where}: size {size}");
                }
            }
        }

        foreach (string line in small)
            GD.Print($"[CardFit] smaller text  {line}");
        foreach (string line in cut)
            GD.PrintErr($"[CardFit] CUT OFF  {line}");
        GD.Print($"[CardFit] {halves} halves: {cut.Count} cut off, {small.Count} in smaller text.");
        tree.Quit(cut.Count == 0 ? 0 : 1);
    }
}
