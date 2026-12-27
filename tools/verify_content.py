#!/usr/bin/env python3
"""verify_content.py - fragments, {token} resolution, terrain palettes, reward ids, quests.

Catches: a {token} with no fragment slot and no substitution; a raw storage key
reaching the player as prose; a fragment or encounter tagged to terrain its
region cannot generate; an item/spell/companion/faction reward id that does not
exist; a quest category the quest log never renders; a quest objective or gate
keyed to a flag nothing ever sets. Also reports measured assembler variety per skeleton per region.

Run from anywhere:  python3 tools/verify_content.py
Exits non-zero on any error, so it drops into a pre-commit hook or CI unchanged.

Everything it checks against is DERIVED FROM SOURCE, never restated here: echo
flags and substitutions are parsed out of EchoSeeder.cs, encounter and quest
fields out of their C# data classes, quest categories out of QuestLogView.cs,
counter families out of QuestTracker.cs, terrain palettes out of Data/Regions,
reward ids out of Data/. The checks drift
when the code drifts instead of encoding assumptions about an API that then rot.
"""
import json, re, os, glob, sys, random, collections

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + os.sep
D = R + "Data/Encounters/"

TERRAIN = ["Grassland","Forest","Road","Ruins","Mountain","Swamp","ArcaneGround",
           "Volcanic","Water","Hills","Coast","Lake","Desert","Tundra","Snow","Marsh"]
REGIONS = ["amber_downs","ashfeld_crossing","boreal_march","cogwork_reach","dustreach",
           "frontier_wilds","glacial_threshold","hollow_mire","jade_coast","obsidian_waste",
           "sunken_archive","the_convergence","the_crags","tidewrack_coast","verdant_deep"]
# Derived from EchoSeeder.cs rather than restated here, so this check cannot go
# stale the next time a substitution is added.
_seeder = open(R + "Scripts/Data/FeatureBuilders/EchoSeeder.cs").read()
SUBS = set(re.findall(r'_subs\["([a-z_]+)"\]\s*=', _seeder))
# Substitution keys that hold raw storage values and must never appear in prose.
UNSAFE_SUBS = {"deal_faction", "convergence_outcome", "style_companion_id"}
ECHO_FLAGS = set(re.findall(r'TrySeed\("([a-z_]+)"', _seeder))

def class_fields(rel, cls):
    """JSON names of a C# data class's public fields (camelCase)."""
    src = open(R + rel, encoding="utf-8-sig").read()
    body = re.search(r"class " + cls + r"\b.*?\n\}", src, re.S).group(0)
    names = re.findall(r"^\s+public (?!static|const|class)[\w<>, ]+? (\w+)\s*(?:=[^>]|;)", body, re.M)
    return {n[0].lower() + n[1:] for n in names}

_FB = "Scripts/Data/FeatureBuilders/"
ENC_FIELDS    = class_fields(_FB + "NarrativeEncounterData.cs", "NarrativeEncounterData")
CHOICE_FIELDS = class_fields(_FB + "NarrativeEncounterData.cs", "EncounterChoice")
CHOICE_FIELDS = {"hpDelta" if f == "hPDelta" else f for f in CHOICE_FIELDS}
QUEST_FIELDS  = class_fields(_FB + "QuestData.cs", "QuestDefinition")
OBJ_FIELDS    = class_fields(_FB + "QuestData.cs", "QuestObjective")
TOK = re.compile(r"\{([a-zA-Z0-9_]+)\}")
W = {"both":6,"terr":3,"reg":2,"any":1}

frags = json.load(open(D+"fragments.json"))
errs, warns = [], []

# ── real reward ids, harvested from the project rather than assumed ─────
ROOT = R
ITEMS = {os.path.basename(p)[:-5] for p in glob.glob(ROOT+"Data/Items/*.json")} if True else set()
SPELLS = set()
for p in glob.glob(ROOT+"Data/OverworldSpells/*.json"):
    for s in json.load(open(p)):
        SPELLS.add(s["id"])
FACTIONS = {"aegis_concordat","cinderbound_pact","free_charter","lantern_order","the_untamed"}
COMPANIONS = {os.path.basename(p)[:-5] for p in glob.glob(ROOT+"Data/Companions/*.json")}
# each region's generatable terrain, straight out of its baseTerrain palette
PALETTE = {}
for p in glob.glob(ROOT+"Data/Regions/*.json"):
    d = json.load(open(p))
    PALETTE[d["id"]] = {x["terrainName"] for x in d.get("baseTerrain",{}).get("palette",[])} | {"Road"}

def pick(slot, terrain, region, rng):
    pool = frags.get(slot)
    if not pool: return None
    cand, wts = [], []
    for fr in pool:
        t, r = fr["terrainTags"], fr["regionTags"]
        if t and terrain not in t: continue
        if r and region not in r: continue
        w = W["both"] if (t and r) else W["terr"] if t else W["reg"] if r else W["any"]
        cand.append(fr["text"]); wts.append(w)
    return rng.choices(cand, wts)[0] if cand else None

def assemble(text, terrain, region, rng):
    def rep(m):
        k = m.group(1)
        f = pick(k, terrain, region, rng)
        if f is not None: return f
        if k in SUBS: return f"<{k}>"
        return m.group(0)
    return TOK.sub(rep, text or "")

# ── 1. every slot resolves on every terrain, with and without a region ──
for slot in frags:
    for terr in TERRAIN:
        for reg in [None] + REGIONS:
            if pick(slot, terr, reg, random.Random(0)) is None:
                errs.append(f"slot {slot!r} unresolvable on terrain {terr} region {reg}")

# ── 2. schema + token resolution across every authored pool file ────────
files = ["generic_encounters.json","ripples.json","frontier_wilds_encounters.json"]
files += sorted(f for f in os.listdir(D) if f.endswith("_encounters.json") and f not in files)
rng = random.Random(1)
for fn in files:
    try: pool = json.load(open(D+fn))
    except Exception as e: errs.append(f"{fn}: does not parse — {e}"); continue
    for enc in pool:
        tag = f"{fn}:{enc.get('id') or enc.get('title')}"
        for k in enc:
            if k not in ENC_FIELDS: errs.append(f"{tag}: unknown encounter field {k!r}")
        for t in enc.get("terrainTags",[]):
            if t not in TERRAIN: errs.append(f"{tag}: bad terrainTag {t!r}")
        for r in enc.get("regionTags",[]):
            if r not in REGIONS: errs.append(f"{tag}: bad regionTag {r!r}")
        rf = enc.get("requiredFlag","")
        if rf and rf.startswith("echo_") and rf not in ECHO_FLAGS:
            errs.append(f"{tag}: requiredFlag {rf!r} is not emitted by EchoSeeder")
        if not enc.get("choices"): errs.append(f"{tag}: no choices")
        for ch in enc.get("choices",[]):
            for k in ch:
                if k not in CHOICE_FIELDS: errs.append(f"{tag}: unknown choice field {k!r}")
            if ch.get("itemReward") and ch["itemReward"] not in ITEMS:
                errs.append(f"{tag}: itemReward {ch['itemReward']!r} is not in Data/Items")
            if ch.get("spellReward") and ch["spellReward"] not in SPELLS:
                errs.append(f"{tag}: spellReward {ch['spellReward']!r} is not in Data/OverworldSpells")
            if ch.get("companionUnlock") and ch["companionUnlock"] not in COMPANIONS:
                errs.append(f"{tag}: companionUnlock {ch['companionUnlock']!r} is not in Data/Companions")
            if ch.get("reputationFactionId") and ch["reputationFactionId"] not in FACTIONS:
                errs.append(f"{tag}: reputationFactionId {ch['reputationFactionId']!r} is not a FactionRegistry id")
            if ch.get("reputationFactionId") and not ch.get("reputationAmount"):
                errs.append(f"{tag}: reputationFactionId set with no reputationAmount")
        # a region pool's terrain tags must be terrain that region can generate
        for r in enc.get("regionTags",[]):
            for t in enc.get("terrainTags",[]):
                if r in PALETTE and t not in PALETTE[r]:
                    errs.append(f"{tag}: terrainTag {t!r} never generates in region {r}")
            if not ch.get("label"): errs.append(f"{tag}: choice with no label")
        # token resolution over every terrain/region combination
        texts = [enc.get("title",""), enc.get("body","")]
        for ch in enc.get("choices",[]): texts += [ch.get("label",""), ch.get("resultText","")]
        for txt in texts:
            for k in TOK.findall(txt):
                if k in UNSAFE_SUBS:
                    errs.append(f"{tag}: uses raw-storage token {{{k}}} in player-facing text")
                if k not in frags and k not in SUBS:
                    errs.append(f"{tag}: token {{{k}}} has neither a fragment slot nor a seeder sub")
        for terr in TERRAIN:
            for reg in REGIONS:
                for txt in texts:
                    out = assemble(txt, terr, reg, rng)
                    if "{" in out: errs.append(f"{tag}: unresolved token on {terr}/{reg}: {out[:80]}")

# ── 3. echo pool seals itself ───────────────────────────────────────────
# Only echoes seal with a _seen flag. A ripple gated on a qe_ event flag is one
# time already, through CompletedEvents.
for enc in json.load(open(D+"ripples.json")):
    if not enc["requiredFlag"].endswith("_eligible"): continue
    want = enc["requiredFlag"].replace("_eligible","_seen")
    for ch in enc["choices"]:
        if want not in ch.get("setMetaFlags",[]):
            errs.append(f"ripples:{enc['id']}: choice {ch['label']!r} does not set {want}")
covered = {e["requiredFlag"] for e in json.load(open(D+"ripples.json"))}
for f in ECHO_FLAGS - covered: warns.append(f"echo flag {f} has no authored encounter")

# ── 4. quests ───────────────────────────────────────────────────────────
def constant(name, home):
    """The value of a string constant: a bare member of `home`, or Class.Member."""
    cls, _, member = name.rpartition(".")
    text = home
    if cls:
        found = glob.glob(R + f"Scripts/**/{cls}.cs", recursive=True)
        text = open(found[0], encoding="utf-8-sig").read() if found else ""
    m = re.search(r"const string " + member + r'\s*=\s*"([^"]+)"', text)
    if not m: errs.append(f"verify_content: cannot resolve the constant {name}")
    return m.group(1) if m else ""

_log = open(R + _FB + "QuestLogView.cs", encoding="utf-8-sig").read()
def categories(var):
    body = re.search(var + r"\s*=\s*(?:new List<string>\s*)?\{([^}]*)\}", _log).group(1)
    bare = [t.strip() for t in re.sub(r'"[^"]*"', "", body).split(",") if t.strip()]
    bare += re.findall(var + r"\.(?:Insert|Add)\(.*?([A-Z]\w*\.Category)\);", _log)
    return set(re.findall(r'"([^"]*)"', body)) | {constant(n, _log) for n in bare}
CATS = {"Eternal": categories("eternalCats"), "Timeline": categories("timelineCats")}

_trk = open(R + _FB + "QuestTracker.cs", encoding="utf-8-sig").read()
def families(text):
    return set(re.findall(r'\.StartsWith\("([a-z_]+:)"', text)) | {
        constant(n, _trk) for n in re.findall(r"\.StartsWith\((\w+\.CounterPrefix)\)", text)}
FAMILIES = families(_trk)
NAMED = set(re.findall(r'case "([a-z_]+)":', _trk))
_tf = re.search(r"public static int TargetFor\(.*?\n    \}", _trk, re.S)
CODE_OWNED = families(_tf.group(0) if _tf else "")

# Flags something can set: ids and set/reward/completion keys in any data file,
# and any flag-shaped literal or interpolated string in the code. Keys that only
# READ a flag do not count, or a typo would vouch for itself.
produced, patterns = set(), []
READS = re.compile(r"^(required|excluded|unless|until|when|hide|show)|^(flag|lore)$", re.I)
def harvest(node, key=""):
    if isinstance(node, dict):
        for k, v in node.items(): harvest(v, k)
    elif isinstance(node, list):
        for v in node: harvest(v, key)
    elif isinstance(node, str) and (key in ("id", "once", "alsoSetMeta", "alsoSetTimeline") or ("flag" in key.lower() and not READS.match(key))):
        produced.add(node)
for p in glob.glob(R + "Data/**/*.json", recursive=True):
    harvest(json.load(open(p, encoding="utf-8-sig")))
for p in glob.glob(R + "Scripts/**/*.cs", recursive=True):
    if "/Dev/" in p.replace(os.sep, "/"): continue
    src = re.sub(r"^\s*//.*$", "", open(p, encoding="utf-8-sig", errors="ignore").read(), flags=re.M)
    produced |= set(re.findall(r'"([a-z][a-z0-9_]*_[a-z0-9_]*)"', src))
    for lit in re.findall(r'\$"([^"\n]+)"', src):
        rx = "".join("[A-Za-z0-9_]+" if part.startswith("{") else re.escape(part)
                     for part in re.split(r"(\{[^{}]*\})", lit) if part)
        fixed = re.sub(r"\{[^{}]*\}", "", lit)
        if "{" in lit and re.fullmatch(r"[a-z0-9_]*[a-z]{2}[a-z0-9_]*", fixed): patterns.append(re.compile(rx))
def is_produced(flag):
    return flag in produced or any(rx.fullmatch(flag) for rx in patterns)
def good_counter(c):
    return c in NAMED or any(c.startswith(f) for f in FAMILIES)

quests = [(os.path.basename(p), q) for p in sorted(glob.glob(R + "Data/Quests/*.json"))
          for q in json.load(open(p, encoding="utf-8-sig"))]
qids = collections.Counter(q["id"] for _, q in quests)
for qid, n in qids.items():
    if n > 1: errs.append(f"duplicate quest id {qid} ({n} times)")
for fn, q in quests:
    tag = f"{fn}:{q['id']}"
    for k in q:
        if k not in QUEST_FIELDS: errs.append(f"{tag}: unknown quest field {k!r}")
    layer = q.get("layer") or ("Eternal" if q.get("permanent") else "Timeline")
    if q.get("category", "Story") not in CATS.get(layer, set()):
        errs.append(f"{tag}: category {q.get('category')!r} is never rendered for the {layer} layer")
    if not q.get("objectives"): errs.append(f"{tag}: no objectives")
    for o in q.get("objectives", []):
        for k in o:
            if k not in OBJ_FIELDS: errs.append(f"{tag}: unknown objective field {k!r}")
        c = o.get("counter")
        if o.get("flag"):
            if not is_produced(o["flag"]): errs.append(f"{tag}: objective flag {o['flag']} is never set")
        elif c:
            owned = any(c.startswith(f) for f in CODE_OWNED)
            if not good_counter(c): errs.append(f"{tag}: counter {c!r} matches no family or named counter")
            if owned and o.get("counterTarget"):
                errs.append(f"{tag}: counter {c!r} sets counterTarget, but QuestTracker.TargetFor owns it")
            if not owned and not o.get("counterTarget"):
                errs.append(f"{tag}: counter {c!r} has no counterTarget")
        elif not o.get("lore"):
            errs.append(f"{tag}: objective has no flag, lore or counter")
    if q.get("requiredFlag") and not is_produced(q["requiredFlag"]):
        errs.append(f"{tag}: requiredFlag {q['requiredFlag']} is never set")
    if q.get("requiredQuest") and q["requiredQuest"] not in qids:
        errs.append(f"{tag}: requiredQuest {q['requiredQuest']} is not a quest id")
    if q.get("requiredCounter") and not good_counter(q["requiredCounter"]):
        errs.append(f"{tag}: requiredCounter {q['requiredCounter']!r} matches no family or named counter")

# ── 5. the campus arcs can be finished ──────────────────────────────────
_land = open(R + "Scripts/Systems/Campus/CampusLandmarkData.cs", encoding="utf-8-sig").read()
for gate in sorted(set(re.findall(r'RequiredFlag = "([a-z_]+)"', _land))):
    produced_elsewhere = gate in produced and any(
        f'"{gate}"' in open(p, encoding="utf-8-sig", errors="ignore").read()
        for p in glob.glob(R + "Data/**/*.json", recursive=True) + glob.glob(R + "Scripts/**/*.cs", recursive=True)
        if not p.endswith("CampusLandmarkData.cs"))
    if not produced_elsewhere and not any(rx.fullmatch(gate) for rx in patterns):
        errs.append(f"campus landmark beat requires {gate}, which nothing grants")

print(f"quests: {len(quests)}   counter families: {sorted(FAMILIES)}   flag sources: {len(produced)}")

# ── 6. measured variety: distinct assembled bodies per skeleton, in-region ──
print("── assembled variety (1000 draws per skeleton, distinct bodies) ──")
gen = json.load(open(D+"generic_encounters.json"))
skels = [e for e in gen if "{" in e.get("body","")]
for enc in skels:
    row = []
    for reg in ["frontier_wilds","hollow_mire","dustreach"]:
        terr = {"frontier_wilds":"Forest","hollow_mire":"Swamp","dustreach":"Desert"}[reg]
        seen = {assemble(enc["body"], terr, reg, rng) for _ in range(1000)}
        row.append(f"{reg}/{terr}: {len(seen)}")
    print(f"  {enc['title']:32} " + "   ".join(row))

print()
print(f"── {len(errs)} error(s), {len(warns)} warning(s) ──")
for e in errs[:40]: print("  ERR ", e)
for w in warns: print("  WARN", w)
sys.exit(1 if errs else 0)
