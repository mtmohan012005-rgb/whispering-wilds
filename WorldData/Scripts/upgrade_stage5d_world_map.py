"""Stage 5D World Map & Region Registry Integration (DA_Region_Pachaimalai, DA_WorldRegionRegistry, WBP_WorldMap)."""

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
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "stage5d_map", "version": "1.0"}}})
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
        f.flush()
        os.fsync(f.fileno())
    if os.path.exists(CMD_PATH):
        os.remove(CMD_PATH)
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
# 1. CREATE / REGISTER DA_Region_Pachaimalai & UPDATE DA_WorldRegionRegistry
# =========================================================================
print("[1/4] Registering DA_Region_Pachaimalai & DA_WorldRegionRegistry...", flush=True)
reg_res = wrpc("""
import unreal
eal = unreal.EditorAssetLibrary
pcm_da_path = '/Game/TheWhisperingWilds/World/Data/DA_Region_Pachaimalai'
khl_da_path = '/Game/TheWhisperingWilds/World/Data/DA_Region_KolliHills'
if not eal.does_asset_exist(pcm_da_path):
    eal.duplicate_asset(khl_da_path, pcm_da_path)
da = unreal.load_asset(pcm_da_path)
reg = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry')

da.modify()
da.set_editor_property('RegionId', 'TN_PACHAIMALAI')
da.set_editor_property('DisplayName', 'Pachaimalai Hills & Eastern Ghats')
da.set_editor_property('DisplayNameTa', 'பச்சைமலை மற்றும் கிழக்குத் தொடர்ச்சி மலைகள்')
da.set_editor_property('TruthClassification', 'REAL')
da.set_editor_property('TerrainProfile', 'Granitic gneiss uplands of Salem, Tiruchirappalli & Perambalur districts dividing Cauvery and Palar basins')
da.set_editor_property('LandscapeMaterialPath', '/Game/TheWhisperingWilds/World/Pachaimalai/Materials/MI_TN_Pachaimalai_Landscape')
da.set_editor_property('VegetationProfile', 'SalMoistForest,DryDeciduous,GreenScrub,TapiocaJackfruitOrchards,HillGrassland')
da.set_editor_property('ClimateSummary', 'Subtropical uplands receiving primary rainfall during Northeast Monsoon (Oct-Dec)')
da.set_editor_property('WeatherStatesCsv', 'Clear,Cloudy,LightRain,HeavyRain,Thunderstorm,MountainFog,Windy')
da.set_editor_property('WildlifeSpeciesCsv', 'Indian gaur,Spotted deer,Sambar deer,Wild boar,Bonnet macaque,Slender loris,Yellow-throated bulbul')
da.set_editor_property('AmbientAudioCuePath', '/Game/TheWhisperingWilds/World/Pachaimalai/Audio/Amb_PCM_PachaiForestChorus')
da.set_editor_property('MissionHooksCsv', 'Cauvery-Palar Watershed Survey,NE Gorge Monsoon Cascade')
da.set_editor_property('LandmarksCsv', 'Top Sengattupatti (REAL ref),NE Gorge Escarpment,Pachai Peak 1067m')
da.set_editor_property('ImplementationStatus', 'Implemented (L_TN_Pachaimalai)')
da.set_editor_property('ReferenceLat', 11.3200)
da.set_editor_property('ReferenceLon', 78.6000)
da.set_editor_property('ExtentKm', 8.064)
da.set_editor_property('ElevationMinM', 225.23)
da.set_editor_property('ElevationMaxM', 1066.91)
da.set_editor_property('bHasRealCoords', True)
da.set_editor_property('SourceDemTile', 'N11_00_E078_00 (Copernicus GLO-30)')
da.set_editor_property('StreamingDataLayer', 'DL_PCM_PachaiyoorPlateau')
da.set_editor_property('WorldLevelPath', '/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai')
da.set_editor_property('ConnectedRegionsCsv', 'TN_KOLLI_HILLS,TN_DELTA,TN_COONOOR_GHAT')
da.set_editor_property('MacroMapNormX', 0.518)
da.set_editor_property('MacroMapNormY', 0.338)

csv_val = str(reg.get_editor_property('RegionIdsCsv')) if reg else ''
if reg and 'TN_PACHAIMALAI' not in csv_val:
    reg.modify()
    if 'TN_KOLLI_HILLS' in csv_val:
        new_csv = csv_val.replace('TN_KOLLI_HILLS', 'TN_KOLLI_HILLS,TN_PACHAIMALAI', 1)
    else:
        new_csv = (csv_val + ',TN_PACHAIMALAI').strip(',')
    reg.set_editor_property('RegionIdsCsv', new_csv)

pcm_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_PCM_WorldMap_Atlas')
saved = unreal.EditorLoadingAndSavingUtils.save_packages([p for p in (da.get_outermost(), reg.get_outermost() if reg else None) if p], False)
result = {
    'pcm_status': da.get_editor_property('ImplementationStatus'),
    'pcm_level': da.get_editor_property('WorldLevelPath'),
    'pcm_atlas': bool(pcm_tex),
    'registry_csv': str(reg.get_editor_property('RegionIdsCsv')) if reg else None,
    'saved': saved,
}
""")
print("  Region registry:", reg_res, flush=True)

# =========================================================================
# 2. ADD PACHAIMALAI ATLAS + PINS TO WBP_WorldMap & MARK PINS AS VARIABLES
# =========================================================================
print("[2/4] Updating WBP_WorldMap widgets via UMGToolSet...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing_by_name = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing_by_name["RootCanvas"]["widget"]

if "IMG_PachaimalaiAtlas" not in existing_by_name:
    mcp(UMG, "AddWidget", {
        "widgetBlueprint": WBP_REF,
        "widgetClass": {"refPath": "/Script/UMG.Image"},
        "widgetDisplayName": "IMG_PachaimalaiAtlas",
        "parentWidget": root_ref,
    })

pcm_pin_names = [
    "PIN_PCM_PachaiPeak",
    "PIN_PCM_KoraiyarFalls",
    "PIN_PCM_CheckDam",
    "PIN_PCM_Pachaiyoor",
    "PIN_PCM_TuraiyurGate",
    "PIN_PCM_Kombaiyoor",
]
for pname in pcm_pin_names + ["PIN_InsetPachaimalai"]:
    if pname not in existing_by_name:
        mcp(UMG, "AddWidget", {
            "widgetBlueprint": WBP_REF,
            "widgetClass": {"refPath": "/Script/UMG.TextBlock"},
            "widgetDisplayName": pname,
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
for vname in ["IMG_PachaimalaiAtlas", "IMG_KolliAtlas", "IMG_AnamalaiAtlas", "PIN_PlayerMarker", "TXT_RegionStatus"] + pcm_pin_names + khl_pin_names + anm_pin_names + wg_left_pins:
    if vname in by_name2 and not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {
            "widgetBlueprint": WBP_REF,
            "widget": by_name2[vname]["widget"],
            "bIsVariable": True,
        })

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
time.sleep(0.8)

# =========================================================================
# 3. STYLE HEADERS, PACHAIMALAI ATLAS, PINS & TAMIL/ENGLISH LABELS VIA WWRPC
# =========================================================================
print("[3/4] Styling Pachaimalai pins, headers & legend...", flush=True)
res_style = wrpc("""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
pcm_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_PCM_WorldMap_Atlas')
roboto = unreal.load_asset('/Engine/EngineFonts/Roboto')
tamil_font = unreal.load_asset('/Game/TheWhisperingWilds/UI/Font_Tamil')

mf = unreal.find_object(wt, 'Map_Frame')
ip = unreal.find_object(wt, 'IMG_PachaimalaiAtlas')
if mf and ip and pcm_tex:
    ip.modify()
    br = ip.get_editor_property('brush')
    br.set_editor_property('resource_object', pcm_tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ip.set_editor_property('brush', br)
    if mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot) and ip.slot and isinstance(ip.slot, unreal.CanvasPanelSlot):
        ip.slot.set_anchors(mf.slot.get_anchors())
        ip.slot.set_offsets(mf.slot.get_offsets())
        ip.slot.set_alignment(mf.slot.get_alignment())
        ip.slot.set_z_order(1)
    ip.set_visibility(unreal.SlateVisibility.COLLAPSED)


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
C_MINT   = (0.42, 1.00, 0.66, 1.0)
C_TAMIL  = (0.92, 0.88, 0.62, 1.0)
C_WATER  = (0.45, 0.88, 1.00, 1.0)
C_WILD   = (0.58, 0.96, 0.64, 1.0)
C_FICT   = (1.00, 0.82, 0.45, 1.0)

ok = {}
ok['HDR'] = style_text('TXT_MapHeader', 'TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5D)', (0.08, 0.065), (0.68, 0.11), C_GOLD, 18.0, roboto)
ok['HDR_TA'] = style_text('TXT_MapHeaderTA', 'தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை (பச்சைமலை)', (0.08, 0.108), (0.68, 0.155), C_TAMIL, 13.0, tamil_font)

legend = (
    'TAMIL NADU WORLD KEY (STAGE 5A - 5D)\\n'
    '-----------------------------------------\\n'
    '[PLAYABLE] Western Ghats (20.16km DEM)\\n'
    '[PLAYABLE] Anamalai & Valparai (8.06km)\\n'
    '[PLAYABLE] Kolli Hills & E.Ghats (8.06km)\\n'
    '[PLAYABLE] Pachaimalai Hills (8.06km)\\n'
    '[PLY] Player Position (Live Tracking)\\n'
    '[L] Pachaimalai (REAL): Top Sengattupatti ref,\\n'
    '    NW Summit (1067m), NE Gorge Escarpment\\n'
    '[FICTIONAL] Pachaiyoor, Kombaiyoor,\\n'
    '    Eco-Outpost, Check-Dam, Waterfall falls\\n'
    '[W] Gaur, Chital, Sambar, Slender Loris,\\n'
    '    Bonnet Macaque, Yellow-throated Bulbul'
)
ok['LEGEND'] = style_text('TXT_MapLegend', legend, (0.695, 0.165), (0.945, 0.700), C_WHITE, 10.0, roboto, auto_wrap=True)

# Right Tamil Nadu State Inset highlights ALL FOUR playable regions with zero label collisions
ok['WG_INSET']  = style_text('PIN_Nilgiris',         '[*] W. GHATS (PLAYABLE)',     (0.456, 0.376), (0.558, 0.402), C_GOLD, 8.8, roboto)
ok['ANM_INSET'] = style_text('PIN_InsetAnamalai',    '[*] ANAMALAI (10.33N)',       (0.464, 0.524), (0.630, 0.550), (0.36, 1.0, 0.56, 1.0), 8.8, roboto)
ok['KHL_INSET'] = style_text('PIN_InsetKolli',       '[*] KOLLI HILLS (11.25N)',    (0.564, 0.398), (0.692, 0.422), C_AMBER, 8.8, roboto)
ok['PCM_INSET'] = style_text('PIN_InsetPachaimalai', '[*] PACHAIMALAI (11.32N)',    (0.564, 0.346), (0.694, 0.372), C_MINT, 8.8, roboto)

# Left DEM Pachaimalai Pins (visible dynamically only when in L_TN_Pachaimalai)
ok['PCM_PK'] = style_text('PIN_PCM_PachaiPeak',    '^ Pachai Peak 1067m (REAL DEM)',         (0.105, 0.212), (0.320, 0.240), C_GOLD,  10.0, roboto)
ok['PCM_KF'] = style_text('PIN_PCM_KoraiyarFalls', '[L] NE Gorge Cascade (REAL scarp)',      (0.260, 0.345), (0.455, 0.373), C_WATER, 10.0, roboto)
ok['PCM_CD'] = style_text('PIN_PCM_CheckDam',      '[W] Swetha Check-Dam [FICTIONAL]',       (0.285, 0.415), (0.460, 0.442), C_WATER, 10.0, roboto)
ok['PCM_PV'] = style_text('PIN_PCM_Pachaiyoor',    '[S] Pachaiyoor Village [FICTIONAL]',     (0.140, 0.525), (0.355, 0.553), C_FICT,  10.0, roboto)
ok['PCM_TG'] = style_text('PIN_PCM_TuraiyurGate',  '[E] Turaiyur Ghat Gate [FICTIONAL]',     (0.098, 0.695), (0.295, 0.722), C_FICT,  10.0, roboto)
ok['PCM_KB'] = style_text('PIN_PCM_Kombaiyoor',    '[F] Kombaiyoor Tapioca [FICTIONAL]',     (0.250, 0.745), (0.452, 0.772), C_WILD,  10.0, roboto)

btn_ft = unreal.find_object(wt, 'BTN_FastTravelLocked')
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)

for pname in ('PIN_PCM_PachaiPeak', 'PIN_PCM_KoraiyarFalls', 'PIN_PCM_CheckDam', 'PIN_PCM_Pachaiyoor', 'PIN_PCM_TuraiyurGate', 'PIN_PCM_Kombaiyoor'):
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
# 4. ADD ApplyPachaimalaiPins + REBUILD UpdatePlayerMarker FOR 4 PLAYABLE REGIONS
# =========================================================================
print("[4/4] Rewriting Apply*Pins & UpdatePlayerMarker for Stage 5D...", flush=True)
wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("ApplyPachaimalaiPins", "ApplyKolliPins", "ApplyAnamalaiPins", "ApplyWGPins"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})

pcm_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_PachaimalaiAtlas"] + pcm_pin_names])
khl_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_KolliAtlas"] + khl_pin_names])
anm_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_AnamalaiAtlas"] + anm_pin_names])
wg_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in wg_left_pins])

apply_pcm_dsl = f"(fn ApplyPachaimalaiPins ()\n  {pcm_vis.format(vis='Visible')}\n  {khl_vis.format(vis='Collapsed')}\n  {anm_vis.format(vis='Collapsed')}\n  {wg_vis.format(vis='Collapsed')})"
apply_khl_dsl = f"(fn ApplyKolliPins ()\n  {pcm_vis.format(vis='Collapsed')}\n  {khl_vis.format(vis='Visible')}\n  {anm_vis.format(vis='Collapsed')}\n  {wg_vis.format(vis='Collapsed')})"
apply_anm_dsl = f"(fn ApplyAnamalaiPins ()\n  {pcm_vis.format(vis='Collapsed')}\n  {khl_vis.format(vis='Collapsed')}\n  {anm_vis.format(vis='Visible')}\n  {wg_vis.format(vis='Collapsed')})"
apply_wg_dsl = f"(fn ApplyWGPins ()\n  {pcm_vis.format(vis='Collapsed')}\n  {khl_vis.format(vis='Collapsed')}\n  {anm_vis.format(vis='Collapsed')}\n  {wg_vis.format(vis='Visible')})"

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyPachaimalaiPins"}, "code": apply_pcm_dsl})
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
  (bind _isPcm (Utilities|String|EqualExactly(String) _lvl "L_TN_Pachaimalai"))
  (bind _halfExt (select _isPcm 403200.0 (select _isKhl 403200.0 (select _isAnm 403200.0 (select _isTest 403200.0 1008000.0)))))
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
  (bind _reg (select _isPcm "TN_PACHAIMALAI (8.06 km REAL DEM)" (select _isKhl "TN_KOLLI_HILLS (8.06 km REAL DEM)" (select _isAnm "TN_ANAMALAI (8.06 km REAL DEM)" (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)")))))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8))
  (if _isPcm
    (CallFunction|ApplyPachaimalaiPins)
    (if _isKhl
      (CallFunction|ApplyKolliPins)
      (if _isAnm
        (CallFunction|ApplyAnamalaiPins)
        (CallFunction|ApplyWGPins)))))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:UpdatePlayerMarker"}, "code": update_fn_dsl})

# Explicitly wire 3-level nested Branch then/else chain using Condition -> Equal -> B pin inspection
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
pcm_call = khl_call = anm_call = wg_call = set_txt = None
for n in uge.list_all_nodes():
    cname = n.get_class().get_name()
    title = str(bel.get_node_title(n))
    if cname == 'K2Node_IfThenElse':
        branches.append(n)
    elif 'ApplyPachaimalaiPins' in title:
        pcm_call = n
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


br_pcm = br_khl = br_anm = None
for b in branches:
    c_pin = _pin(b, 'Condition')
    cond_val = ''
    if c_pin:
        for lp in c_pin.list_connected_pins():
            eq_n = lp.get_owning_node()
            b_pin = _pin(eq_n, 'B') if eq_n else None
            if b_pin:
                cond_val = str(b_pin.get_pin_value())
    if 'Pachaimalai' in cond_val:
        br_pcm = b
    elif 'KolliHills' in cond_val:
        br_khl = b
    elif 'Anamalai' in cond_val:
        br_anm = b

ok = {}
if set_txt and br_pcm:
    pt = _pin(set_txt, 'then'); pe = _pin(br_pcm, 'execute')
    if pt and pe:
        pt.break_pin_links(); pe.break_pin_links()
        ok['txt_pcm'] = pt.try_create_connection(pe)

if br_pcm and pcm_call:
    pt = _pin(br_pcm, 'then'); px = _pin(pcm_call, 'execute'); pxt = _pin(pcm_call, 'then')
    if pxt: pxt.break_pin_links()
    if pt and px:
        pt.break_pin_links(); px.break_pin_links()
        ok['pcm_then_call'] = pt.try_create_connection(px)

if br_pcm and br_khl and khl_call:
    pe = _pin(br_pcm, 'else'); ki = _pin(br_khl, 'execute')
    if pe and ki:
        pe.break_pin_links(); ki.break_pin_links()
        ok['pcm_else_khl'] = pe.try_create_connection(ki)
    kt = _pin(br_khl, 'then'); kx = _pin(khl_call, 'execute'); kxt = _pin(khl_call, 'then')
    if kxt: kxt.break_pin_links()
    if kt and kx:
        kt.break_pin_links(); kx.break_pin_links()
        ok['khl_then_call'] = kt.try_create_connection(kx)

if br_khl and br_anm and anm_call and wg_call:
    ke = _pin(br_khl, 'else'); ai = _pin(br_anm, 'execute')
    if ke and ai:
        ke.break_pin_links(); ai.break_pin_links()
        ok['khl_else_anm'] = ke.try_create_connection(ai)
    at = _pin(br_anm, 'then'); ax = _pin(anm_call, 'execute'); axt = _pin(anm_call, 'then')
    ae = _pin(br_anm, 'else'); wx = _pin(wg_call, 'execute'); wxt = _pin(wg_call, 'then')
    for p in (axt, wxt, at, ax, ae, wx):
        if p: p.break_pin_links()
    ok['anm_then_call'] = at.try_create_connection(ax)
    ok['anm_else_wg'] = ae.try_create_connection(wx)

result = {'branches': len(branches), 'found': {'pcm': bool(br_pcm), 'khl': bool(br_khl), 'anm': bool(br_anm)}, 'ok': ok}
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
