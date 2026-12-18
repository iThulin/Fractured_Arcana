using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// ============================================================
// FightSimStats.cs  (dev tooling)
//
// Purpose:        Collects what happened in each simulated fight
//                 (damage by side, by card half, by enemy kind)
//                 and writes the CSVs and the summary report.
//                 Listens to Unit.DamageResolved, which fires
//                 once per real hit after mitigation.
// Layer:          Dev
// Collaborators:  FightSimRunner (fight boundaries),
//                 CombatManager.Autopilot.cs (cast and strike
//                 brackets), Unit.DamageResolved
// See:            docs/fight_simulator_v1.md
// ============================================================

public static class FightSimStats
{
    public sealed class FightRow
    {
        public int Index;
        public string Region = "", Tier = "", Composition = "", Objective = "", School = "", Party = "";
        public int Seed;
        public float Difficulty;
        public List<string> EnemyIds = new();
        public string Result = "", EndKind = "";
        public int Rounds, EnemiesFielded, EnemiesKilled, PartyDowned, PartyUnits;
        public int DamageDealt, DamageTaken, AbsorbedByEnemies, AbsorbedByParty;
        public int Casts, Strikes, Moves;
        public int PartyHealthEnd, PartyHealthMax;
        public double WallSeconds;
    }

    public sealed class CardAgg
    {
        public int Casts, FailedTries, Damage, Kills, FightsIn, WinsIn;
        public HashSet<int> Fights = new();
        public int SupportCasts;
    }

    public sealed class EnemyAgg
    {
        public string Label = "";
        public int Appearances, Killed, DamageDealt, DamageTaken, FightsIn, LossesIn;
        public HashSet<int> Fights = new();
    }

    public static readonly List<FightRow> Fights = new();
    public static readonly Dictionary<string, CardAgg> Cards = new();
    public static readonly Dictionary<string, EnemyAgg> Enemies = new();

    private static FightRow _cur;
    private static string _castKey;
    private static bool _castIsSupport;
    private static Unit _striker;
    private static readonly HashSet<string> _castThisFight = new();
    private static readonly HashSet<string> _enemiesThisFight = new();
    private static readonly HashSet<Unit> _enemyUnitsSeen = new();
    private static readonly HashSet<Unit> _enemyUnitsKilled = new();
    private static bool _hooked;

    public static void BeginFight(FightRow row)
    {
        if (!_hooked)
        {
            Unit.DamageResolved += OnDamage;
            _hooked = true;
        }
        _cur = row;
        _castKey = null;
        _striker = null;
        _castThisFight.Clear();
        _enemiesThisFight.Clear();
        _enemyUnitsSeen.Clear();
        _enemyUnitsKilled.Clear();
    }

    /// <summary>Records who the party is facing. Safe to call every round: each unit
    /// counts once, so reinforcements and mid-fight spawns join when they arrive.</summary>
    public static void NoteEnemies(IEnumerable<Unit> enemies)
    {
        if (_cur == null)
            return;
        foreach (var e in enemies)
        {
            if (e == null || !GodotObject.IsInstanceValid(e) || e.IsMapObject || e.IsStructure)
                continue;
            if (!_enemyUnitsSeen.Add(e))
                continue;
            string id = EnemyKey(e);
            var agg = EnemyFor(id, e);
            agg.Appearances++;
            if (_enemiesThisFight.Add(id))
            {
                agg.FightsIn++;
                agg.Fights.Add(_cur.Index);
            }
            _cur.EnemyIds.Add(id);
        }
    }

    public static void BeginCast(Card card, bool top, string kind)
    {
        var half = top ? card.TopHalf : card.BottomHalf;
        string id = string.IsNullOrEmpty(card.BlueprintId) ? card.CardName : card.BlueprintId;
        _castKey = $"{id}|{(top ? "top" : "bottom")}|{half?.Name ?? ""}";
        _castIsSupport = kind == "support";
    }

    public static void EndCast(bool cast)
    {
        if (_castKey != null)
        {
            var agg = CardFor(_castKey);
            if (cast)
            {
                agg.Casts++;
                if (_castIsSupport)
                    agg.SupportCasts++;
                if (_cur != null)
                {
                    _cur.Casts++;
                    if (agg.Fights.Add(_cur.Index))
                        agg.FightsIn++;
                    _castThisFight.Add(_castKey);
                }
            }
            else
                agg.FailedTries++;
        }
        _castKey = null;
    }

    public static void BeginStrike(Unit u) => _striker = u;

    public static void EndStrike(bool landed)
    {
        if (landed && _striker != null)
        {
            CardFor($"strike|{_striker.DisplayName}|martial strike").Casts++;
            if (_cur != null)
                _cur.Strikes++;
        }
        _striker = null;
    }

    public static void NoteMove()
    {
        if (_cur != null)
            _cur.Moves++;
    }

    private static void OnDamage(Unit victim, Unit source, int hpLoss, int absorbed)
    {
        if (_cur == null || victim == null)
            return;
        bool victimIsEnemy = victim.TeamId != 0;
        if (victimIsEnemy)
        {
            if (victim.IsMapObject || victim.IsStructure)
                return;
            _cur.DamageDealt += hpLoss;
            _cur.AbsorbedByEnemies += absorbed;
            var ea = EnemyFor(EnemyKey(victim), victim);
            ea.DamageTaken += hpLoss;
            // A unit dies once. Later hits on a corpse still in the list do not count again.
            bool killed = !victim.Stats.IsAlive && hpLoss > 0 && _enemyUnitsKilled.Add(victim);
            if (killed)
                ea.Killed++;
            string key = _castKey ?? (_striker != null ? $"strike|{_striker.DisplayName}|martial strike" : null);
            if (key != null)
            {
                var ca = CardFor(key);
                ca.Damage += hpLoss;
                if (killed)
                    ca.Kills++;
                if (_striker != null && _castKey == null && _cur != null)
                {
                    if (ca.Fights.Add(_cur.Index))
                        ca.FightsIn++;
                    _castThisFight.Add(key);
                }
            }
            else
            {
                var other = CardFor("other|indirect|ticks, reactions, summons, map");
                other.Damage += hpLoss;
                if (killed)
                    other.Kills++;
            }
        }
        else
        {
            _cur.DamageTaken += hpLoss;
            _cur.AbsorbedByParty += absorbed;
            if (source != null && GodotObject.IsInstanceValid(source) && source.TeamId != 0
                && !source.IsMapObject && !source.IsStructure)
                EnemyFor(EnemyKey(source), source).DamageDealt += hpLoss;
        }
    }

    public static void EndFight(bool won)
    {
        if (_cur == null)
            return;
        foreach (var key in _castThisFight)
            if (won)
                CardFor(key).WinsIn++;
        foreach (var id in _enemiesThisFight)
            if (!won)
                Enemies[id].LossesIn++;
        Fights.Add(_cur);
        _cur = null;
        _castKey = null;
        _striker = null;
    }

    private static string EnemyKey(Unit u) =>
        !string.IsNullOrEmpty(u.DefinitionId) ? u.DefinitionId : (u.DisplayName ?? u.Name);

    private static EnemyAgg EnemyFor(string id, Unit u)
    {
        if (!Enemies.TryGetValue(id, out var a))
        {
            a = new EnemyAgg { Label = UnitRegistry.Get(id)?.ThreatLabel ?? u?.DisplayName ?? id };
            Enemies[id] = a;
        }
        return a;
    }

    private static CardAgg CardFor(string key)
    {
        if (!Cards.TryGetValue(key, out var a))
        {
            a = new CardAgg();
            Cards[key] = a;
        }
        return a;
    }

    // ── Output ──────────────────────────────────────────────────────────────

    private static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    private static string P(double v) => (v * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

    private static string Csv(params object[] cells) =>
        string.Join(",", cells.Select(c =>
        {
            string s = Convert.ToString(c, CultureInfo.InvariantCulture) ?? "";
            return s.Contains(',') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }));

    public static void Write(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);

        var fights = new StringBuilder();
        fights.AppendLine("index,region,tier,composition,objective,school,party,seed,difficulty,enemies,result,end_kind,rounds,fielded,killed,party_downed,party_units,damage_dealt,damage_taken,absorbed_by_enemies,absorbed_by_party,casts,strikes,moves,party_hp_end,party_hp_max,wall_seconds");
        foreach (var f in Fights)
            fights.AppendLine(Csv(f.Index, f.Region, f.Tier, f.Composition, f.Objective, f.School, f.Party, f.Seed,
                F(f.Difficulty), string.Join("|", f.EnemyIds), f.Result, f.EndKind, f.Rounds, f.EnemiesFielded,
                f.EnemiesKilled, f.PartyDowned, f.PartyUnits, f.DamageDealt, f.DamageTaken, f.AbsorbedByEnemies,
                f.AbsorbedByParty, f.Casts, f.Strikes, f.Moves, f.PartyHealthEnd, f.PartyHealthMax, F(f.WallSeconds)));
        Save(dir + "/fights.csv", fights.ToString());

        var cards = new StringBuilder();
        cards.AppendLine("card,half,half_name,casts,support_casts,failed_tries,damage,kills,damage_per_cast,fights_in,wins_in,win_rate_when_cast");
        foreach (var kv in Cards.OrderByDescending(k => k.Value.Damage))
        {
            var p = kv.Key.Split('|');
            var a = kv.Value;
            cards.AppendLine(Csv(p[0], p.Length > 1 ? p[1] : "", p.Length > 2 ? p[2] : "", a.Casts, a.SupportCasts,
                a.FailedTries, a.Damage, a.Kills, F(a.Casts > 0 ? (double)a.Damage / a.Casts : 0), a.FightsIn, a.WinsIn,
                a.FightsIn > 0 ? F(100.0 * a.WinsIn / a.FightsIn) : ""));
        }
        Save(dir + "/cards.csv", cards.ToString());

        var enemies = new StringBuilder();
        enemies.AppendLine("unit,label,appearances,killed,damage_dealt,damage_taken,dealt_per_appearance,taken_per_appearance,fights_in,party_losses_in,party_loss_rate");
        foreach (var kv in Enemies.OrderBy(k => k.Key))
        {
            var a = kv.Value;
            enemies.AppendLine(Csv(kv.Key, a.Label, a.Appearances, a.Killed, a.DamageDealt, a.DamageTaken,
                F(a.Appearances > 0 ? (double)a.DamageDealt / a.Appearances : 0),
                F(a.Appearances > 0 ? (double)a.DamageTaken / a.Appearances : 0),
                a.FightsIn, a.LossesIn, a.FightsIn > 0 ? F(100.0 * a.LossesIn / a.FightsIn) : ""));
        }
        Save(dir + "/enemies.csv", enemies.ToString());

        Save(dir + "/summary.md", Summary());
    }

    private static void Save(string path, string text)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (f == null)
        {
            GD.PrintErr($"[FightSim] cannot write {path}: {FileAccess.GetOpenError()}");
            return;
        }
        f.StoreString(text);
    }

    public static string Summary()
    {
        var sb = new StringBuilder();
        int n = Fights.Count;
        sb.AppendLine($"# Fight simulator summary ({n} fights)");
        sb.AppendLine();
        if (n == 0)
            return sb.ToString();

        void Group(string title, Func<FightRow, string> key)
        {
            sb.AppendLine($"## By {title}");
            sb.AppendLine();
            sb.AppendLine("| " + title + " | fights | win | loss | timeout or stall | rounds (wins) | dealt | taken | party downed |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var g in Fights.GroupBy(key).OrderBy(g => g.Key))
            {
                int c = g.Count();
                int w = g.Count(f => f.Result == "Victory");
                int l = g.Count(f => f.Result == "Defeat");
                int t = c - w - l;
                var wins = g.Where(f => f.Result == "Victory").ToList();
                string rounds = wins.Count > 0 ? F(wins.Average(f => f.Rounds)) : "-";
                sb.AppendLine($"| {g.Key} | {c} | {P((double)w / c)} | {P((double)l / c)} | {P((double)t / c)} | {rounds} | " +
                              $"{F(g.Average(f => f.DamageDealt))} | {F(g.Average(f => f.DamageTaken))} | {F(g.Average(f => f.PartyDowned))} |");
            }
            sb.AppendLine();
        }

        Group("all", _ => "all");
        Group("tier", f => f.Tier);
        Group("objective", f => f.Objective);
        Group("region", f => f.Region);

        sb.AppendLine("## Hardest compositions (lowest win rate, then most damage taken)");
        sb.AppendLine();
        sb.AppendLine("| region | tier | composition | fights | win | avg rounds | avg taken |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var g in Fights.GroupBy(f => (f.Region, f.Tier, f.Composition))
                     .OrderBy(g => (double)g.Count(f => f.Result == "Victory") / g.Count())
                     .ThenByDescending(g => g.Average(f => f.DamageTaken)).Take(15))
            sb.AppendLine($"| {g.Key.Region} | {g.Key.Tier} | {g.Key.Composition} | {g.Count()} | " +
                          $"{P((double)g.Count(f => f.Result == "Victory") / g.Count())} | {F(g.Average(f => f.Rounds))} | {F(g.Average(f => f.DamageTaken))} |");
        sb.AppendLine();

        var enemyRows = Enemies.Where(e => e.Value.Appearances >= 3).ToList();
        if (enemyRows.Count > 0)
        {
            double mean = enemyRows.Average(e => (double)e.Value.DamageDealt / e.Value.Appearances);
            double sd = Math.Sqrt(enemyRows.Average(e => Math.Pow((double)e.Value.DamageDealt / e.Value.Appearances - mean, 2)));
            sb.AppendLine($"## Enemy outliers (damage dealt per appearance; mean {F(mean)}, sd {F(sd)}; units seen 3+ times)");
            sb.AppendLine();
            sb.AppendLine("| unit | label | seen | dealt per appearance | z | taken per appearance | killed | party loss rate when present |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var kv in enemyRows.OrderByDescending(e => (double)e.Value.DamageDealt / e.Value.Appearances))
            {
                var a = kv.Value;
                double dpa = (double)a.DamageDealt / a.Appearances;
                double z = sd > 0 ? (dpa - mean) / sd : 0;
                sb.AppendLine($"| {kv.Key} | {a.Label} | {a.Appearances} | {F(dpa)} | {F(z)} | {F((double)a.DamageTaken / a.Appearances)} | " +
                              $"{P((double)a.Killed / a.Appearances)} | {P(a.FightsIn > 0 ? (double)a.LossesIn / a.FightsIn : 0)} |");
            }
            sb.AppendLine();
        }

        sb.AppendLine("## Card halves (top 25 by total damage)");
        sb.AppendLine();
        sb.AppendLine("| card | half | casts | damage | per cast | kills | win rate when cast |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var kv in Cards.OrderByDescending(c => c.Value.Damage).Take(25))
        {
            var p = kv.Key.Split('|');
            var a = kv.Value;
            sb.AppendLine($"| {p[0]} | {(p.Length > 2 ? p[2] + " (" + p[1] + ")" : "")} | {a.Casts} | {a.Damage} | " +
                          $"{F(a.Casts > 0 ? (double)a.Damage / a.Casts : 0)} | {a.Kills} | {(a.FightsIn > 0 ? P((double)a.WinsIn / a.FightsIn) : "-")} |");
        }
        sb.AppendLine();

        var never = Cards.Where(c => c.Value.Casts == 0 && c.Value.FailedTries > 0 && !c.Key.StartsWith("strike|") && !c.Key.StartsWith("other|")).ToList();
        if (never.Count > 0)
        {
            sb.AppendLine("## Halves the policy tried and could never cast");
            sb.AppendLine();
            foreach (var kv in never.OrderByDescending(c => c.Value.FailedTries))
                sb.AppendLine($"- {kv.Key.Replace('|', ' ')} ({kv.Value.FailedTries} tries)");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
