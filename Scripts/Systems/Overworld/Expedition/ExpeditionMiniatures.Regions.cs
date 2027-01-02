using Godot;
using System.Collections.Generic;

// Temporary regional silhouettes. See docs/ashfeld_regional_art_v1.md.
internal static partial class ExpeditionMiniatures
{
    internal sealed record Region(string Id, Color Wall, Color Trim, Color Ground, float Pitch);

    private static readonly Dictionary<string, Region> _regions = new();
    private static readonly Dictionary<string, ArrayMesh> _landmarks = new();

    static ExpeditionMiniatures()
    {
        void Add(string id, string wall, string trim, string ground, float pitch)
        {
            _regions.Add(id, new Region(id, new Color(wall), new Color(trim), new Color(ground), pitch));
        }

        Add("ashfeld_crossing", "dbc89d", "95472f", "8c994a", .18f);
        Add("amber_downs", "ebcf91", "824727", "d7ab45", .21f);
        Add("boreal_march", "94acbb", "cf692e", "bbd6df", .25f);
        Add("cogwork_reach", "65564b", "54a999", "af894f", .11f);
        Add("dustreach", "d99f60", "703e32", "e9c185", .08f);
        Add("frontier_wilds", "93876c", "63813a", "668435", .15f);
        Add("glacial_threshold", "85bbd8", "e3fafb", "8bc8ed", .27f);
        Add("hollow_mire", "645245", "ffc768", "698773", .19f);
        Add("jade_coast", "684530", "46b491", "3caa87", .22f);
        Add("obsidian_waste", "413842", "ed6d33", "9a513e", .12f);
        Add("sunken_archive", "467989", "e4ba58", "569fbb", .14f);
        Add("the_convergence", "75628b", "e0bafa", "ab84c4", .19f);
        Add("the_crags", "88786d", "9f3928", "af977d", .24f);
        Add("tidewrack_coast", "80543f", "65b8cd", "91b9ad", .20f);
        Add("verdant_deep", "63795d", "e0ae4a", "438443", .23f);
    }

    public static Region RegionFor(string id) => id != null && _regions.TryGetValue(id, out Region art) ? art : null;

    public static ArrayMesh Landmark(Region art)
    {
        if (_landmarks.TryGetValue(art.Id, out ArrayMesh cached)) return cached;
        var m = new Model();
        Color wall = art.Wall;
        Color trim = art.Trim;
        Color shade = wall.Darkened(.46f);

        void Legs(float h, float spacing, float lean = 0f)
        {
            for (int side = -1; side <= 1; side += 2)
                m.Block(wall, side * spacing, h / 2, 0, .065f, h, .14f, side * lean);
        }

        void Ring(float y, float radius, bool broken)
        {
            for (int i = 0; i < 12; i++)
            {
                if (broken && i is 2 or 3 or 8) continue;
                float a = Mathf.Tau * i / 12;
                m.Block(trim, radius * Mathf.Cos(a), y + radius * Mathf.Sin(a), 0,
                    .045f, radius * .55f, .065f, a);
            }
        }

        m.Block(shade, 0, .04f, 0, .31f, .1f, .28f);
        switch (art.Id)
        {
            case "ashfeld_crossing":
                m.Block(wall, 0, .24f, 0, .24f, .41f, .24f);
                Legs(.64f, .09f);
                m.Roof(trim, 0, .74f, 0, .45f, .25f);
                m.Round(UITheme.Gold, new Vector3(0, .54f, 0), new Vector3(.12f, .15f, .12f));
                break;
            case "amber_downs":
                m.Block(wall, 0, .26f, 0, .23f, .48f, .23f, -.08f);
                m.Roof(trim, .02f, .56f, 0, .36f, .21f, 8);
                for (int i = 0; i < 2; i++)
                    m.Block(shade, 0, .45f, .145f, .064f, .55f, .035f, .64f + i * Mathf.Pi / 2);
                break;
            case "boreal_march":
                Legs(.41f, .14f);
                Ring(.48f, .195f, false);
                m.Roof(trim, 0, .21f, 0, .14f, .24f);
                break;
            case "cogwork_reach":
                Legs(.42f, .12f, .12f);
                m.Block(wall, 0, .4f, 0, .45f, .055f, .29f);
                m.Round(trim, 0.55f * Vector3.Up, new Vector3(.34f, .35f, .34f));
                m.Block(shade, 0, .57f, 0, .35f, .04f, .35f);
                break;
            case "dustreach":
                m.Block(wall, 0, .16f, 0, .29f, .19f, .28f);
                m.Block(shade, -.05f, .39f, 0, .06f, .38f, .07f);
                m.Block(trim, 0, .56f, 0, .49f, .055f, .06f, -.43f);
                m.Block(shade, .16f, .35f, 0, .03f, .22f, .03f);
                break;
            case "frontier_wilds":
                Legs(.44f, .135f);
                m.Block(wall, -.04f, .46f, 0, .34f, .1f, .2f, -.13f);
                m.Round(trim, new Vector3(-.12f, .54f, 0), new Vector3(.25f, .22f, .26f));
                m.Block(trim, -.09f, .31f, .1f, .04f, .44f, .04f, .35f);
                break;
            case "glacial_threshold":
                for (int i = -1; i <= 1; i++)
                {
                    float h = i == 0 ? .84f : .48f + i * .08f;
                    m.Roof(i == 0 ? trim : wall, i * .13f, .05f + h / 2, 0, .21f, h, 5);
                }
                break;
            case "hollow_mire":
                Legs(.31f, .115f);
                m.Block(wall, 0, .3f, 0, .43f, .06f, .27f);
                m.Block(shade, -.14f, .51f, 0, .045f, .41f, .05f);
                m.Block(wall, 0, .7f, 0, .39f, .045f, .06f);
                m.Block(trim, .09f, .59f, 0, .12f, .18f, .12f);
                break;
            case "jade_coast":
                Legs(.44f, .11f, .43f);
                m.Block(shade, 0, .41f, 0, .36f, .05f, .25f);
                m.Round(trim, .54f * Vector3.Up, new Vector3(.48f, .29f, .39f));
                break;
            case "obsidian_waste":
                for (int i = 0; i < 3; i++)
                {
                    float w = .35f - i * .075f;
                    m.Block(wall, 0, .16f + i * .18f, 0, w, .21f, w);
                    m.Block(shade, 0, .24f + i * .18f, 0, w + .055f, .045f, w + .055f);
                }
                m.Block(trim, 0, .23f, 0, .046f, .34f, .42f);
                break;
            case "sunken_archive":
                m.Block(wall, 0, .24f, 0, .34f, .38f, .245f);
                m.Round(wall, .43f * Vector3.Up, new Vector3(.38f, .37f, .32f));
                m.Round(trim, .32f * Vector3.Up, new Vector3(.18f, .18f, .33f));
                break;
            case "the_convergence":
                Legs(.35f, .085f, -.19f);
                Ring(.49f, .21f, true);
                m.Block(wall, 0, .49f, 0, .12f, .12f, .12f, .785f);
                break;
            case "the_crags":
                m.Block(wall, -.05f, .32f, 0, .21f, .56f, .24f);
                m.Roof(trim, -.05f, .67f, 0, .38f, .19f);
                m.Block(shade, .12f, .55f, 0, .26f, .06f, .06f);
                m.Block(shade, .21f, .44f, 0, .026f, .22f, .026f);
                m.Round(trim, new Vector3(.21f, .33f, 0), Vector3.One * .094f);
                break;
            case "tidewrack_coast":
                m.Round(wall, .15f * Vector3.Up, new Vector3(.49f, .23f, .29f), -.18f);
                m.Block(shade, -.06f, .44f, 0, .043f, .65f, .043f, .31f);
                m.Block(wall, 0, .62f, 0, .39f, .04f, .04f);
                m.Block(trim, .09f, .51f, 0, .17f, .19f, .035f);
                break;
            case "verdant_deep":
                for (int i = -1; i <= 1; i += 2)
                    m.Block(wall, i * .11f, .31f, 0, .13f, .6f + i * .1f, .2f, -.14f * i);
                m.Block(trim, 0, .39f, 0, .4f, .06f, .23f, .16f);
                m.Block(trim, .05f, .3f, .1f, .07f, .22f, .04f);
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(art));
        }
        return _landmarks[art.Id] = m.Finish();
    }
}
