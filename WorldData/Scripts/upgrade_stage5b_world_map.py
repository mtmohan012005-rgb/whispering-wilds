"""Stage 5B World Map & Region Registry Integration (DA_Region_Anamalai, DA_WorldRegionRegistry, WBP_WorldMap)."""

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
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "stage5b_map", "version": "1.0"}}})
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
    for _r in range(8):
        try:
            os.replace(tmp, CMD_PATH)
            break
        except PermissionError:
            time.sleep(0.15)
    else:
        os.replace(tmp, CMD_PATH)
    deadline = time.time() + timeout_sec
    last_bump = time.time()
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
        if time.time() - last_bump > 12.0 and os.path.exists(CMD_PATH):
            try:
                os.utime(CMD_PATH, None)
            except Exception:
                pass
            last_bump = time.time()
    raise TimeoutError("Timed out waiting for WWRPC")


WBP = "/Game/TheWhisperingWilds/UI/WBP_WorldMap.WBP_WorldMap"
WBP_REF = {"refPath": WBP}
UMG = "UMGToolSet.UMGToolSet"
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"

# =========================================================================
# 1. REGISTER ANAMALAI IN DA_Region_Anamalai & DA_WorldRegionRegistry
# =========================================================================
print("[1/4] Updating DA_Region_Anamalai & verifying DA_WorldRegionRegistry...", flush=True)
reg_res = wrpc("""
import unreal
da = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_Region_Anamalai')
reg = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry')
da.modify()
da.set_editor_property('ImplementationStatus', 'Implemented (L_TN_Anamalai)')
da.set_editor_property('WorldLevelPath', '/Game/TheWhisperingWilds/Maps/L_TN_Anamalai')
da.set_editor_property('StreamingDataLayer', 'DL_ANM_ValparaiRainforest')
da.set_editor_property('LandscapeMaterialPath', '/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_TN_Anamalai_Landscape')
da.set_editor_property('AmbientAudioCuePath', '/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_RainforestChorus')
da.set_editor_property('MacroMapNormX', 0.180)
da.set_editor_property('MacroMapNormY', 0.587)

csv_val = str(reg.get_editor_property('RegionIdsCsv')) if reg else ''
if reg and 'TN_ANAMALAI' not in csv_val:
    reg.modify()
    reg.set_editor_property('RegionIdsCsv', (csv_val + ',TN_ANAMALAI').strip(','))

# Only import T_ANM_WorldMap_Atlas if missing (already saved in Content)
anm_tex_path = '/Game/TheWhisperingWilds/UI/T_ANM_WorldMap_Atlas'
anm_tex = unreal.load_asset(anm_tex_path)
if not anm_tex:
    task = unreal.AssetImportTask()
    task.filename = r'D:/TheWhisperingWilds/WorldData/Derived/T_ANM_WorldMap_Atlas.png'
    task.destination_path = '/Game/TheWhisperingWilds/UI'
    task.destination_name = 'T_ANM_WorldMap_Atlas'
    task.automated = True
    task.replace_existing = True
    task.save = False
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    anm_tex = unreal.load_asset(anm_tex_path)
    if anm_tex:
        anm_tex.modify()
        anm_tex.set_editor_property('compression_settings', unreal.TextureCompressionSettings.TC_EDITOR_ICON)
        anm_tex.set_editor_property('lod_group', unreal.TextureGroup.TEXTUREGROUP_UI)
        anm_tex.set_editor_property('mip_gen_settings', unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
        anm_tex.set_editor_property('srgb', True)

saved = unreal.EditorLoadingAndSavingUtils.save_packages([p for p in (da.get_outermost(), reg.get_outermost() if reg else None, anm_tex.get_outermost() if anm_tex else None) if p], False)
result = {
    'anm_status': da.get_editor_property('ImplementationStatus'),
    'anm_level': da.get_editor_property('WorldLevelPath'),
    'anm_dl': da.get_editor_property('StreamingDataLayer'),
    'anm_mat': da.get_editor_property('LandscapeMaterialPath'),
    'anm_aud': da.get_editor_property('AmbientAudioCuePath'),
    'anm_atlas': bool(anm_tex),
    'norm_xy': (round(float(da.get_editor_property('MacroMapNormX')), 3), round(float(da.get_editor_property('MacroMapNormY')), 3)),
    'registry_csv': str(reg.get_editor_property('RegionIdsCsv')) if reg else None,
    'saved': saved,
}
""")
print("  Region registry:", reg_res, flush=True)

# =========================================================================
# 2. ADD ANAMALAI ATLAS + PINS TO WBP_WorldMap & MARK PINS AS VARIABLES
# =========================================================================
print("[2/4] Updating WBP_WorldMap widgets via UMGToolSet...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing_by_name = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing_by_name["RootCanvas"]["widget"]

if "IMG_AnamalaiAtlas" not in existing_by_name:
    mcp(UMG, "AddWidget", {
        "widgetBlueprint": WBP_REF,
        "widgetClass": {"refPath": "/Script/UMG.Image"},
        "widgetDisplayName": "IMG_AnamalaiAtlas",
        "parentWidget": root_ref,
    })
    print("  Added IMG_AnamalaiAtlas", flush=True)

anm_pin_names = [
    "PIN_ANM_Sholayar",
    "PIN_ANM_Waterfall",
    "PIN_ANM_ValparaiStation",
    "PIN_ANM_TopslipCamp",
    "PIN_ANM_GrassHills",
    "PIN_ANM_Kadamparai",
]
for pname in anm_pin_names:
    if pname not in existing_by_name:
        mcp(UMG, "AddWidget", {
            "widgetBlueprint": WBP_REF,
            "widgetClass": {"refPath": "/Script/UMG.TextBlock"},
            "widgetDisplayName": pname,
            "parentWidget": root_ref,
        })
        print(f"  Added {pname}", flush=True)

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
for vname in ["IMG_AnamalaiAtlas", "PIN_PlayerMarker", "TXT_RegionStatus"] + anm_pin_names + wg_left_pins:
    if vname in by_name2 and not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {
            "widgetBlueprint": WBP_REF,
            "widget": by_name2[vname]["widget"],
            "bIsVariable": True,
        })

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
time.sleep(0.8)

# =========================================================================
# 3. STYLE HEADERS, ANAMALAI ATLAS, PINS & INSET MARKER VIA WWRPC
# =========================================================================
print("[3/4] Styling Anamalai pins, headers, legend & Tamil/English labels...", flush=True)
res_style = wrpc("""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
anm_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_ANM_WorldMap_Atlas')
roboto = unreal.load_asset('/Engine/EngineFonts/Roboto')
tamil_font = unreal.load_asset('/Game/TheWhisperingWilds/UI/Font_Tamil')

# Match IMG_AnamalaiAtlas cleanly to Map_Frame bounds at ZOrder=1 (on top of Map_Frame, below pins at Z=5)
mf = unreal.find_object(wt, 'Map_Frame')
ia = unreal.find_object(wt, 'IMG_AnamalaiAtlas')
if mf and ia and anm_tex:
    ia.modify()
    br = ia.get_editor_property('brush')
    br.set_editor_property('resource_object', anm_tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ia.set_editor_property('brush', br)
    if mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot) and ia.slot and isinstance(ia.slot, unreal.CanvasPanelSlot):
        ia.slot.set_anchors(mf.slot.get_anchors())
        ia.slot.set_offsets(mf.slot.get_offsets())
        ia.slot.set_alignment(mf.slot.get_alignment())
        ia.slot.set_z_order(1)
    ia.set_visibility(unreal.SlateVisibility.COLLAPSED)

def style_text(name, text, a_min, a_max, rgba, size, font_obj=None, auto_wrap=False, z=5):
    tb = unreal.find_object(wt, name)
    if not tb:
        return False
    tb.modify()
    tb.set_text(unreal.Text(text))
    tb.set_color_and_opacity(unreal.SlateColor(specified_color=unreal.LinearColor(*rgba)))
    tb.set_shadow_offset(unreal.Vector2D(1.5, 1.5))
    tb.set_shadow_color_and_opacity(unreal.LinearColor(0.0, 0.0, 0.0, 0.94))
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

C_WHITE   = (0.95, 0.96, 0.92, 1.0)
C_GOLD    = (1.00, 0.85, 0.30, 1.0)
C_TAMIL   = (0.92, 0.88, 0.62, 1.0)
C_WATER   = (0.45, 0.88, 1.00, 1.0)
C_WILD    = (0.58, 0.96, 0.64, 1.0)
C_FICT    = (1.00, 0.82, 0.45, 1.0)
C_MISSION = (1.00, 0.56, 0.24, 1.0)

ok = {}
ok['HDR'] = style_text('TXT_MapHeader', 'TAMIL NADU - WESTERN GHATS & ANAMALAI ATLAS (STAGE 5B)', (0.08, 0.065), (0.68, 0.11), C_GOLD, 18.0, roboto)
ok['HDR_TA'] = style_text('TXT_MapHeaderTA', 'தமிழ்நாடு - மேற்குத் தொடர்ச்சி மற்றும் ஆனைமலை மண்டல வரைபடம்', (0.08, 0.108), (0.68, 0.155), C_TAMIL, 14.0, tamil_font)

legend = (
    'TAMIL NADU WORLD KEY (STAGE 5A / 5B)\\n'
    '--------------------------------------\\n'
    '[PLAYABLE] Western Ghats (20.16km DEM)\\n'
    '[PLAYABLE] Anamalai & Valparai (8.06km)\\n'
    '[PLY] Player Position (Live Tracking)\\n'
    '[L] Anamalai (REAL): Upper Sholayar,\\n'
    '    Grass Hills Crest (1650m), Gorge Falls\\n'
    '[FICTIONAL] Valparai Timber Station,\\n'
    '    Topslip Camp, Kadamparai Hamlet\\n'
    '[W] Habitats: Elephant, Gaur, Sambar,\\n'
    '    Lion-tailed Macaque, Tahr, Hornbill\\n'
    '[L] Western Ghats: Pykara, Doddabetta,\\n'
    '    Coonoor Falls, Avalanche Hamlet\\n'
    '=== Ghat Highways  --- Forest Trails'
)
ok['LEGEND'] = style_text('TXT_MapLegend', legend, (0.695, 0.165), (0.945, 0.685), C_WHITE, 11.0, roboto, auto_wrap=True)

# Right TN Inset highlights BOTH playable regions cleanly
ok['WG_INSET']  = style_text('PIN_Nilgiris',      '[*] WESTERN GHATS (PLAYABLE)', (0.464, 0.376), (0.635, 0.402), C_GOLD, 9.5, roboto)
ok['ANM_INSET'] = style_text('PIN_InsetAnamalai', '[*] ANAMALAI 10.33N (PLAYABLE)', (0.466, 0.524), (0.638, 0.550), (0.36, 1.0, 0.56, 1.0), 9.5, roboto)

# Left DEM Anamalai Pins (visible dynamically only when in L_TN_Anamalai, aligned cleanly to T_ANM_WorldMap_Atlas!)
ok['ANM_W']  = style_text('PIN_ANM_Waterfall',       '[L] Sholayar Gorge Cascade (REAL rim)',    (0.115, 0.275), (0.310, 0.302), C_WATER,   10.0, roboto)
ok['ANM_S']  = style_text('PIN_ANM_Sholayar',        '[L] Upper Sholayar Reservoir (REAL)',      (0.110, 0.415), (0.305, 0.442), C_WATER,   10.0, roboto)
ok['ANM_T']  = style_text('PIN_ANM_TopslipCamp',     '[W] Topslip Camp & Deciduous [FICTIONAL]', (0.295, 0.360), (0.455, 0.388), C_WILD,    10.0, roboto)
ok['ANM_V']  = style_text('PIN_ANM_ValparaiStation', '[L] Valparai Timber Station [FICTIONAL]',  (0.245, 0.515), (0.445, 0.542), C_FICT,    10.0, roboto)
ok['ANM_K']  = style_text('PIN_ANM_Kadamparai',      '[!] Kadamparai & Elephant Corridor',       (0.145, 0.675), (0.345, 0.702), C_MISSION, 10.0, roboto)
ok['ANM_GH'] = style_text('PIN_ANM_GrassHills',      '^ Grass Hills 1650m (REAL DEM)',           (0.320, 0.745), (0.455, 0.772), C_GOLD,    10.0, roboto)

btn_ft = unreal.find_object(wt, 'BTN_FastTravelLocked')
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)

# Default initial collapsed state for ANM pins (so editor preview / WG stays tidy until UpdatePlayerMarker ticks)
for pname in ('PIN_ANM_Waterfall', 'PIN_ANM_Sholayar', 'PIN_ANM_TopslipCamp', 'PIN_ANM_ValparaiStation', 'PIN_ANM_Kadamparai', 'PIN_ANM_GrassHills'):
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
# 4. UPDATE UpdatePlayerMarker GRAPH FOR L_TN_Anamalai + LIVE PIN SWITCHING
# =========================================================================
print("[4/4] Rewriting ApplyAnamalaiPins, ApplyWGPins & UpdatePlayerMarker Blueprint DSL...", flush=True)
wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("ApplyAnamalaiPins", "ApplyWGPins"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})

apply_anm_dsl = """
(fn ApplyAnamalaiPins ()
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetIMG_AnamalaiAtlas) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Waterfall) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Sholayar) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_TopslipCamp) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_ValparaiStation) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Kadamparai) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_GrassHills) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_LandmarkLake) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_MudumalaiShola) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_Doddabetta) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_LandmarkOutpost) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_CoonoorTea) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_AvalancheHamlet) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_MissionMarker) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_KallarWaterfall) :InVisibility "Collapsed"))
""".strip()

apply_wg_dsl = """
(fn ApplyWGPins ()
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetIMG_AnamalaiAtlas) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Waterfall) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Sholayar) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_TopslipCamp) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_ValparaiStation) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_Kadamparai) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_ANM_GrassHills) :InVisibility "Collapsed")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_LandmarkLake) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_MudumalaiShola) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_Doddabetta) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_LandmarkOutpost) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_CoonoorTea) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_AvalancheHamlet) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_MissionMarker) :InVisibility "Visible")
  (Widget|SetVisibility :self (Variables|WBP_WorldMap|GetPIN_KallarWaterfall) :InVisibility "Visible"))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyAnamalaiPins"}, "code": apply_anm_dsl})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyWGPins"}, "code": apply_wg_dsl})

update_fn_dsl = """
(fn UpdatePlayerMarker ()
  (CallFunction|RefreshPlayerLocation)
  (bind _lvl (Game|GetCurrentLevelName true))
  (bind _isTest (Utilities|String|EqualExactly(String) _lvl "L_TN_TestRegion_Nilgiris"))
  (bind _isAnm (Utilities|String|EqualExactly(String) _lvl "L_TN_Anamalai"))
  (bind _halfExt (select _isAnm 403200.0 (select _isTest 403200.0 1008000.0)))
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
  (bind _reg (select _isAnm "TN_ANAMALAI (8.06 km REAL DEM)" (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)")))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8))
  (if _isAnm
    (CallFunction|ApplyAnamalaiPins)
    (CallFunction|ApplyWGPins)))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:UpdatePlayerMarker"}, "code": update_fn_dsl})

# Fix write_graph_dsl Branch -> ApplyAnamalaiPins / ApplyWGPins exec pins explicitly (Then vs Else) & Z-order PlayerMarker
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
br = anm_call = wg_call = None
for n in uge.list_all_nodes():
    cname = n.get_class().get_name()
    title = str(bel.get_node_title(n))
    if cname == 'K2Node_IfThenElse':
        br = n
    elif 'ApplyAnamalaiPins' in title:
        anm_call = n
    elif 'ApplyWGPins' in title:
        wg_call = n

def _pin(node, pname):
    for p in bel.list_all_pins(node):
        if str(p.get_pin_name()).lower() == pname.lower():
            return p
    return None

p_then = _pin(br, 'then')
p_else = _pin(br, 'else')
p_anm_ex = _pin(anm_call, 'execute')
p_anm_th = _pin(anm_call, 'then')
p_wg_ex = _pin(wg_call, 'execute')
for p in (p_then, p_else, p_anm_ex, p_anm_th, p_wg_ex):
    if p:
        p.break_pin_links()
ok_t = p_then.try_create_connection(p_anm_ex) if (p_then and p_anm_ex) else False
ok_e = p_else.try_create_connection(p_wg_ex) if (p_else and p_wg_ex) else False
result = {'ok_t': ok_t, 'ok_e': ok_e}
""")
print("  Branch exec wiring fix:", fix_pins_res, flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
mcp(BP, "compile_blueprint", {"blueprint": WBP_REF})

chk = wrpc("""
import unreal
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
ufn = bel.find_graph(wbp, unreal.Name('UpdatePlayerMarker'))
uge = bge.get_graph_editor(ufn)
errs = [str(e) for e in uge.list_nodes_with_errors()] if uge else []
warns = [str(w) for w in uge.list_nodes_with_warnings()] if uge else []
saved = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
result = {'errs': errs, 'warns': warns, 'saved': saved}
""")
print("  WBP_WorldMap compile & save:", chk, flush=True)
