"""Reads the live Enchanter cards and works out each half's target and verbs.

Effect tags and classes are read from the RegisterEffect calls in
Scripts/Cards/Loader, so a new effect needs no edit here."""
import json, glob, os, re

_HERE = os.path.dirname(os.path.abspath(__file__))
_ROOT = os.path.normpath(os.path.join(_HERE, "..", ".."))
_CARDS = os.path.join(_ROOT, "Data", "Cards")

def _registry():
    """Effect name -> (tag, class), parsed from the C# registration sites."""
    reg = {}
    for path in sorted(glob.glob(os.path.join(_ROOT, "Scripts", "Cards", "Loader", "*.cs"))):
        text = re.sub(r'^\s*//.*$', '', open(path, encoding='utf-8-sig').read(), flags=re.M)
        parts = re.split(r'RegisterEffect\("(\w+)"', text)
        for name, body in zip(parts[1::2], parts[2::2]):
            # The body ends where the next registration of any kind starts.
            body = re.split(r'\bRegister\w+\("|\n    (?:private|public|internal) ', body)[0]
            cls = re.search(r'return new (\w+)', body) or re.search(r'new (\w+Effect)\b', body)
            tag = re.findall(r'\.WithTag\("(\w+)"\)', body)
            helper = 'PrepareGlyphEffect' if 'BuildPrepareGlyph(' in body else None
            reg[name] = (tag[-1] if tag else None, helper or (cls.group(1) if cls else None))
    return reg

REG = _registry()
COMPOSITE={'sequence','choose_one','conditional','for_each_target','retarget'}
INSCRIBE_CLASSES={'PrepareGlyphEffect','EnchantPillarEffect','ReflectWardEffect','SpellAnchorEffect','InscribeEffect'}
TAG2VERB={'Damage':'STRIKE','SelfDamage':'STRIKE','Control':'BIND','Status':'BIND','Debuff':'BIND',
 'Movement':'MOVE','Displace':'MOVE','Defense':'WARD','Heal':'WARD','Buff':'WARD','Summon':'WARD',
 'CardDraw':'INVOKE','Mana':'INVOKE','Foresight':'INVOKE'}
CLASS_OVERRIDE={'ScryEffect':'INVOKE'}
IGNORE={'Weave'}
RING=['WARD','MOVE','INSCRIBE','INVOKE','BIND','STRIKE']

def leaves(e,out):
    if isinstance(e,list):
        for x in e: leaves(x,out)
        return
    if not isinstance(e,dict): return
    t=e.get('type')
    if t in COMPOSITE:
        for k in ('steps','do','then','else'):
            if k in e: leaves(e[k],out)
        for o in e.get('options',[]): leaves(o.get('effect'),out)
        return
    if t: out.append(t)
    for k,v in e.items():
        if k=='targeting': continue
        if isinstance(v,(list,dict)): leaves(v,out)

def verbs_of(types):
    vs=set()
    for t in types:
        tag,cls=REG[t]
        if cls in CLASS_OVERRIDE: vs.add(CLASS_OVERRIDE[cls]); continue
        if tag in IGNORE: continue
        if tag=='Glyph': vs.add('INSCRIBE' if cls in INSCRIBE_CLASSES else 'INVOKE'); continue
        if tag in TAG2VERB: vs.add(TAG2VERB[tag])
    # A half that only grants Weave still needs a verb (GlyphCipherTags.VerbsOf).
    if not vs and any(REG[t][0]=='Weave' for t in types): vs.add('INVOKE')
    return [v for v in RING if v in vs]

def target_of(t):
    ty=t.get('type')
    if ty in (None,'self','none','global'): return 'SELF'
    if ty in ('unit','unit_then_direction','unit_then_tile','unit_then_unit'):
        return 'ALLY' if t.get('friendlies_only') else 'ENEMY'
    return 'TILE'

def load(d=_CARDS):
    rows=[]
    for f in sorted(glob.glob(os.path.join(d,'enchanter_*.json'))):
        j=json.load(open(f, encoding='utf-8-sig'))
        for half in ('top','bottom'):
            h=j.get(half)
            if not h: continue
            out=[];leaves(h.get('effect'),out)
            rows.append(dict(id=j['id'],half=half,name=h['name'],
                             target=target_of(h.get('targeting') or {}),verbs=verbs_of(out)))
    return rows
