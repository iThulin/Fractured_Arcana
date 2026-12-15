using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// VillageGenerator.cs
//
// Purpose:        Village variety, step 3. Makes a village from a seed,
//                 in the same shape Data/Places/village.json is written
//                 in (a PlaceLayout), so the board, the painting and the
//                 scenery do not know whether a place was drawn by hand
//                 or made here.
//
//                 Step 2 made every village on one skeleton (a street, a
//                 lane square across it, one landmark) and they read as
//                 one village. This one lays a village out as streets
//                 meeting at a centre:
//
//                   arms      two to four streets or lanes leaving the
//                             centre along the grid's six row directions,
//                             so they meet at 60 and 120 degrees as well
//                             as head on. An arm may bend once. Which
//                             way the whole village is turned is rolled.
//                   centre    a bare junction, or a round green or square
//                             of one of three sizes
//                   plan      bend, fork, tee, cross, street, or two ways
//                             past a market hall or across a river
//                   lots      houses, cottages, long houses, barns and
//                             ruins down both sides of every arm, some
//                             set back behind a fenced yard, some a few
//                             degrees off square; none where a street,
//                             the centre, the stream or another building
//                             already is
//                   landmarks none, one or two: a church, an inn, a tower
//                             or a ruined chapel on the centre's rim or
//                             at the head of an arm
//                   behind    sheds in the back yards, and cottages, barns
//                             and sheds off the streets altogether, each
//                             turned its own way; fenced and hedged
//                             paddocks with hayricks
//                   colours   one wall colour and one roof colour for the
//                             whole village, from five; one house in four
//                             has a second storey
//                   the rest  a stream with the street carried over it,
//                             a pond or a great tree on a green, copses
//                             behind the houses, a burnt village, a
//                             thinly built one
//                   fights    in by one arm and out by another (so most
//                             turn a corner), and a stand in the centre;
//                             an arm a fight leaves out is barricaded.
//                             The first two ways through are also laid
//                             out as advancing fights, in three stages
//                             with a gate across each arm's mouth
//
//                 Metres, the centre at 0,0 (see PlaceLayout.cs). A row
//                 of tiles runs along each of the six directions used
//                 here, and tiles are Tile apart along it, so a street
//                 through the centre, or one that bends a whole number
//                 of tiles out, is a clean row with clean rows beside it.
//
//                 The same seed and attempt always give the same village.
//                 It uses its own small generator, not Godot's and not
//                 System.Random, so that holds on every machine.
//
//                 Nothing here checks that a fight can be played.
//                 HexGridManager.Places.cs does (PlaceFightWorks), and
//                 asks for the next attempt when none passes.
// Layer:          System (generation)
// Collaborators:  PlaceLayout.cs (what it makes),
//                 HexGridManager.Places.cs (calls Generate, checks, builds)
// See:            docs/village_variety_v1.md
// ============================================================

public static class VillageGenerator
{
    /// <summary>A recipe's "place" that starts with this asks for a generated village.
    /// What follows is the authored place to use when no attempt passes the checks.</summary>
    public const string Prefix = "generated:";

    /// <summary>The distance between neighbouring tiles along a row.</summary>
    private const float Tile = 1.7320508f;

    /// <summary>How much of an arm a fight uses, measured from the centre's rim.</summary>
    private const float ArmFight = 16f;
    /// <summary>How much further the houses carry on, as scenery.</summary>
    private const float ArmBeyond = 18f;
    /// <summary>The short piece of an arm a stand in the centre uses.</summary>
    private const float MouthLength = 7f;
    /// <summary>How much of the arm it starts in an advancing fight uses: room for the
    /// party and the first defenders before the first gate.</summary>
    private const float ArmPush = 26f;
    /// <summary>How far out from the centre's rim a barricade or a gate crosses an arm.</summary>
    private const float GateOut = 0.9f;

    /// <summary>A street or a lane leaving the centre.</summary>
    private sealed class Arm
    {
        /// <summary>Which of the six directions it leaves the centre in.</summary>
        public int K;
        public bool Lane;
        /// <summary>From the centre outward: two points, or three when it bends.</summary>
        public readonly List<Vector2> Points = new();
        /// <summary>Half the width of its area: just past the row its fronts stand on.</summary>
        public float Half;
        /// <summary>How far its buildings' front walls are from its middle.</summary>
        public float Face;
        /// <summary>The paved width.</summary>
        public float Width;
    }

    /// <summary>Everything rolled once for a village, shared by the passes below.</summary>
    private sealed class Draft
    {
        public Rng Rng;
        public PlaceLayout Place;
        public string Plan = "";
        public bool Split => Plan == "market" || Plan == "crossing";
        // A fight contests the main route even when the origin is inside a hall.
        public Vector2 Focus;
        /// <summary>The centre's radius.</summary>
        public float R;
        public bool Paved;
        public bool Burnt;
        public bool Sparse;
        public readonly List<Arm> Arms = new();
        /// <summary>The stream's line, or null.</summary>
        public List<Vector2> Stream;
        public int LandmarksWanted;
        public int Landmarks;
        /// <summary>Where on the centre's rim a tall landmark stands, as an angle.</summary>
        public readonly List<float> TallAt = new();
        /// <summary>Points nothing may be put on: where a fight seats a side, its
        /// middle, the bridge.</summary>
        public readonly List<Vector2> KeepClear = new();
    }

    /// <summary>A landmark: a blockout style and its size.</summary>
    private static readonly (string style, float length, float depth)[] LandmarkKinds =
    {
        ("church", 14f, 8f), ("barn", 12f, 9f), ("tower", 8f, 8f), ("ruin", 12f, 8f),
    };

    /// <summary>Wall and roof colours a village may have: plaster under red tile,
    /// whitewash under slate, stone under thatch, ochre under dark tile, timber
    /// under old brown thatch. No roof is green: a green roof reads as ground.</summary>
    private static readonly (Color wall, Color roof)[] Palettes =
    {
        (new Color(0.80f, 0.74f, 0.63f), new Color(0.58f, 0.31f, 0.22f)),
        (new Color(0.88f, 0.87f, 0.83f), new Color(0.33f, 0.36f, 0.43f)),
        (new Color(0.60f, 0.58f, 0.54f), new Color(0.72f, 0.61f, 0.36f)),
        (new Color(0.78f, 0.62f, 0.36f), new Color(0.34f, 0.24f, 0.20f)),
        (new Color(0.50f, 0.39f, 0.28f), new Color(0.57f, 0.45f, 0.27f)),
    };

    /// <summary>True for a landmark tall enough to hide the board behind it.</summary>
    private static bool IsTall(string style) => style == "church" || style == "tower";

    public static PlaceLayout Generate(int seed, int attempt)
    {
        var d = new Draft { Rng = new Rng(seed, attempt) };
        Rng rng = d.Rng;

        // Which arms there are, as directions before the village is turned.
        var dirs = new List<int>();
        // Keep the old roll and its random sequence on two sites in three.
        int plan = rng.Int(0, 29);
        int roll = plan % 10;
        if (plan >= 20)
        {
            d.Plan = plan < 25 ? "market" : "crossing";
            dirs.AddRange(new[] { 0, 3 });
        }
        else if (roll < 3)
        {
            d.Plan = "bend";
            dirs.Add(3);
            dirs.Add(rng.Pick(1, 5));
        }
        else if (roll < 5)
        {
            d.Plan = "fork";
            dirs.AddRange(new[] { 0, 2, 4 });
        }
        else if (roll < 7)
        {
            d.Plan = "tee";
            dirs.AddRange(new[] { 0, 3, rng.Pick(1, 2, 4, 5) });
        }
        else if (roll < 9)
        {
            d.Plan = "cross";
            dirs.AddRange(new[] { 0, 3 });
            dirs.AddRange(rng.Chance(0.5f) ? new[] { 1, 4 } : new[] { 2, 5 });
        }
        else
        {
            d.Plan = "street";
            dirs.AddRange(new[] { 0, 3 });
        }

        int turned = rng.Int(0, 5);
        for (int i = 0; i < dirs.Count; i++)
            dirs[i] = (dirs[i] + turned) % 6;

        d.R = d.Split ? 12.5f
            : d.Plan == "street" ? rng.Pick(8.5f, 10.5f) : rng.Pick(6.6f, 8.5f, 10.5f, 12.5f);
        d.Paved = d.Split ? d.Plan == "market" : rng.Chance(0.5f);
        d.Burnt = rng.Chance(0.2f);
        d.Sparse = rng.Chance(0.25f);
        d.LandmarksWanted = rng.Pick(0, 1, 1, 1, 2);

        d.Place = new PlaceLayout
        {
            Id = $"village_{d.Plan}_{unchecked((uint)seed):x}_{attempt}",
            DisplayName = d.Plan == "bend" ? "a village on a bend"
                : d.Plan == "fork" ? "a village at a fork"
                : d.Plan == "tee" ? "a village where a road joins"
                : d.Plan == "cross" ? "a crossroads village"
                : d.Plan == "market" ? "a village around a market hall"
                : d.Plan == "crossing" ? "a village at two river crossings"
                : "a village on a street",
        };

        // The village's own colours: every house wall and every pitched roof.
        (Color wall, Color roof) = Palettes[rng.Int(0, Palettes.Length - 1)];
        d.Place.HasPalette = true;
        d.Place.WallColor = wall;
        d.Place.RoofColor = roof;

        LayArms(d, dirs);
        if (d.Split)
            LaySplitCentre(d);
        else
        {
            LayStream(d);
            LayGround(d);
        }
        LayLandmarks(d);          // before the fights: a tall one decides which way a fight should face
        LayAreasAndFights(d);     // before the lots and props, so the seats are known
        LayLots(d);
        LayBackLots(d);
        LayPaddocks(d);
        LayCentreFence(d);
        LayGreenery(d);
        if (!d.Split)
            LaySquareProps(d);
        LayProps(d);
        return d.Place;
    }

    // ── Geometry ────────────────────────────────────────────────────────────

    /// <summary>The unit vector of row direction k (0 to 5).</summary>
    private static Vector2 Vec(int k)
    {
        float a = Mathf.DegToRad(60f * (((k % 6) + 6) % 6));
        return new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
    }

    /// <summary>How many 60 degree steps apart two directions are (0 to 3).</summary>
    private static int Apart(int a, int b)
    {
        int v = (((a - b) % 6) + 6) % 6;
        return Math.Min(v, 6 - v);
    }

    /// <summary>The point `s` metres along a line of points, and the direction there.</summary>
    private static Vector2 Along(List<Vector2> points, float s, out Vector2 dir)
    {
        dir = Vector2.Right;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[i + 1];
            float length = a.DistanceTo(b);
            dir = (b - a) / length;
            if (s <= length || i == points.Count - 2)
                return a + dir * s;
            s -= length;
        }
        return points[points.Count - 1];
    }

    private static Vector2 Normal(Vector2 dir) => new(-dir.Y, dir.X);

    private static float Degrees(Vector2 dir) => Mathf.RadToDeg(Mathf.Atan2(dir.Y, dir.X));

    /// <summary>Points over a building's footprint, about 1.2 apart, edges included.</summary>
    private static List<Vector2> RectPoints(PlaceBuilding b)
    {
        float turn = Mathf.DegToRad(b.Turn);
        var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        Vector2 across = Normal(along);
        int nx = Math.Max(2, Mathf.CeilToInt(b.Length / 1.2f));
        int ny = Math.Max(2, Mathf.CeilToInt(b.Width / 1.2f));
        var points = new List<Vector2>((nx + 1) * (ny + 1));
        for (int i = 0; i <= nx; i++)
        {
            for (int j = 0; j <= ny; j++)
            {
                float u = -b.Length * 0.5f + b.Length * i / nx;
                float v = -b.Width * 0.5f + b.Width * j / ny;
                points.Add(b.At + along * u + across * v);
            }
        }
        return points;
    }

    private static bool InRect(PlaceBuilding b, Vector2 p, float grow)
    {
        float turn = Mathf.DegToRad(b.Turn);
        var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        Vector2 across = Normal(along);
        Vector2 rel = p - b.At;
        return Mathf.Abs(rel.Dot(along)) <= b.Length * 0.5f + grow
            && Mathf.Abs(rel.Dot(across)) <= b.Width * 0.5f + grow;
    }

    private static float ToLine(Vector2 p, List<Vector2> line) => PlaceLayout.DistanceToLine(p, line);

    // ── Arms ────────────────────────────────────────────────────────────────

    private static void LayArms(Draft d, List<int> dirs)
    {
        Rng rng = d.Rng;
        var taken = new List<int>(dirs);   // every direction a street already runs in

        for (int i = 0; i < dirs.Count; i++)
        {
            int k = dirs[i];
            bool lane = (i >= 2 && rng.Chance(0.6f)) || (d.Plan == "fork" && i == 2 && rng.Chance(0.4f));
            var arm = new Arm
            {
                K = k,
                Lane = lane,
                Half = lane ? 5.2f : 6.6f,
                Face = lane ? 4f : 5.5f,
                Width = lane ? 4f : 5f,
            };
            arm.Points.Add(Vector2.Zero);

            // A bend, a whole number of tiles out so the far part is a clean row too.
            // It must not swing the arm toward another street: the new direction
            // has to be two steps clear of every other direction in use.
            float first = Tile * rng.Pick(8, 9, 10) + (d.R < 9f ? 0f : Tile * 2f);
            bool want = rng.Chance(0.75f);
            int swing = rng.Pick(-1, 1);
            int k2 = (k + swing + 6) % 6;
            if (!BendIsClear(taken, i, k2))
                k2 = (k - swing + 6) % 6;
            if (want && BendIsClear(taken, i, k2))
            {
                Vector2 corner = Vec(k) * first;
                arm.Points.Add(corner);
                arm.Points.Add(corner + Vec(k2) * 70f);
                taken.Add(k2);
            }
            else
            {
                arm.Points.Add(Vec(k) * 90f);
            }
            d.Arms.Add(arm);
        }
    }

    private static bool BendIsClear(List<int> taken, int self, int direction)
    {
        for (int j = 0; j < taken.Count; j++)
            if (j != self && Apart(direction, taken[j]) < 2)
                return false;
        return true;
    }

    // ── The stream ──────────────────────────────────────────────────────────

    private static void LayStream(Draft d)
    {
        Rng rng = d.Rng;
        if (!rng.Chance(0.35f))
            return;

        Arm arm = d.Arms[rng.Int(0, d.Arms.Count - 1)];
        float out_ = d.R + rng.Pick(5.2f, 6.9f, 8.7f);
        Vector2 at = Along(arm.Points, out_, out Vector2 dir);
        float angle = Mathf.Atan2(dir.Y, dir.X) + Mathf.DegToRad(rng.Pick(60f, 90f, 120f));
        var flow = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var line = new List<Vector2> { at - flow * 80f, at + flow * 80f };

        // Not through the centre, and not along another street.
        if (ToLine(Vector2.Zero, line) < d.R + 2.5f)
            return;
        foreach (Arm other in d.Arms)
            if (other != arm && ToLine(at, other.Points) <= 14f)
                return;

        d.Stream = line;
        d.KeepClear.Add(at);   // the bridge
    }

    // ── Ground ──────────────────────────────────────────────────────────────

    private static void LayGround(Draft d)
    {
        PlaceLayout place = d.Place;

        // The stream first and the streets after it: a later path lies over an
        // earlier one, and that is the bridge.
        if (d.Stream != null)
        {
            var water = new PlacePath { Width = 3.4f, Terrain = TileTerrainType.Water };
            water.Points.AddRange(d.Stream);
            place.Paths.Add(water);
        }
        if (d.Paved)
            place.Patches.Add(new PlacePatch { At = Vector2.Zero, Radius = Mathf.Max(4.6f, d.R - 1.5f) });
        foreach (Arm arm in d.Arms)
        {
            var street = new PlacePath { Width = arm.Width };
            street.Points.AddRange(arm.Points);
            place.Paths.Add(street);
        }
    }

    // Both streets meet the same outer arms. Only the road surface forks.
    // The arms still describe the approaches for lots, seats and gated stages.
    private static void LaySplitCentre(Draft d)
    {
        Vector2 along = Vec(d.Arms[0].K);
        Vector2 across = Normal(along) * d.Rng.Pick(-1f, 1f);
        Vector2 Point(float x, float y) => along * x + across * y;
        bool market = d.Plan == "market";
        float main = market ? 4.5f : 0f;
        float back = market ? -7.5f : d.Rng.Pick(-7.5f, -9f);
        d.Focus = Point(0f, main);

        if (market)
        {
            // The hall occupies the old junction. Leave the shop fronts on
            // the wide side and the delivery yard along the narrower street.
            d.Place.Buildings.Add(new PlaceBuilding
            {
                Id = "market_hall",
                Style = d.Burnt ? "ruin" : "shed",
                At = Point(0f, -1.5f),
                Turn = Degrees(along),
                Length = d.Rng.Pick(7f, 8.5f),
                Width = 5.5f,
            });
        }
        else
        {
            // Paint water first. Only the two road beds cross it. The
            // bank between them breaks sight without blocking either path.
            d.Stream = new List<Vector2> { -across * 80f, across * 80f };
            var river = new PlacePath { Width = 5.4f, Terrain = TileTerrainType.Water };
            river.Points.AddRange(d.Stream);
            d.Place.Paths.Add(river);
        }

        foreach (Arm arm in d.Arms)
        {
            var road = new PlacePath { Width = arm.Width };
            road.Points.AddRange(arm.Points);
            road.Points[0] = Vec(arm.K) * 11f;
            d.Place.Paths.Add(road);
        }
        foreach (float y in new[] { main, back })
        {
            var road = new PlacePath { Width = y == main ? 5f : 3.4f };
            road.Points.AddRange(new[] { Point(-11f, 0f), Point(-6f, y), Point(6f, y), Point(11f, 0f) });
            d.Place.Paths.Add(road);
        }

        foreach (int side in new[] { -1, 1 })
        {
            void Place(string kind, float x, float y) =>
                d.Place.Props.Add(new PlaceProp { Kind = kind, At = Point(side * x, y) });

            if (market)
            {
                Place("crate", 5.2f, -3f);
                Place("crate", 6.1f, -1.5f);
                Place("low_wall", 4.3f, 7.5f);
                Place("low_wall", 6.1f, 7.5f);
                Place("haystack", 3.5f, -10.5f);
            }
            else
            {
                Place("old_trunk", 4.3f, -4.5f);
                Place("driftwood", 6.1f, -4.5f);
                Place("drystone_wall", 4.3f, 4.5f);
                Place("drystone_wall", 5.2f, 6f);
                Place("crate", 7.8f, 4.5f);
            }
        }
    }

    // ── Areas and fights ────────────────────────────────────────────────────

    private static void LayAreasAndFights(Draft d)
    {
        PlaceLayout place = d.Place;
        Rng rng = d.Rng;
        int count = d.Arms.Count;

        place.Areas.Add(new PlaceArea { Id = "centre", IsCircle = true, Centre = Vector2.Zero, Radius = d.R + 0.6f });
        for (int i = 0; i < count; i++)
        {
            place.Areas.Add(Strip($"arm{i}", d.Arms[i], d.R + ArmFight));
            place.Areas.Add(Strip($"mouth{i}", d.Arms[i], d.R + MouthLength));
            // For an advancing fight: the arm at its longer length, and the arm past
            // its gate at both lengths, square-ended so neither reaches back over the gate.
            place.Areas.Add(Strip($"long{i}", d.Arms[i], d.R + ArmPush));
            place.Areas.Add(Strip($"outer{i}", d.Arms[i], d.R + ArmFight, d.R + GateOut + 0.1f));
            place.Areas.Add(Strip($"outerlong{i}", d.Arms[i], d.R + ArmPush, d.R + GateOut + 0.1f));
        }

        // Every way of coming in by one arm and going out by another, in a rolled order.
        var pairs = new List<(int enter, int leave)>();
        for (int i = 0; i < count; i++)
            for (int j = 0; j < count; j++)
                if (i != j)
                    pairs.Add((i, j));
        for (int i = pairs.Count - 1; i > 0; i--)
        {
            int j = rng.Int(0, i);
            (pairs[i], pairs[j]) = (pairs[j], pairs[i]);
        }

        // The camera looks along the fight from behind the party. A church or a
        // tower on the party's side of the centre stands between it and the
        // board, so the ways in that have none there come first. The order is
        // otherwise kept.
        var open = pairs.FindAll(pair => !TallBehind(d, pair.enter));
        open.AddRange(pairs.FindAll(pair => TallBehind(d, pair.enter)));
        pairs = open;

        // In by one arm, through the centre, out by another. The first four.
        float seat = d.R + ArmFight - 4.5f;
        for (int n = 0; n < pairs.Count && n < 4; n++)
        {
            (int enter, int leave) = pairs[n];
            var fight = new PlaceFight
            {
                Id = $"arm{enter}_to_arm{leave}",
                Party = Along(d.Arms[enter].Points, seat, out _),
                Enemy = Along(d.Arms[leave].Points, seat, out _),
                HasMiddle = true,
                Middle = d.Focus,
            };
            fight.Areas.Add($"arm{enter}");
            fight.Areas.Add("centre");
            fight.Areas.Add($"arm{leave}");
            fight.Suits.Add("reach");
            fight.Suits.Add("annihilate");
            // Across the square, with a second group on the other side of the street.
            Vector2 across = Normal((fight.Enemy - fight.Party).Normalized());
            fight.Defence.AddRange(new[] { d.Focus, d.Focus + across * (d.R - 1f),
                Along(d.Arms[leave].Points, d.R, out _) - across * 1.5f });
            for (int other = 0; other < count; other++)
                if (other != enter && other != leave)
                    CloseArm(d, fight, other);
            AddFight(d, fight);
        }

        // An advancing fight (docs/advancing_fights_v1.md): the same way in and out,
        // in three stages. The arm the party comes up, longer than in a fixed fight
        // and held by the first defenders; the centre, behind a gate at the arm's
        // mouth; and the arm that leads out, behind a second gate. The first two ways.
        for (int n = 0; n < pairs.Count && n < 2; n++)
        {
            (int enter, int leave) = pairs[n];
            Arm armIn = d.Arms[enter];
            Arm armOut = d.Arms[leave];
            var push = new PlaceFight
            {
                Id = $"push_arm{enter}_to_arm{leave}",
                Party = Along(armIn.Points, d.R + ArmPush - 4f, out _),
                Enemy = Along(armOut.Points, d.R + ArmFight - 4.5f, out _),
                HasMiddle = true,
                Middle = Along(armIn.Points, d.R + 8f, out _),   // where the first defenders stand
            };
            push.Areas.Add($"long{enter}");
            push.Areas.Add("centre");
            push.Areas.Add($"arm{leave}");
            push.Suits.Add("push");
            Vector2 curb = Normal((push.Party - push.Middle).Normalized()) * 2f;
            push.Defence.AddRange(new[] { push.Middle + curb, push.Middle - curb,
                Along(armIn.Points, d.R + 5f, out _) });

            var start = new PlaceStage();
            start.Areas.Add($"outerlong{enter}");
            push.Stages.Add(start);

            var middle = new PlaceStage
            {
                Winch = Along(armIn.Points, d.R + GateOut + 1.9f, out Vector2 inDir) + Normal(inDir) * 1.5f,
                Post = d.Focus,
            };
            middle.Areas.Add("centre");
            Vector2 side = Normal((push.Enemy - push.Party).Normalized()) * (d.R - 2f);
            middle.Defence.AddRange(new[] { d.Focus + side, d.Focus - side, middle.Winch });
            GateAcross(d, push, middle, armIn);
            push.Stages.Add(middle);

            var last = new PlaceStage
            {
                Winch = Along(armOut.Points, d.R - 1f, out Vector2 outDir) + Normal(outDir) * 1.5f,
                Post = Along(armOut.Points, d.R + 9f, out _),
            };
            last.Areas.Add($"outer{leave}");
            Vector2 edge = Normal(outDir) * 2f;
            last.Defence.AddRange(new[] { last.Post + edge, last.Post - edge, push.Enemy });
            GateAcross(d, push, last, armOut);
            push.Stages.Add(last);

            for (int other = 0; other < count; other++)
                if (other != enter && other != leave)
                    CloseArm(d, push, other);
            AddFight(d, push);
            d.KeepClear.Add(push.Middle);
            d.KeepClear.Add(middle.Winch);
            d.KeepClear.Add(last.Winch);
            d.KeepClear.Add(last.Post);
        }

        // A stand in the centre, with the mouth of every arm part of the ground. The
        // two sides start in the arms that point most nearly opposite ways.
        int widest = 0;
        foreach ((int enter, int leave) in pairs)
            widest = Math.Max(widest, Apart(d.Arms[enter].K, d.Arms[leave].K));
        seat = d.R + MouthLength - 2.4f;
        int stands = 0;
        foreach ((int enter, int leave) in pairs)
        {
            if (stands >= 2)
                break;
            if (Apart(d.Arms[enter].K, d.Arms[leave].K) != widest)
                continue;
            var fight = new PlaceFight
            {
                Id = $"stand_{enter}_{leave}",
                Party = Along(d.Arms[enter].Points, seat, out _),
                Enemy = Along(d.Arms[leave].Points, seat, out _),
                HasMiddle = true,
                Middle = d.Focus,
            };
            fight.Areas.Add("centre");
            // Hold a second street mouth if one exists, otherwise take the other curb.
            Vector2 mouth = Along(d.Arms[leave].Points, d.R + 2f, out Vector2 street);
            Vector2 side = mouth - Normal(street) * 2f;
            for (int i = 0; i < count; i++)
                if (i != enter && i != leave)
                {
                    side = Along(d.Arms[i].Points, d.R + 3f, out _);
                    break;
                }
            fight.Defence.AddRange(new[] { mouth, side, fight.Enemy + Normal(street) * 2f });
            for (int i = 0; i < count; i++)
                fight.Areas.Add($"mouth{i}");
            fight.Suits.AddRange(new[] { "hold_zone", "capture", "survive", "slay", "protect" });
            AddFight(d, fight);
            stands++;
        }

        d.KeepClear.Add(d.Focus);
    }

    /// <summary>True when a tall landmark stands on the centre's rim within 80 degrees
    /// of the arm the party would come in by.</summary>
    private static bool TallBehind(Draft d, int arm)
    {
        Vector2 v = Vec(d.Arms[arm].K);
        float angle = Mathf.Atan2(v.Y, v.X);
        foreach (float tall in d.TallAt)
            if (Mathf.Abs(Mathf.AngleDifference(angle, tall)) < Mathf.DegToRad(80f))
                return true;
        return false;
    }

    /// <summary>An arm from `from` metres out to `to` metres out, square at both ends.</summary>
    private static PlaceArea Strip(string id, Arm arm, float to, float from)
    {
        var area = new PlaceArea { Id = id, IsStrip = true, StripHalfWidth = arm.Half, StripSquareEnds = true };
        area.StripPoints.Add(Along(arm.Points, from, out _));
        float walked = 0f;
        for (int i = 0; i + 2 < arm.Points.Count; i++)
        {
            // A bend that falls between the two ends is a point of the strip.
            walked += arm.Points[i].DistanceTo(arm.Points[i + 1]);
            if (walked > from + 0.01f && walked < to - 0.01f)
                area.StripPoints.Add(arm.Points[i + 1]);
        }
        area.StripPoints.Add(Along(arm.Points, to, out _));
        return area;
    }

    /// <summary>The gate that opens a stage: gate pieces across the arm's mouth, a little
    /// way out from the centre's rim, one point every half tile so each tile across
    /// gets one. Only the middle of the mouth is gate, within reach of one winch;
    /// the two ends, by the house fronts, are fixed barricade.</summary>
    private static void GateAcross(Draft d, PlaceFight fight, PlaceStage stage, Arm arm)
    {
        Vector2 at = Along(arm.Points, d.R + GateOut, out Vector2 dir);
        Vector2 across = Normal(dir);
        float gateHalf = arm.Face - 0.9f;
        for (float offset = -(arm.Half - 0.3f); offset <= arm.Half - 0.3f + 0.001f; offset += 0.866f)
        {
            if (Mathf.Abs(offset) <= gateHalf)
                stage.Gate.Add(at + across * offset);
            else
                fight.Props.Add(new PlaceProp { Kind = "barricade", At = at + across * offset });
        }
    }

    /// <summary>The first `length` metres of an arm, as an area.</summary>
    private static PlaceArea Strip(string id, Arm arm, float length)
    {
        var area = new PlaceArea { Id = id, IsStrip = true, StripHalfWidth = arm.Half };
        float left = length;
        for (int i = 0; i + 1 < arm.Points.Count; i++)
        {
            Vector2 a = arm.Points[i];
            Vector2 b = arm.Points[i + 1];
            float segment = a.DistanceTo(b);
            area.StripPoints.Add(a);
            if (left <= segment)
            {
                area.StripPoints.Add(a + (b - a) * (left / segment));
                return area;
            }
            left -= segment;
        }
        area.StripPoints.Add(arm.Points[arm.Points.Count - 1]);
        return area;
    }

    private static void AddFight(Draft d, PlaceFight fight)
    {
        d.Place.Fights.Add(fight);
        d.KeepClear.Add(fight.Party);
        d.KeepClear.Add(fight.Enemy);
    }

    /// <summary>A barricade across an arm's mouth, for a fight that does not use the
    /// arm. One prop every half tile across it, so whichever way the tiles fall
    /// each one gets a prop (two props on one tile are one).</summary>
    private static void CloseArm(Draft d, PlaceFight fight, int index)
    {
        Arm arm = d.Arms[index];
        Vector2 at = Along(arm.Points, d.R + 0.9f, out Vector2 dir);
        Vector2 across = Normal(dir);
        int n = 0;
        for (float offset = -(arm.Half - 0.3f); offset <= arm.Half - 0.3f + 0.001f; offset += 0.866f)
        {
            fight.Props.Add(new PlaceProp { Kind = n % 5 == 3 ? "crate" : "barricade", At = at + across * offset });
            n++;
        }
    }

    // ── Buildings ───────────────────────────────────────────────────────────

    /// <summary>True where no building may stand: in the centre, on a street, on the stream.</summary>
    private static bool Reserved(Draft d, Vector2 p)
    {
        if (p.Length() < d.R - 0.3f)
            return true;
        foreach (Arm arm in d.Arms)
            if (ToLine(p, arm.Points) < arm.Face - 0.05f)
                return true;
        return d.Stream != null && ToLine(p, d.Stream) < 3f;
    }

    /// <summary>Adds a building unless any of it is on reserved ground or within
    /// 0.6 of another building.</summary>
    private static bool TryBuilding(Draft d, PlaceBuilding b)
    {
        List<Vector2> points = RectPoints(b);
        foreach (Vector2 p in points)
            if (Reserved(d, p))
                return false;
        foreach (PlaceBuilding other in d.Place.Buildings)
        {
            foreach (Vector2 p in points)
                if (InRect(other, p, 0.6f))
                    return false;
            foreach (Vector2 p in RectPoints(other))
                if (InRect(b, p, 0.6f))
                    return false;
        }
        d.Place.Buildings.Add(b);
        return true;
    }

    /// <summary>Landmarks on the centre's rim, in the widest gaps between arms, facing in.</summary>
    private static void LayLandmarks(Draft d)
    {
        if (d.R < 8f)
            return;   // a bare junction has no rim; a landmark may head an arm instead (LayLots)
        Rng rng = d.Rng;

        var angles = new List<float>();
        foreach (Arm arm in d.Arms)
        {
            Vector2 v = Vec(arm.K);
            angles.Add(Mathf.PosMod(Mathf.Atan2(v.Y, v.X), Mathf.Tau));
        }
        angles.Sort();

        var gaps = new List<(float span, float middle)>();
        for (int i = 0; i < angles.Count; i++)
        {
            float span = Mathf.PosMod(angles[(i + 1) % angles.Count] - angles[i], Mathf.Tau);
            if (span < 0.001f)
                span = Mathf.Tau;
            gaps.Add((span, angles[i] + span * 0.5f));
        }
        gaps.Sort((a, b) => b.span.CompareTo(a.span));

        foreach ((float span, float middle) gap in gaps)
        {
            if (d.Landmarks >= d.LandmarksWanted)
                break;
            float middle = gap.middle;
            (string style, float length, float depth) = LandmarkKinds[rng.Int(0, LandmarkKinds.Length - 1)];
            var outward = new Vector2(Mathf.Cos(middle), Mathf.Sin(middle));
            foreach (float shrink in new[] { 1f, 0.75f, 0.55f })
            {
                var b = new PlaceBuilding
                {
                    Id = "landmark",
                    Style = style,
                    At = outward * (d.R + depth * 0.5f + 0.1f),
                    Length = length * shrink,
                    Width = depth,
                    Turn = Mathf.RadToDeg(middle) + 90f,
                };
                if (!TryBuilding(d, b))
                    continue;
                d.Landmarks++;
                if (IsTall(style))
                    d.TallAt.Add(middle);
                break;
            }
        }
    }

    /// <summary>Lots down both sides of every arm, then a fence or hedge along the
    /// front row where nothing stands.</summary>
    private static void LayLots(Draft d)
    {
        PlaceLayout place = d.Place;
        Rng rng = d.Rng;

        foreach (Arm arm in d.Arms)
        {
            float total = d.R + ArmFight + ArmBeyond;

            foreach (int side in new[] { -1, 1 })
            {
                float s = d.R - 2f;
                bool first = true;
                while (s < total)
                {
                    if (d.Sparse && rng.Chance(0.35f))
                    {
                        s += rng.Pick(5f, 8f, 11f);
                        continue;
                    }

                    int kind = rng.Int(0, 9);
                    string style = "house";
                    float length;
                    float depth = 6f;
                    if (kind < 1)
                    {
                        length = 6f;      // a cottage
                        depth = 5f;
                    }
                    else if (kind < 6)
                    {
                        length = rng.Pick(7f, 8f, 9f);
                    }
                    else if (kind < 7)
                    {
                        length = 11f;     // a long house
                    }
                    else
                    {
                        style = "barn";
                        length = rng.Pick(9f, 10.5f);
                        depth = 8f;
                    }

                    // A landmark still owed may head the arm.
                    bool landmark = false;
                    if (d.Landmarks < d.LandmarksWanted && first && rng.Chance(0.5f))
                    {
                        // An inn or a ruined chapel: nothing tall beside a street a fight runs down.
                        (style, length, depth) = LandmarkKinds[rng.Chance(0.5f) ? 1 : 3];
                        landmark = true;
                    }
                    if (style == "house" && rng.Chance(d.Burnt ? 0.45f : 0.06f))
                        style = "ruin";

                    float back = rng.Pick(0f, 0f, 0f, 0.75f, 1.5f);

                    // A lot does not straddle a bend.
                    Along(arm.Points, s, out Vector2 dirStart);
                    Along(arm.Points, s + length, out Vector2 dirEnd);
                    if (dirStart.DistanceTo(dirEnd) > 0.001f)
                    {
                        s += Tile;
                        continue;
                    }

                    Vector2 at = Along(arm.Points, s + length * 0.5f, out Vector2 dir);
                    Vector2 across = Normal(dir);
                    float lean = back > 0f && rng.Chance(0.5f) ? rng.Pick(-6f, -3f, 3f, 6f) : 0f;
                    // A cottage sits low; one house in four has a second storey.
                    float tall = style != "house" ? 1f
                        : length <= 6f ? 0.85f
                        : rng.Pick(1f, 1f, 1.15f, 1.6f);
                    var b = new PlaceBuilding
                    {
                        Style = style,
                        At = at + across * (side * (arm.Face + back + depth * 0.5f + (lean != 0f ? 0.4f : 0f))),
                        Length = length,
                        Width = depth,
                        Turn = Degrees(dir) + lean,
                        Tall = tall,
                    };

                    if (!TryBuilding(d, b))
                    {
                        s += Tile;
                        continue;
                    }

                    // An outbuilding behind some: a shed in the back yard, turned its own way.
                    if (!landmark && rng.Chance(0.45f))
                    {
                        float shedLength = rng.Pick(3f, 3.5f, 4.5f);
                        float shedDepth = rng.Pick(2.5f, 3f, 3.5f);
                        float behind = arm.Face + back + depth + rng.Pick(2f, 3.5f, 5f) + shedDepth * 0.5f;
                        TryBuilding(d, new PlaceBuilding
                        {
                            Style = "shed",
                            At = at + across * (side * behind) + dir * rng.Range(-length * 0.35f, length * 0.35f),
                            Length = shedLength,
                            Width = shedDepth,
                            Turn = Degrees(dir) + rng.Pick(0f, 90f) + rng.Range(-12f, 12f),
                        });
                    }

                    if (landmark)
                        d.Landmarks++;
                    // A low wall across the front yard of some.
                    if (back == 0f && !first && rng.Chance(0.3f))
                    {
                        Vector2 yard = at + across * (side * (arm.Face - 1f));
                        var wall = new PlaceWall { Kind = "low_wall" };
                        wall.Points.Add(yard - dir * 1.8f);
                        wall.Points.Add(yard + dir * 1.8f);
                        place.Walls.Add(wall);
                    }
                    s += length + rng.Pick(0f, 1.5f, 2.5f, 2.5f, 4f);
                    first = false;
                }
            }

            // The front row: a fence (a hedge on a lane) wherever it is not inside
            // another street, the centre or the stream. A building laid first shows
            // through it, so the fence is seen only in the gaps and across the
            // yards of houses set back.
            foreach (int side in new[] { -1, 1 })
            {
                var run = new List<Vector2>();
                for (float s = d.R - 1f; s <= total; s += Tile)
                {
                    Vector2 at = Along(arm.Points, s, out Vector2 dir);
                    Vector2 p = at + Normal(dir) * (side * (arm.Face + 0.5f));
                    bool skip = p.Length() < d.R + 0.4f
                        || (d.Stream != null && ToLine(p, d.Stream) < 2.2f);
                    foreach (Arm other in d.Arms)
                        if (other != arm && ToLine(p, other.Points) < other.Half + 0.3f)
                            skip = true;
                    if (skip)
                        FlushWall(place, run, arm.Lane ? "hedge" : "fence");
                    else
                        run.Add(p);
                }
                FlushWall(place, run, arm.Lane ? "hedge" : "fence");
            }
        }
    }

    /// <summary>Buildings that do not stand on a street: cottages, barns and sheds
    /// in the ground behind the rows, each turned its own way, some with a second
    /// shed and a hayrick beside them. This is what fills the land round the
    /// streets, so the village is not only its frontages.</summary>
    private static void LayBackLots(Draft d)
    {
        Rng rng = d.Rng;
        int wanted = d.Sparse ? rng.Int(4, 7) : rng.Int(7, 12);
        int placed = 0;
        for (int attempt = 0; attempt < wanted * 6 && placed < wanted; attempt++)
        {
            float angle = rng.Range(0f, Mathf.Tau);
            float distance = rng.Range(d.R + 9f, d.R + 34f);
            Vector2 at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            // Behind the rows, not among them: clear of every street by more than a lot's depth.
            bool behind = true;
            foreach (Arm arm in d.Arms)
                if (ToLine(at, arm.Points) < arm.Face + 12f)
                    behind = false;
            if (!behind)
                continue;

            int kind = rng.Int(0, 9);
            var b = new PlaceBuilding { At = at, Turn = rng.Range(0f, 180f) };
            if (kind < 4)
            {
                b.Style = d.Burnt && rng.Chance(0.4f) ? "ruin" : "house";
                b.Length = rng.Pick(6f, 7f, 8f);
                b.Width = rng.Pick(5f, 6f);
                b.Tall = rng.Pick(0.85f, 1f, 1f);
            }
            else if (kind < 7)
            {
                b.Style = "barn";
                b.Length = rng.Pick(8f, 9f, 11f);
                b.Width = rng.Pick(6f, 8f);
            }
            else
            {
                b.Style = "shed";
                b.Length = rng.Pick(3.5f, 4.5f, 6f);
                b.Width = rng.Pick(3f, 3.5f);
            }
            if (!TryBuilding(d, b))
                continue;
            placed++;

            // A yard beside it: a shed at a right angle, a hayrick or two.
            float turn = Mathf.DegToRad(b.Turn);
            var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            Vector2 across = Normal(along);
            if (b.Style != "shed" && rng.Chance(0.5f))
            {
                TryBuilding(d, new PlaceBuilding
                {
                    Style = "shed",
                    At = at + across * (b.Width * 0.5f + 3.5f) + along * rng.Range(-2f, 2f),
                    Length = rng.Pick(3f, 4f),
                    Width = 3f,
                    Turn = b.Turn + 90f,
                });
            }
            int ricks = rng.Int(0, 2);
            for (int i = 0; i < ricks; i++)
                AddProp(d, "haystack", at - across * (b.Width * 0.5f + rng.Range(2f, 4.5f)) + along * rng.Range(-3f, 3f));
        }
    }

    /// <summary>Fenced paddocks and hedged plots in the open ground behind the rows,
    /// each a closed run of fence with a gateway, some with hayricks in them.</summary>
    private static void LayPaddocks(Draft d)
    {
        PlaceLayout place = d.Place;
        Rng rng = d.Rng;
        int wanted = rng.Int(3, 6);
        int placed = 0;
        for (int attempt = 0; attempt < wanted * 8 && placed < wanted; attempt++)
        {
            float angle = rng.Range(0f, Mathf.Tau);
            float distance = rng.Range(d.R + 12f, d.R + 34f);
            Vector2 at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            float length = rng.Pick(9f, 12f, 15f);
            float width = rng.Pick(7f, 9f, 11f);
            float turn = rng.Range(0f, Mathf.Pi);
            var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            Vector2 across = Normal(along);

            // The same test a building has to pass, on the paddock's whole ground,
            // and further from the streets so it never reaches a board.
            var ground = new PlaceBuilding { At = at, Length = length, Width = width, Turn = Mathf.RadToDeg(turn) };
            bool clear = true;
            foreach (Vector2 p in RectPoints(ground))
            {
                if (Reserved(d, p))
                    clear = false;
                foreach (Arm arm in d.Arms)
                    if (ToLine(p, arm.Points) < arm.Half + 2.5f)
                        clear = false;
                foreach (PlaceBuilding other in place.Buildings)
                    if (InRect(other, p, 1f))
                        clear = false;
                if (!clear)
                    break;
            }
            if (!clear)
                continue;
            placed++;

            Vector2 a = at - along * (length * 0.5f) - across * (width * 0.5f);
            Vector2 b = at + along * (length * 0.5f) - across * (width * 0.5f);
            Vector2 c = at + along * (length * 0.5f) + across * (width * 0.5f);
            Vector2 e = at - along * (length * 0.5f) + across * (width * 0.5f);
            var fence = new PlaceWall { Kind = rng.Chance(0.3f) ? "hedge" : rng.Chance(0.3f) ? "drystone_wall" : "fence" };
            fence.Points.AddRange(new[] { a, b, c, e, a });
            fence.Gaps.Add((a + b) * 0.5f);   // the gateway
            place.Walls.Add(fence);

            int ricks = rng.Int(0, 3);
            for (int i = 0; i < ricks; i++)
                AddProp(d, "haystack", at + along * rng.Range(-length * 0.3f, length * 0.3f) + across * rng.Range(-width * 0.3f, width * 0.3f));
        }
    }

    /// <summary>Ends a run of wall points: two or more become a wall.</summary>
    private static void FlushWall(PlaceLayout place, List<Vector2> run, string kind)
    {
        if (run.Count >= 2)
        {
            var wall = new PlaceWall { Kind = kind };
            wall.Points.AddRange(run);
            place.Walls.Add(wall);
        }
        run.Clear();
    }

    /// <summary>A fence (a low wall round a paved square) on the centre's rim, open
    /// where an arm comes in.</summary>
    private static void LayCentreFence(Draft d)
    {
        if (d.R < 8f)
            return;
        var run = new List<Vector2>();
        string kind = d.Paved ? "low_wall" : "fence";
        int steps = (int)(Mathf.Tau * d.R / 1.2f);
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Tau * i / steps;
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (d.R + 0.1f);
            bool open = false;
            foreach (Arm arm in d.Arms)
                if (ToLine(p, arm.Points) < arm.Half + 0.2f)
                    open = true;
            if (open)
                FlushWall(d.Place, run, kind);
            else
                run.Add(p);
        }
        FlushWall(d.Place, run, kind);
    }

    // ── Trees and water ─────────────────────────────────────────────────────

    private static void LayGreenery(Draft d)
    {
        PlaceLayout place = d.Place;
        Rng rng = d.Rng;

        // On a green: a pond or a great tree, off to one side.
        if (!d.Split && d.R >= 10f && !d.Paved && rng.Chance(0.6f))
        {
            float angle = rng.Range(0f, Mathf.Tau);
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (d.R * 0.68f);
            bool clear = ClearOfSeats(d, p, 5f);
            foreach (Arm arm in d.Arms)
                if (ToLine(p, arm.Points) <= arm.Width * 0.5f + 2.6f)
                    clear = false;
            if (clear)
            {
                bool pond = rng.Chance(0.5f);
                place.Patches.Add(new PlacePatch
                {
                    At = p,
                    Radius = 2.4f,
                    Terrain = pond ? TileTerrainType.Water : TileTerrainType.Forest,
                });
                if (!pond)
                    AddProp(d, "old_trunk", p);   // the great tree itself: something solid to get round
            }
        }

        // Copses behind the houses, clear of every street. They go under
        // everything else, so a house or a paved square shows over them.
        int copses = rng.Int(4, 8);
        for (int i = 0; i < copses; i++)
        {
            float angle = rng.Range(0f, Mathf.Tau);
            float distance = rng.Range(d.R + 10f, d.R + 38f);
            float radius = rng.Pick(3f, 4f, 5f, 6f);
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            bool clear = true;
            foreach (Arm arm in d.Arms)
                if (ToLine(p, arm.Points) <= arm.Half + radius + 1.5f)
                    clear = false;
            if (clear)
                place.Patches.Insert(0, new PlacePatch { At = p, Radius = radius, Terrain = TileTerrainType.Forest });
        }
    }

    // ── Props ───────────────────────────────────────────────────────────────

    private static void LaySquareProps(Draft d)
    {
        Rng rng = d.Rng;

        // The centre: a well, and on a green or square a few things to stand behind.
        float wellAngle = rng.Range(0f, Mathf.Tau);
        float wellOut = d.R >= 8f ? d.R * 0.5f : 4.4f;
        AddProp(d, "well", new Vector2(Mathf.Cos(wellAngle), Mathf.Sin(wellAngle)) * wellOut);
        if (d.R >= 8f)
        {
            int count = rng.Int(3, 6);
            for (int i = 0; i < count; i++)
            {
                float angle = rng.Range(0f, Mathf.Tau);
                float distance = rng.Range(4.2f, d.R - 1.5f);
                AddProp(d, rng.Chance(0.3f) ? "haystack" : "crate",
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
            }
        }
    }

    private static void LayProps(Draft d)
    {
        Rng rng = d.Rng;
        foreach (Arm arm in d.Arms)
        {
            float near = d.R + 2.5f;
            float far = d.R + ArmFight - 1.5f;

            Vector2 at = Along(arm.Points, rng.Range(near, near + 5f), out Vector2 dir);
            AddProp(d, "crate", at + Normal(dir) * rng.Pick(-1.5f, 0f, 1.5f));
            at = Along(arm.Points, rng.Range(near + 6f, far), out dir);
            AddProp(d, "crate", at + Normal(dir) * rng.Pick(-1.5f, 0f, 1.5f));

            int yard = rng.Int(2, 3);
            for (int i = 0; i < yard; i++)
            {
                at = Along(arm.Points, rng.Range(near, far), out dir);
                float offset = arm.Face - rng.Pick(1f, 2.5f);
                AddProp(d, rng.Chance(0.4f) ? "haystack" : "crate", at + Normal(dir) * (rng.Pick(-1f, 1f) * offset));
            }
        }
    }

    private static bool ClearOfSeats(Draft d, Vector2 p, float distance)
    {
        foreach (Vector2 keep in d.KeepClear)
            if (p.DistanceTo(keep) < distance)
                return false;
        return true;
    }

    /// <summary>Adds a prop unless it would stand where a fight seats a side, or in the stream.</summary>
    private static void AddProp(Draft d, string kind, Vector2 at)
    {
        if (!ClearOfSeats(d, at, 3.6f))
            return;
        if (d.Stream != null && ToLine(at, d.Stream) < 3f)
            return;
        d.Place.Props.Add(new PlaceProp { Kind = kind, At = at });
    }

    // ── A small generator that gives the same numbers everywhere ────────────

    private sealed class Rng
    {
        private uint _state;

        public Rng(int seed, int attempt)
        {
            unchecked
            {
                _state = (uint)seed * 2654435761u + (uint)(attempt + 1) * 40503u;
            }
            if (_state == 0)
                _state = 0x9E3779B9u;
            for (int i = 0; i < 4; i++)
                Next();
        }

        private uint Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>0 up to, not including, 1.</summary>
        private float Unit() => (Next() >> 8) / 16777216f;

        public bool Chance(float p) => Unit() < p;

        /// <summary>Both ends included.</summary>
        public int Int(int min, int max) => min + (int)(Next() % (uint)(max - min + 1));

        public float Range(float min, float max) => max <= min ? min : min + (max - min) * Unit();

        public T Pick<T>(params T[] options) => options[(int)(Next() % (uint)options.Length)];
    }
}
