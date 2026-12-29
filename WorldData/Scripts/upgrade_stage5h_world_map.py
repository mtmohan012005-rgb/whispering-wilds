"""Stage 5H C5.5: Upgrade WBP_WorldMap cleanly to add TN_AGASTHYAMALAI_KMTR
(IMG_AgasthyamalaiAtlas + 14 mathematically-placed PIN_AGY_* widgets + ApplyAgasthyamalaiPins
+ _isAgy branch in UpdatePlayerMarker with halfExt = 1,612,800.0 cm).

STRICT PRESERVATION:
- Preserves ALL 6 existing region branches (WG, Anamalai, Kolli, Pachaimalai, Kalrayan, Javadi)
  and does NOT modify TXT_MapHeader, TXT_MapHeaderTA, TXT_MapLegend, DA_WorldRegionRegistry,
  DA_Region_Agasthyamalai (8 km placeholder), WBP_WorldRegionSelect, or BP_TWW_GameInstance!
- Keeps BTN_FastTravelLocked disabled.
"""
import json, os, time, urllib.request, uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
_headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
_inited = False


def post_mcp(payload):
    req = urllib.request.Request(URL, data=json.dumps(payload).encode("utf-8"), headers=_headers, method="POST")
    with urllib.request.urlopen(req, timeout=180) as resp:
        sid = resp.headers.get("Mcp-Session-Id")
        if sid:
            _headers["Mcp-Session-Id"] = sid
        body = resp.read().decode("utf-8")
        return json.loads(body) if body else {}


def mcp(toolset, tool, args):
    global _inited
    if not _inited:
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "s5h_map", "version": "1.0"}}})
        try:
            post_mcp({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception:
            pass
        _inited = True
    res = post_mcp({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": toolset, "tool_name": tool, "arguments": args}}})
    txt = res["result"]["content"][0]["text"]
    if res["result"].get("isError"):
        raise RuntimeError(f"MCP error {toolset}.{tool}: {txt}")
    try:
        return json.loads(txt).get("returnValue")
    except Exception:
        return txt


def wrpc(code, timeout_sec=180):
    os.makedirs(RPC_DIR, exist_ok=True)
    req_id = uuid.uuid4().hex
    for s in (CMD_PATH, RES_PATH):
        if os.path.exists(s):
            os.remove(s)
    tmp = CMD_PATH + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump({"id": req_id, "code": code}, f)
        f.flush()
        os.fsync(f.fileno())
    os.replace(tmp, CMD_PATH)
    end = time.time() + timeout_sec
    while time.time() < end:
        time.sleep(0.3)
        if os.path.exists(RES_PATH):
            try:
                d = json.load(open(RES_PATH, "r", encoding="utf-8"))
            except Exception:
                continue
            if d.get("id") == req_id:
                if not d.get("ok"):
                    raise RuntimeError("WWRPC error:\n" + str(d.get("error")))
                return d.get("result")
    raise TimeoutError("WWRPC timeout")


WBP = "/Game/TheWhisperingWilds/UI/WBP_WorldMap.WBP_WorldMap"
WBP_REF = {"refPath": WBP}
UMG = "UMGToolSet.UMGToolSet"
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"

# Exact verified C4 POI list (matches BP_WorldPOIMarker locations in L_TN_Agasthyamalai)
AGY_POIS = [
    ("PIN_AGY_Papanasam",         412159.0, -918109.2, "[S]",  "GOLD",  "Papanasam [REAL]"),
    ("PIN_AGY_Checkpost",         398500.0, -923900.0, "[C]",  "FICT",  "Checkpost [FICT]"),
    ("PIN_AGY_Ambasamudram",     1293708.0, -817004.7, "[S]",  "GOLD",  "Ambasamudram [REAL]"),
    ("PIN_AGY_Vikramasingapuram", 652507.2, -930803.1, "[S]",  "GOLD",  "Vikramasingapuram [REAL]"),
    ("PIN_AGY_AgasthiyarFalls",   373393.8, -818349.3, "[W]",  "WATER", "Agasthyar Falls [REAL]"),
    ("PIN_AGY_ManimutharDam",     888500.0, -296500.0, "[D]",  "MINT",  "Manimuthar Dam [REAL]"),
    ("PIN_AGY_ManimutharFalls",   905036.8,  120153.0, "[W]",  "WATER", "Manimuthar Falls [REAL]"),
    ("PIN_AGY_MundanthuraiGate",  169693.2, -550800.1, "[C]",  "FICT",  "Mundanthurai Gate [REAL]"),
    ("PIN_AGY_KaraiyarDamView",  -194000.0, -246500.0, "[D]",  "FICT",  "Karaiyar Lookout [REAL]"),
    ("PIN_AGY_Banatheertham",    -234329.1,   34374.1, "[R]",  "RED",   "Banatheertham [RESTRICTED]"),
    ("PIN_AGY_ServalarValley",   -422139.2, -719223.0, "[R]",  "RED",   "Servalar [RESTRICTED]"),
    ("PIN_AGY_UpperKodayar",      612005.4, 1374514.0, "[R]",  "FICT",  "Upper Kodayar [RESTRICTED]"),
    ("PIN_AGY_ManjolaiCorridor",  838918.5,  661700.2, "[R]",  "FICT",  "Manjolai [RESTRICTED]"),
    ("PIN_AGY_AgasthyamalaPeak", -926482.0,  154803.6, "[R^]", "PURP",  "Agasthyamala 1816m [RESTRICTED]"),
]
agy_pin_names = [p[0] for p in AGY_POIS]

# Existing pin sets (MUST match live WBP_WorldMap!)
jvd_pin_names = ["PIN_JVD_Alangayam", "PIN_JVD_Kavalur", "PIN_JVD_Jamunamarathur", "PIN_JVD_KomutteriLake", "PIN_JVD_BeemaFalls", "PIN_JVD_Patrakadu", "PIN_JVD_CheyyaruRiver", "PIN_JVD_CheyyarFarm"]
kal_pin_names = ["PIN_KAL_ChinnaCrest", "PIN_KAL_Manimuktha", "PIN_KAL_Karumandurai", "PIN_KAL_Vellimalai", "PIN_KAL_PeriyarFalls", "PIN_KAL_GomukhiDam"]
pcm_pin_names = ["PIN_PCM_PachaiPeak", "PIN_PCM_KoraiyarFalls", "PIN_PCM_CheckDam", "PIN_PCM_Pachaiyoor", "PIN_PCM_TuraiyurGate", "PIN_PCM_Kombaiyoor"]
khl_pin_names = ["PIN_KHL_GhatHairpins", "PIN_KHL_GorgeFalls", "PIN_KHL_Malaiyoor", "PIN_KHL_CoffeeEstates", "PIN_KHL_CheckDam", "PIN_KHL_Seekupara"]
anm_pin_names = ["PIN_ANM_Sholayar", "PIN_ANM_Waterfall", "PIN_ANM_ValparaiStation", "PIN_ANM_TopslipCamp", "PIN_ANM_GrassHills", "PIN_ANM_Kadamparai"]
wg_left_pins  = ["PIN_LandmarkLake", "PIN_MudumalaiShola", "PIN_Doddabetta", "PIN_LandmarkOutpost", "PIN_CoonoorTea", "PIN_AvalancheHamlet", "PIN_MissionMarker", "PIN_KallarWaterfall"]

print("[1/4] Adding IMG_AgasthyamalaiAtlas & 14 PIN_AGY_* widgets...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing["RootCanvas"]["widget"]

if "IMG_AgasthyamalaiAtlas" not in existing:
    mcp(UMG, "AddWidget", {"widgetBlueprint": WBP_REF, "widgetClass": {"refPath": "/Script/UMG.Image"}, "widgetDisplayName": "IMG_AgasthyamalaiAtlas", "parentWidget": root_ref})

for pname in agy_pin_names:
    if pname not in existing:
        mcp(UMG, "AddWidget", {"widgetBlueprint": WBP_REF, "widgetClass": {"refPath": "/Script/UMG.TextBlock"}, "widgetDisplayName": pname, "parentWidget": root_ref})

info2 = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
by_name2 = {w["widgetName"]: w for w in info2["widgets"]}
all_vars = ["IMG_AgasthyamalaiAtlas"] + agy_pin_names
for vname in all_vars:
    if vname in by_name2 and not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {"widgetBlueprint": WBP_REF, "widget": by_name2[vname]["widget"], "bIsVariable": True})

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
time.sleep(0.5)

print("[2/4] Styling IMG_AgasthyamalaiAtlas & mathematically positioning 14 PIN_AGY_* widgets...", flush=True)
pois_json = json.dumps(AGY_POIS)
r_style = wrpc(f"""
import unreal, json
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
agy_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas')
roboto = unreal.load_asset('/Engine/EngineFonts/Roboto')
mf = unreal.find_object(wt, 'Map_Frame')
ia = unreal.find_object(wt, 'IMG_AgasthyamalaiAtlas')
if mf and ia and agy_tex:
    ia.modify()
    br = ia.get_editor_property('brush')
    br.set_editor_property('resource_object', agy_tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ia.set_editor_property('brush', br)
    if mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot) and ia.slot and isinstance(ia.slot, unreal.CanvasPanelSlot):
        ia.slot.set_anchors(mf.slot.get_anchors())
        ia.slot.set_offsets(mf.slot.get_offsets())
        ia.slot.set_alignment(mf.slot.get_alignment())
        ia.slot.set_z_order(6)
    ia.set_visibility(unreal.SlateVisibility.COLLAPSED)

COLS = {{
    'GOLD':  (1.00, 0.88, 0.36, 1.0),
    'WATER': (0.35, 0.94, 1.00, 1.0),
    'MINT':  (0.49, 0.91, 0.64, 1.0),
    'FICT':  (1.00, 0.65, 0.30, 1.0),
    'RED':   (1.00, 0.38, 0.38, 1.0),
    'PURP':  (0.85, 0.57, 1.00, 1.0),
}}
# Exact transform from world cm (32.256 km) -> atlas (36..860 / 1400, 52..876 / 920) -> Map_Frame (0.08..0.68, 0.16..0.88)
def world_to_anchor(x_cm, y_cm):
    nx = max(0.0, min(1.0, (x_cm + 1612800.0) / 3225600.0))
    ny = max(0.0, min(1.0, (y_cm + 1612800.0) / 3225600.0))
    return (0.095429 + 0.353143 * nx, 0.200696 + 0.644870 * ny)

placed = 0
for pname, x, y, glyph, ckey, tip in json.loads({pois_json!r}):
    tb = unreal.find_object(wt, pname)
    if not tb:
        continue
    ax, ay = world_to_anchor(x, y)
    tb.modify()
    tb.set_text(unreal.Text(glyph))
    tb.set_tool_tip_text(unreal.Text(tip))
    tb.set_color_and_opacity(unreal.SlateColor(specified_color=unreal.LinearColor(*COLS[ckey])))
    tb.set_shadow_offset(unreal.Vector2D(1.0, 1.0))
    tb.set_shadow_color_and_opacity(unreal.LinearColor(0.0, 0.0, 0.0, 0.95))
    fi = tb.get_editor_property('font')
    if roboto:
        fi.set_editor_property('font_object', roboto)
    fi.set_editor_property('size', 8.0)
    tb.set_editor_property('font', fi)
    if tb.slot and isinstance(tb.slot, unreal.CanvasPanelSlot):
        tb.slot.set_anchors(unreal.Anchors(minimum=unreal.Vector2D(ax - 0.008, ay - 0.011), maximum=unreal.Vector2D(ax + 0.016, ay + 0.011)))
        tb.slot.set_offsets(unreal.Margin(0.0, 0.0, 0.0, 0.0))
        tb.slot.set_alignment(unreal.Vector2D(0.0, 0.0))
        tb.slot.set_z_order(8)
    tb.set_visibility(unreal.SlateVisibility.COLLAPSED)
    placed += 1

btn_ft = unreal.find_object(wt, 'BTN_FastTravelLocked')
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)

unreal.BlueprintEditorLibrary.compile_blueprint(wbp)
unreal.EditorAssetLibrary.save_loaded_asset(wbp, False)
result = {{'placed': placed, 'ft_enabled': btn_ft.get_is_enabled() if btn_ft else None}}
""")
print("  Style:", r_style, flush=True)

print("[3/4] Adding ApplyAgasthyamalaiPins & 7-branch UpdatePlayerMarker...", flush=True)
wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("ApplyAgasthyamalaiPins", "ApplyJavadiPins", "ApplyKalrayanPins", "ApplyPachaimalaiPins", "ApplyKolliPins", "ApplyAnamalaiPins", "ApplyWGPins"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})

def vis_block(names):
    return "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in names])

agy_vis = vis_block(["IMG_AgasthyamalaiAtlas"] + agy_pin_names)
jvd_vis = vis_block(["IMG_JavadiAtlas"] + jvd_pin_names)
kal_vis = vis_block(["IMG_KalrayanAtlas"] + kal_pin_names)
pcm_vis = vis_block(["IMG_PachaimalaiAtlas"] + pcm_pin_names)
khl_vis = vis_block(["IMG_KolliAtlas"] + khl_pin_names)
anm_vis = vis_block(["IMG_AnamalaiAtlas"] + anm_pin_names)
wg_vis  = vis_block(wg_left_pins)

def build_apply_fn(fname, a, j, k, p, kh, an, wg):
    return (
        f"(fn {fname} ()\n"
        f"  {agy_vis.format(vis=a)}\n"
        f"  {jvd_vis.format(vis=j)}\n"
        f"  {kal_vis.format(vis=k)}\n"
        f"  {pcm_vis.format(vis=p)}\n"
        f"  {khl_vis.format(vis=kh)}\n"
        f"  {anm_vis.format(vis=an)}\n"
        f"  {wg_vis.format(vis=wg)})"
    )

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyAgasthyamalaiPins"}, "code": build_apply_fn("ApplyAgasthyamalaiPins", "Visible",   "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyJavadiPins"},        "code": build_apply_fn("ApplyJavadiPins",        "Collapsed", "Visible",   "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyKalrayanPins"},      "code": build_apply_fn("ApplyKalrayanPins",      "Collapsed", "Collapsed", "Visible",   "Collapsed", "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyPachaimalaiPins"},   "code": build_apply_fn("ApplyPachaimalaiPins",   "Collapsed", "Collapsed", "Collapsed", "Visible",   "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyKolliPins"},         "code": build_apply_fn("ApplyKolliPins",         "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Visible",   "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyAnamalaiPins"},      "code": build_apply_fn("ApplyAnamalaiPins",      "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Visible",   "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyWGPins"},            "code": build_apply_fn("ApplyWGPins",            "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Visible")})

update_fn_dsl = """
(fn UpdatePlayerMarker ()
  (CallFunction|RefreshPlayerLocation)
  (bind _lvl (Game|GetCurrentLevelName true))
  (bind _isTest (Utilities|String|EqualExactly(String) _lvl "L_TN_TestRegion_Nilgiris"))
  (bind _isAnm (Utilities|String|EqualExactly(String) _lvl "L_TN_Anamalai"))
  (bind _isKhl (Utilities|String|EqualExactly(String) _lvl "L_TN_KolliHills"))
  (bind _isPcm (Utilities|String|EqualExactly(String) _lvl "L_TN_Pachaimalai"))
  (bind _isKal (Utilities|String|EqualExactly(String) _lvl "L_TN_KalrayanHills"))
  (bind _isJvd (Utilities|String|EqualExactly(String) _lvl "L_TN_JavadiHills"))
  (bind _isAgy (Utilities|String|EqualExactly(String) _lvl "L_TN_Agasthyamalai"))
  (bind _halfExt (select _isAgy 1612800.0 (select _isJvd 1411200.0 (select _isKal 1411200.0 (select _isPcm 403200.0 (select _isKhl 403200.0 (select _isAnm 403200.0 (select _isTest 403200.0 1008000.0))))))))
  (bind _loc (Variables|Default|GetCachedPlayerLoc))
  (bind _span (* 2.0 _halfExt))
  (bind _nx (Math|Float|Clamp(Float) (/ (+ (.x _loc) _halfExt) _span) 0.0 1.0))
  (bind _ny (Math|Float|Clamp(Float) (/ (+ (.y _loc) _halfExt) _span) 0.0 1.0))
  (bind _ax (Math|Float|Clamp(Float) (- (+ 0.0954 (* 0.3531 _nx)) 0.018) 0.095 0.440))
  (bind _ay (Math|Float|Clamp(Float) (- (+ 0.2007 (* 0.6449 _ny)) 0.022) 0.196 0.838))
  (Layout|CanvasSlot|SetAnchors
    :self (Slot|SlotasCanvasSlot :Widget (Variables|WBP_WorldMap|GetPIN_PlayerMarker))
    :InAnchors (Utilities|Struct|MakeAnchors
      :Minimum (Math|Vector2D|MakeVector2D _ax _ay)
      :Maximum (Math|Vector2D|MakeVector2D (+ _ax 0.145) (+ _ay 0.028))))
  (bind _xm (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.x _loc) 100.0))))
  (bind _ym (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.y _loc) 100.0))))
  (bind _zm (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.z _loc) 100.0))))
  (bind _reg (select _isAgy "TN_AGASTHYAMALAI_KMTR (32.26 km DEM - C5 DEV)" (select _isJvd "TN_JAVADI (28.22 km REAL DEM)" (select _isKal "TN_KALRAYAN (28.22 km REAL DEM)" (select _isPcm "TN_PACHAIMALAI (8.06 km REAL DEM)" (select _isKhl "TN_KOLLI_HILLS (8.06 km REAL DEM)" (select _isAnm "TN_ANAMALAI (8.06 km REAL DEM)" (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)"))))))))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8))
  (if _isAgy
    (CallFunction|ApplyAgasthyamalaiPins)
    (if _isJvd
      (CallFunction|ApplyJavadiPins)
      (if _isKal
        (CallFunction|ApplyKalrayanPins)
        (if _isPcm
          (CallFunction|ApplyPachaimalaiPins)
          (if _isKhl
            (CallFunction|ApplyKolliPins)
            (if _isAnm
              (CallFunction|ApplyAnamalaiPins)
              (CallFunction|ApplyWGPins))))))))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:UpdatePlayerMarker"}, "code": update_fn_dsl})

print("[4/4] Explicitly wiring 6-branch exec chain & saving WBP_WorldMap...", flush=True)
fix_res = wrpc(r"""
import unreal
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
pm = unreal.find_object(wt, 'PIN_PlayerMarker')
if pm and pm.slot and pm.slot.get_z_order() < 10:
    pm.modify()
    pm.slot.set_z_order(10)

ufn = bel.find_graph(wbp, unreal.Name('UpdatePlayerMarker'))
uge = bge.get_graph_editor(ufn)
branches = []
calls = {}
set_txt = None
for n in uge.list_all_nodes():
    cname = n.get_class().get_name()
    title = str(bel.get_node_title(n))
    if cname == 'K2Node_IfThenElse':
        branches.append(n)
    elif 'Set Text' in title or 'SetText' in title:
        set_txt = n
    else:
        for k in ('ApplyAgasthyamalaiPins', 'ApplyJavadiPins', 'ApplyKalrayanPins', 'ApplyPachaimalaiPins', 'ApplyKolliPins', 'ApplyAnamalaiPins', 'ApplyWGPins'):
            if k in title:
                calls[k] = n

def _pin(node, pname):
    for p in bel.list_all_pins(node):
        if str(p.get_pin_name()).lower() == pname.lower():
            return p
    return None

brs = {}
for b in branches:
    c_pin = _pin(b, 'Condition')
    cond_val = ''
    if c_pin:
        for lp in c_pin.list_connected_pins():
            eq_n = lp.get_owning_node()
            b_pin = _pin(eq_n, 'B') if eq_n else None
            if b_pin:
                cond_val = str(b_pin.get_pin_value())
    for k, needle in [('agy', 'Agasthyamalai'), ('jvd', 'JavadiHills'), ('kal', 'KalrayanHills'), ('pcm', 'Pachaimalai'), ('khl', 'KolliHills'), ('anm', 'Anamalai')]:
        if needle in cond_val:
            brs[k] = b

for cn in calls.values():
    for p in bel.list_all_pins(cn):
        if str(p.get_pin_name()).lower() in ('execute', 'then'):
            p.break_pin_links()

ok = {}
if set_txt and 'agy' in brs:
    pt = _pin(set_txt, 'then'); pe = _pin(brs['agy'], 'execute')
    if pt and pe:
        pt.break_pin_links(); pe.break_pin_links()
        ok['txt_agy'] = pt.try_create_connection(pe)

chain = [
    ('agy', 'ApplyAgasthyamalaiPins', 'jvd'),
    ('jvd', 'ApplyJavadiPins',        'kal'),
    ('kal', 'ApplyKalrayanPins',      'pcm'),
    ('pcm', 'ApplyPachaimalaiPins',   'khl'),
    ('khl', 'ApplyKolliPins',         'anm'),
]
for tag, cname, nxt in chain:
    if tag in brs and cname in calls:
        pt = _pin(brs[tag], 'then'); pk = _pin(calls[cname], 'execute')
        if pt and pk:
            pt.break_pin_links(); pk.break_pin_links()
            ok[f'{tag}_then'] = pt.try_create_connection(pk)
    if tag in brs and nxt in brs:
        pe = _pin(brs[tag], 'else'); pn = _pin(brs[nxt], 'execute')
        if pe and pn:
            pe.break_pin_links(); pn.break_pin_links()
            ok[f'{tag}_else'] = pe.try_create_connection(pn)

if 'anm' in brs and 'ApplyAnamalaiPins' in calls and 'ApplyWGPins' in calls:
    it = _pin(brs['anm'], 'then'); pa = _pin(calls['ApplyAnamalaiPins'], 'execute')
    ie = _pin(brs['anm'], 'else'); pw = _pin(calls['ApplyWGPins'], 'execute')
    if it and pa:
        it.break_pin_links(); pa.break_pin_links()
        ok['anm_then'] = it.try_create_connection(pa)
    if ie and pw:
        ie.break_pin_links(); pw.break_pin_links()
        ok['anm_else_wg'] = ie.try_create_connection(pw)

result = {'branches': len(branches), 'found_brs': sorted(brs.keys()), 'found_calls': sorted(calls.keys()), 'ok': ok}
""")
print("  Wiring:", fix_res, flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
mcp(BP, "compile_blueprint", {"blueprint": WBP_REF})

chk = wrpc(r"""
import unreal
bge = unreal.BlueprintGraphEditor
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
tot_errs = tot_warns = 0
for g in (getattr(wbp, 'ubergraph_pages', []) or []) + (getattr(wbp, 'function_graphs', []) or []):
    ge = bge.get_graph_editor(g)
    tot_errs += len(list(ge.list_nodes_with_errors()))
    tot_warns += len(list(ge.list_nodes_with_warnings()))
saved = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
result = {'tot_errs': tot_errs, 'tot_warns': tot_warns, 'saved': bool(saved)}
""")
print("  Final compile & save:", chk, flush=True)
