using Godot;
using System.Collections.Generic;   // GetValueOrDefault extension

// ============================================================
// NegotiationTelemetry.cs
//
// Purpose:        One CSV row per resolved negotiation, appended
//                 to user://negotiation_telemetry.csv. The
//                 playtest data source for the tuning loop.
//                 v3 columns: goodwill at close, par, surplus,
//                 grievance, squeeze flags, token plays.
//                 Writes a NEW file name so v2 rows never
//                 misalign with v3 columns.
// Layer:          System (write-only sink; no game reads)
// Collaborators:  NegotiationManager.cs (caller, at resolution),
//                 NegotiationState.cs (PlayedCounts + flags),
//                 DealRecord.cs (outcome fields)
// ============================================================

/// <summary>Appends one CSV row per resolved negotiation to
/// user://negotiation_telemetry_v3.csv (header written on create).
/// Fire-and-forget: failures log and never interrupt play.</summary>
public static class NegotiationTelemetry
{
    private const string PATH = "user://negotiation_telemetry_v3.csv";

    private const string HEADER =
        "when,school,archetype,encounterId,outcome,stars,surplus,par,gold,rep,supplies,mood," +
        "turns,goodwillEnd,patienceLeft,grievance,squeezeOffered,squeezeHeld,squeezeBlinked," +
        "schoolMoveUsed,charm,persuade,connections,intimidate,demonstration,offering,insight,patience";

    [System.Diagnostics.Conditional("DEBUG")]
    public static void Record(DealRecord record, NegotiationState state)
    {
        try
        {
            var fields = new List<string>
            {
                $"{record.When}", $"{state.School}", $"{record.Archetype}", $"{record.EncounterId}",
                $"{record.Outcome}", $"{record.Stars}", $"{record.Score}", $"{state.Par}",
                $"{record.Gold}", $"{record.Reputation}", $"{record.Supplies}", $"{record.Zone}",
                $"{record.Turns}", $"{state.Goodwill}", $"{state.Patience}",
                state.HasGrievance ? "1" : "0",
                state.SqueezeWasOffered ? "1" : "0",
                state.SqueezeWasHeld ? "1" : "0",
                state.SqueezeDidBlink ? "1" : "0",
                state.SchoolMoveUsed ? "1" : "0",
            };
            var toks = new[]
            {
                LeverageToken.Charm, LeverageToken.Persuade, LeverageToken.Connections,
                LeverageToken.Intimidate, LeverageToken.Demonstration,
                LeverageToken.Offering, LeverageToken.Insight, LeverageToken.Patience,
            };
            foreach (var tok in toks)
            {
                fields.Add($"{state.PlayedCounts.GetValueOrDefault(tok)}");
            }
            CsvSink.AppendLine(PATH, HEADER, CsvSink.Row(fields.ToArray()), "NegotiationTelemetry");
        }
        catch (System.Exception e)
        {
            GD.PrintErr($"NegotiationTelemetry: {e.Message}");
        }
    }
}
