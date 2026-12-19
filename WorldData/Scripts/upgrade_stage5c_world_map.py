"""Stage 5C World Map & Region Registry Integration (DA_Region_KolliHills, DA_WorldRegionRegistry, WBP_WorldMap)."""

import json
import os
import time
import urllib.request
import uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")

_headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
_mcp_inited = False


def post_mcp(payload):
    req = urllib.request.Request(URL, data=json.dumps(payload).encode("utf-8"), headers=_headers, method="POST")
    with urllib.request.urlopen(req, timeout=180) as resp:
        sid = resp.headers.get("Mcp-Session-Id")
        if sid:
            _headers["Mcp-Session-Id"] = sid
        body = resp.read().decode("utf-8")
        return json.loads(body) if body else {}


def mcp(toolset, tool, args):
    global _mcp_inited
    if not _mcp_inited:
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "stage5c_map", "version": "1.0"}}})
        try:
            post_mcp({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception:
            pass
        _mcp_inited = True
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
    if os.path.exists(RES_PATH):
        os.remove(RES_PATH)
    tmp = CMD_PATH + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump({"id": req_id, "code": code}, f)
    for _ in range(8):
        try:
            os.replace(tmp, CMD_PATH)
            break
        except PermissionError:
            time.sleep(0.15)
    else:
        os.replace(tmp, CMD_PATH)
    deadline = time.time() + timeout_sec
    while time.time() < deadline:
        time.sleep(0.35)
        if os.path.exists(RES_PATH):
            try:
                with open(RES_PATH, "r", encoding="utf-8") as f:
                    data = json.load(f)
            except Exception:
                continue
            if data.get("id") == req_id:
                if not data.get("ok"):
                    raise RuntimeError("WWRPC error:\n" + str(data.get("error")))
                return data.get("result")
    raise TimeoutError("Timed out waiting for WWRPC")


WBP = "/Game/TheWhisperingWilds/UI/WBP_WorldMap.WBP_WorldMap"
WBP_REF = {"refPath": WBP}
UMG = "UMGToolSet.UMGToolSet"
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"

# =========================================================================
# 1. REGISTER KOLLI HILLS IN DA_Region_KolliHills & DA_WorldRegionRegistry
# =========================================================================
print("[1/4] Updating DA_Region_KolliHills & importing T_KHL_WorldMap_Atlas...", flush=True)
reg_res = wrpc("""
import unreal
da = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_Region_KolliHills')
reg = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry')
da.modify()
da.set_editor_property('ImplementationStatus', 'Implemented (L_TN_KolliHills)')
da.set_editor_property('WorldLevelPath', '/Game/TheWhisperingWilds/Maps/L_TN_KolliHills')
da.set_editor_property('StreamingDataLayer', 'DL_KHL_MalaiyoorPlateau')
da.set_editor_property('LandscapeMaterialPath', '/Game/TheWhisperingWilds/World/KolliHills/Materials/MI_TN_KolliHills_Landscape')
da.set_editor_property('AmbientAudioCuePath', '/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_EasternGhatsForest')
da.set_editor_property('MacroMapNormX', 0.455)
da.set_editor_property('MacroMapNormY', 0.355)

csv_val = str(reg.get_editor_property('RegionIdsCsv')) if reg else ''
if reg and 'TN_KOLLI_HILLS' not in csv_val:
    reg.modify()
    reg.set_editor_property('RegionIdsCsv', (csv_val + ',TN_KOLLI_HILLS').strip(','))

khl_tex_path = '/Game/TheWhisperingWilds/UI/T_KHL_WorldMap_Atlas'
khl_tex = unreal.load_asset(khl_tex_path)
if not khl_tex:
    task = unreal.AssetImportTask()
    task.filename = r'D:/TheWhisperingWilds/WorldData/Derived/T_KHL_WorldMap_Atlas.png'
    task.destination_path = '/Game/TheWhisperingWilds/UI'
    task.destination_name = 'T_KHL_WorldMap_Atlas'
    task.automated = True
    task.replace_existing = True
    task.save = False
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    khl_tex = unreal.load_asset(khl_tex_path)
if khl_tex:
    khl_tex.modify()
    khl_tex.set_editor_property('compression_settings', unreal.TextureCompressionSettings.TC_EDITOR_ICON)
    khl_tex.set_editor_property('lod_group', unreal.TextureGroup.TEXTUREGROUP_UI)
    khl_tex.set_editor_property('mip_gen_settings', unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
    khl_tex.set_editor_property('srgb', True)

saved = unreal.EditorLoadingAndSavingUtils.save_packages([p for p in (da.get_outermost(), reg.get_outermost() if reg else None, khl_tex.get_outermost() if khl_tex else None) if p], False)
result = {
    'khl_status': da.get_editor_property('ImplementationStatus'),
    'khl_level': da.get_editor_property('WorldLevelPath'),
    'khl_dl': da.get_editor_property('StreamingDataLayer'),
    'khl_mat': da.get_editor_property('LandscapeMaterialPath'),
    'khl_aud': da.get_editor_property('AmbientAudioCuePath'),
    'khl_atlas': bool(khl_tex),
    'registry_csv': str(reg.get_editor_property('RegionIdsCsv')) if reg else None,
    'saved': saved,
}
""")
print("  Region registry:", reg_res, flush=True)

# =========================================================================
# 2. ADD KOLLI HILLS ATLAS + PINS TO WBP_WorldMap & MARK PINS AS VARIABLES
# =========================================================================
print("[2/4] Updating WBP_WorldMap widgets via UMGToolSet...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing_by_name = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing_by_name["RootCanvas"]["widget"]

if "IMG_KolliAtlas" not in existing_by_name:
    mcp(UMG, "AddWidget", {
        "widgetBlueprint": WBP_REF,
        "widgetClass": {"refPath": "/Script/UMG.Image"},
        "widgetDisplayName": "IMG_KolliAtlas",
        "parentWidget": root_ref,
    })

khl_pin_names = [
    "PIN_KHL_GhatHairpins",
    "PIN_KHL_GorgeFalls",
    "PIN_KHL_Malaiyoor",
    "PIN_KHL_CoffeeEstates",
    "PIN_KHL_CheckDam",
    "PIN_KHL_Seekupara",
]
for pname in khl_pin_names + ["PIN_InsetKolli"]:
    if pname not in existing_by_name:
        mcp(UMG, "AddWidget", {
            "widgetBlueprint": WBP_REF,
            "widgetClass": {"refPath": "/Script/UMG.TextBlock"},
            "widgetDisplayName": pname,
            "parentWidget": root_ref,
        })

anm_pin_names = [
    "PIN_ANM_Sholayar",
    "PIN_ANM_Waterfall",
    "PIN_ANM_ValparaiStation",
    "PIN_ANM_TopslipCamp",
    "PIN_ANM_GrassHills",
    "PIN_ANM_Kadamparai",
]
wg_left_pins = [
    "PIN_LandmarkLake",
    "PIN_MudumalaiShola",
    "PIN_Doddabetta",
    "PIN_LandmarkOutpost",
    "PIN_CoonoorTea",
    "PIN_AvalancheHamlet",
    "PIN_MissionMarker",
    "PIN_KallarWaterfall",
]

info2 = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
by_name2 = {w["widgetName"]: w for w in info2["widgets"]}
for vname in ["IMG_KolliAtlas", "IMG_AnamalaiAtlas", "PIN_PlayerMarker", "TXT_RegionStatus"] + khl_pin_names + anm_pin_names + wg_left_pins:
    if vname in by_name2 and not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {
            "widgetBlueprint": WBP_REF,
            "widget": by_name2[vname]["widget"],
            "bIsVariable": True,
        })

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
time.sleep(0.8)

# =========================================================================
# 3. STYLE HEADERS, KOLLI ATLAS, PINS & TAMIL/ENGLISH LABELS VIA WWRPC
# =========================================================================
print("[3/4] Styling Kolli Hills pins, headers & legend...", flush=True)
res_style = wrpc("""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
khl_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_KHL_WorldMap_Atlas')
roboto = unreal.load_asset('/Engine/EngineFonts/Roboto')
tamil_font = unreal.load_asset('/Game/TheWhisperingWilds/UI/Font_Tamil')

mf = unreal.find_object(wt, 'Map_Frame')
ik = unreal.find_object(wt, 'IMG_KolliAtlas')
if mf and ik and khl_tex:
    ik.modify()
    br = ik.get_editor_property('brush')
    br.set_editor_property('resource_object', khl_tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ik.set_editor_property('brush', br)
    if mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot) and ik.slot and isinstance(ik.slot, unreal.CanvasPanelSlot):
        ik.slot.set_anchors(mf.slot.get_anchors())
        ik.slot.set_offsets(mf.slot.get_offsets())
        ik.slot.set_alignment(mf.slot.get_alignment())
        ik.slot.set_z_order(1)
    ik.set_visibility(unreal.SlateVisibility.COLLAPSED)


def style_text(name, text, a_min, a_max, rgba, size, font_obj=None, auto_wrap=False, z=5):
    tb = unreal.find_object(wt, name)
    if not tb:
        return False
    tb.modify()
    tb.set_text(unreal.Text(text))
    tb.set_color_and_opacity(unreal.SlateColor(specified_color=unreal.LinearColor(*rgba)))
    tb.set_shadow_offset(unreal.Vector2D(1.5, 1.5))
    tb.set_shadow_color_and_opacity(unreal.LinearColor(0.0, 0.0, 0.0, 0.95))
    tb.set_auto_wrap_text(auto_wrap)
    fi = tb.get_editor_property('font')
    if font_obj:
        fi.set_editor_property('font_object', font_obj)
    fi.set_editor_property('size', float(size))
    tb.set_editor_property('font', fi)
    if tb.slot and isinstance(tb.slot, unreal.CanvasPanelSlot):
        tb.slot.set_anchors(unreal.Anchors(minimum=unreal.Vector2D(*a_min), maximum=unreal.Vector2D(*a_max)))
        tb.slot.set_offsets(unreal.Margin(0.0, 0.0, 0.0, 0.0))
        tb.slot.set_alignment(unreal.Vector2D(0.0, 0.0))
        tb.slot.set_z_order(z)
    return True


C_WHITE  = (0.95, 0.96, 0.92, 1.0)
C_GOLD   = (1.00, 0.85, 0.30, 1.0)
C_AMBER  = (1.00, 0.78, 0.28, 1.0)
C_TAMIL  = (0.92, 0.88, 0.62, 1.0)
C_WATER  = (0.45, 0.88, 1.00, 1.0)
C_WILD   = (0.58, 0.96, 0.64, 1.0)
C_FICT   = (1.00, 0.82, 0.45, 1.0)

ok = {}
ok['HDR'] = style_text('TXT_MapHeader', 'TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5C)', (0.08, 0.065), (0.68, 0.11), C_GOLD, 18.0, roboto)
ok['HDR_TA'] = style_text('TXT_MapHeaderTA', 'தமிழ்நாடு - மேற்கு மற்றும் கிழக்குத் தொடர்ச்சி மலை வரைபடம்', (0.08, 0.108), (0.68, 0.155), C_TAMIL, 13.5, tamil_font)

legend = (
    'TAMIL NADU WORLD KEY (STAGE 5A / 5B / 5C)\\n'
    '-----------------------------------------\\n'
    '[PLAYABLE] Western Ghats (20.16km DEM)\\n'
    '[PLAYABLE] Anamalai & Valparai (8.06km)\\n'
    '[PLAYABLE] Kolli Hills & E.Ghats (8.06km)\\n'
    '[PLY] Player Position (Live Tracking)\\n'
    '[L] Kolli Hills (REAL): NW Gorge Canyon,\\n'
    '    Seekupara Crest (1338m), W. Escarpment\\n'
    '[FICTIONAL] Malaiyoor Village & Shandy,\\n'
    '    Coffee Camp, Vellaiyoor Check-Dam\\n'
    '[W] Habitats: Elephant, Gaur, Sambar,\\n'
    '    Boar, Bonnet Macaque, Giant Squirrel\\n'
    '=== Ghat Hairpins / Roads  --- Trails'
)
ok['LEGEND'] = style_text('TXT_MapLegend', legend, (0.695, 0.165), (0.945, 0.685), C_WHITE, 10.5, roboto, auto_wrap=True)

# Right Tamil Nadu State Inset highlights ALL THREE playable regions cleanly
ok['WG_INSET']  = style_text('PIN_Nilgiris',      '[*] WESTERN GHATS (PLAYABLE)', (0.464, 0.376), (0.635, 0.402), C_GOLD, 9.0, roboto)
ok['ANM_INSET'] = style_text('PIN_InsetAnamalai', '[*] ANAMALAI 10.33N (PLAYABLE)', (0.466, 0.524), (0.638, 0.550), (0.36, 1.0, 0.56, 1.0), 9.0, roboto)
ok['KHL_INSET'] = style_text('PIN_InsetKolli',    '[*] KOLLI HILLS 11.25N (PLAYABLE)', (0.562, 0.376), (0.684, 0.402), C_AMBER, 9.0, roboto)

# Left DEM Kolli Hills Pins (visible dynamically only when in L_TN_KolliHills)
ok['KHL_GF'] = style_text('PIN_KHL_GorgeFalls',    '[L] NW Gorge Cascade (REAL canyon)',      (0.112, 0.290), (0.310, 0.318), C_WATER, 10.0, roboto)
ok['KHL_GH'] = style_text('PIN_KHL_GhatHairpins',  '[L] Ghat Hairpin Ascent [FICTIONAL rd]', (0.105, 0.605), (0.305, 0.632), C_FICT,  10.0, roboto)
ok['KHL_MV'] = style_text('PIN_KHL_Malaiyoor',     '[S] Malaiyoor Village & Shandy [FICTIONAL]', (0.190, 0.466), (0.400, 0.493), C_FICT, 10.0, roboto)
ok['KHL_CF'] = style_text('PIN_KHL_CoffeeEstates', '[F] Coffee Estate Camp [FICTIONAL]',     (0.285, 0.335), (0.455, 0.362), C_WILD,  10.0, roboto)
ok['KHL_CD'] = style_text('PIN_KHL_CheckDam',      '[W] Check-Dam & Jackfruit [FICTIONAL]',  (0.310, 0.502), (0.465, 0.529), C_WATER, 10.0, roboto)
ok['KHL_SK'] = style_text('PIN_KHL_Seekupara',     '^ Seekupara Crest 1338m (REAL DEM)',     (0.180, 0.688), (0.390, 0.715), C_GOLD,  10.0, roboto)

btn_ft = unreal.find_object(wt, 'BTN_FastTravelLocked')
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)

for pname in ('PIN_KHL_GorgeFalls', 'PIN_KHL_GhatHairpins', 'PIN_KHL_Malaiyoor', 'PIN_KHL_CoffeeEstates', 'PIN_KHL_CheckDam', 'PIN_KHL_Seekupara'):
    tb = unreal.find_object(wt, pname)
    if tb:
        tb.modify()
        tb.set_visibility(unreal.SlateVisibility.COLLAPSED)

unreal.BlueprintEditorLibrary.compile_blueprint(wbp)
unreal.EditorAssetLibrary.save_loaded_asset(wbp, False)
result = {'ok': ok, 'ft_enabled': btn_ft.get_is_enabled() if btn_ft else None}
""")
print("  Style result:", res_style, flush=True)

# =========================================================================
# 4. ADD ApplyKolliPins + REBUILD UpdatePlayerMarker FOR 3 PLAYABLE REGIONS
# =========================================================================
print("[4/4] Rewriting ApplyKolliPins, ApplyAnamalaiPins, ApplyWGPins & UpdatePlayerMarker...", flush=True)
wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("ApplyKolliPins", "ApplyAnamalaiPins", "ApplyWGPins"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})

khl_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_KolliAtlas"] + khl_pin_names])
anm_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_AnamalaiAtlas"] + anm_pin_names])
wg_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in wg_left_pins])

apply_khl_dsl = f"(fn ApplyKolliPins ()\n  {khl_vis.format(vis='Visible')}\n  {anm_vis.format(vis='Collapsed')}\n  {wg_vis.format(vis='Collapsed')})"
apply_anm_dsl = f"(fn ApplyAnamalaiPins ()\n  {khl_vis.format(vis='Collapsed')}\n  {anm_vis.format(vis='Visible')}\n  {wg_vis.format(vis='Collapsed')})"
apply_wg_dsl = f"(fn ApplyWGPins ()\n  {khl_vis.format(vis='Collapsed')}\n  {anm_vis.format(vis='Collapsed')}\n  {wg_vis.format(vis='Visible')})"

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyKolliPins"}, "code": apply_khl_dsl})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyAnamalaiPins"}, "code": apply_anm_dsl})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyWGPins"}, "code": apply_wg_dsl})

update_fn_dsl = """
(fn UpdatePlayerMarker ()
  (CallFunction|RefreshPlayerLocation)
  (bind _lvl (Game|GetCurrentLevelName true))
  (bind _isTest (Utilities|String|EqualExactly(String) _lvl "L_TN_TestRegion_Nilgiris"))
  (bind _isAnm (Utilities|String|EqualExactly(String) _lvl "L_TN_Anamalai"))
  (bind _isKhl (Utilities|String|EqualExactly(String) _lvl "L_TN_KolliHills"))
  (bind _halfExt (select _isKhl 403200.0 (select _isAnm 403200.0 (select _isTest 403200.0 1008000.0))))
  (bind _loc (Variables|Default|GetCachedPlayerLoc))
  (bind _span (* 2.0 _halfExt))
  (bind _nx (Math|Float|Clamp(Float) (/ (+ (.x _loc) _halfExt) _span) 0.0 1.0))
  (bind _ny (Math|Float|Clamp(Float) (/ (+ (.y _loc) _halfExt) _span) 0.0 1.0))
  (bind _ax (Math|Float|Clamp(Float) (- (+ 0.0954 (* 0.3514 _nx)) 0.018) 0.095 0.440))
  (bind _ay (Math|Float|Clamp(Float) (- (+ 0.1960 (* 0.6417 _ny)) 0.022) 0.196 0.830))
  (Layout|CanvasSlot|SetAnchors
    :self (Slot|SlotasCanvasSlot :Widget (Variables|WBP_WorldMap|GetPIN_PlayerMarker))
    :InAnchors (Utilities|Struct|MakeAnchors
      :Minimum (Math|Vector2D|MakeVector2D _ax _ay)
      :Maximum (Math|Vector2D|MakeVector2D (+ _ax 0.145) (+ _ay 0.028))))
  (bind _xm (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.x _loc) 100.0))))
  (bind _ym (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.y _loc) 100.0))))
  (bind _zm (Utilities|String|ToString(Integer) (Math|Float|Round (/ (.z _loc) 100.0))))
  (bind _reg (select _isKhl "TN_KOLLI_HILLS (8.06 km REAL DEM)" (select _isAnm "TN_ANAMALAI (8.06 km REAL DEM)" (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)"))))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8))
  (if _isKhl
    (CallFunction|ApplyKolliPins)
    (if _isAnm
      (CallFunction|ApplyAnamalaiPins)
      (CallFunction|ApplyWGPins))))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:UpdatePlayerMarker"}, "code": update_fn_dsl})

# Explicitly fix nested Branch then/else exec wiring in UpdatePlayerMarker & Z-order PlayerMarker >= 6
fix_pins_res = wrpc("""
import unreal
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
pm = unreal.find_object(wt, 'PIN_PlayerMarker')
if pm and pm.slot and pm.slot.get_z_order() < 6:
    pm.modify()
    pm.slot.set_z_order(6)

ufn = bel.find_graph(wbp, unreal.Name('UpdatePlayerMarker'))
uge = bge.get_graph_editor(ufn)
branches = []
khl_call = anm_call = wg_call = set_txt = None
for n in uge.list_all_nodes():
    cname = n.get_class().get_name()
    title = str(bel.get_node_title(n))
    if cname == 'K2Node_IfThenElse':
        branches.append(n)
    elif 'ApplyKolliPins' in title:
        khl_call = n
    elif 'ApplyAnamalaiPins' in title:
        anm_call = n
    elif 'ApplyWGPins' in title:
        wg_call = n
    elif 'Set Text' in title or 'SetText' in title:
        set_txt = n


def _pin(node, pname):
    for p in bel.list_all_pins(node):
        if str(p.get_pin_name()).lower() == pname.lower():
            return p
    return None


# Outer branch has Condition connected to _isKhl (equal to L_TN_KolliHills); inner branch to _isAnm (equal to L_TN_Anamalai)
outer_br = inner_br = None
for b in branches:
    c_pin = _pin(b, 'Condition')
    cond_val = ''
    if c_pin:
        for lp in c_pin.list_connected_pins():
            eq_n = lp.get_owning_node()
            b_pin = _pin(eq_n, 'B') if eq_n else None
            if b_pin:
                cond_val = str(b_pin.get_pin_value())
    if 'KolliHills' in cond_val:
        outer_br = b
    elif 'Anamalai' in cond_val:
        inner_br = b

if (outer_br is None or inner_br is None) and len(branches) >= 2:
    branches.sort(key=lambda x: bel.get_node_pos(x).y)
    outer_br = outer_br or branches[0]
    inner_br = inner_br or (branches[1] if branches[0] == outer_br else branches[0])
elif outer_br is None and len(branches) == 1:
    outer_br = branches[0]

ok = {}
if set_txt and outer_br:
    pt = _pin(set_txt, 'then'); pe = _pin(outer_br, 'execute')
    if pt and pe:
        pt.break_pin_links(); pe.break_pin_links()
        ok['txt_outer'] = pt.try_create_connection(pe)

if outer_br and khl_call:
    pt = _pin(outer_br, 'then'); pk = _pin(khl_call, 'execute'); pkt = _pin(khl_call, 'then')
    if pkt: pkt.break_pin_links()
    if pt and pk:
        pt.break_pin_links(); pk.break_pin_links()
        ok['outer_then_khl'] = pt.try_create_connection(pk)

if outer_br and inner_br and anm_call and wg_call:
    pe = _pin(outer_br, 'else'); pi = _pin(inner_br, 'execute')
    if pe and pi:
        pe.break_pin_links(); pi.break_pin_links()
        ok['outer_else_inner'] = pe.try_create_connection(pi)
    it = _pin(inner_br, 'then'); pa = _pin(anm_call, 'execute'); pat = _pin(anm_call, 'then')
    ie = _pin(inner_br, 'else'); pw = _pin(wg_call, 'execute'); pwt = _pin(wg_call, 'then')
    for p in (pat, pwt, it, pa, ie, pw):
        if p: p.break_pin_links()
    ok['inner_then_anm'] = it.try_create_connection(pa)
    ok['inner_else_wg'] = ie.try_create_connection(pw)

result = {'branches': len(branches), 'ok': ok}
""")
print("  Branch exec wiring fix:", fix_pins_res, flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
mcp(BP, "compile_blueprint", {"blueprint": WBP_REF})

chk = wrpc("""
import unreal
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
tot_errs = tot_warns = 0
for g in (getattr(wbp, 'ubergraph_pages', []) or []) + (getattr(wbp, 'function_graphs', []) or []):
    ge = bge.get_graph_editor(g)
    tot_errs += len(list(ge.list_nodes_with_errors()))
    tot_warns += len(list(ge.list_nodes_with_warnings()))
saved = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
result = {'tot_errs': tot_errs, 'tot_warns': tot_warns, 'saved': saved}
""")
print("  WBP_WorldMap final compile & save:", chk, flush=True)
