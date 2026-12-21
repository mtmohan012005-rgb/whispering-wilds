"""Stage 5F Checkpoint 6: Import T_JVD_WorldMap_Atlas, register DA_Region_JavadiHills
in DA_WorldRegionRegistry, and upgrade WBP_WorldMap for all 6 playable Tamil Nadu regions.

Preserves all 5 prior regions, existing labels, player marker tracking, and keeps
BTN_FastTravelLocked disabled!
"""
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
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "stage5f_map", "version": "1.0"}}})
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
    for stale in (CMD_PATH, RES_PATH):
        if os.path.exists(stale):
            os.remove(stale)
    tmp = CMD_PATH + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump({"id": req_id, "code": code}, f)
        f.flush()
        os.fsync(f.fileno())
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
# 1. IMPORT T_JVD_WorldMap_Atlas + REGISTER DA_Region_JavadiHills
# =========================================================================
print("[1/4] Importing T_JVD_WorldMap_Atlas & registering DA_Region_JavadiHills...", flush=True)
reg_res = wrpc(r"""
import unreal
eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()

# Import T_JVD_WorldMap_Atlas (use local temp copy if present to minimize USB read hiccups)
src_png = r'D:\TheWhisperingWilds\WorldData\Derived\T_JVD_WorldMap_Atlas.png'
task = unreal.AssetImportTask()
task.filename = src_png
task.destination_path = '/Game/TheWhisperingWilds/UI'
task.destination_name = 'T_JVD_WorldMap_Atlas'
task.replace_existing = True
task.automated = True
task.save = False
at.import_asset_tasks([task])
jvd_tex = eal.load_asset('/Game/TheWhisperingWilds/UI/T_JVD_WorldMap_Atlas')
if not jvd_tex:
    raise RuntimeError('Failed importing T_JVD_WorldMap_Atlas')
jvd_tex.set_editor_property('compression_settings', unreal.TextureCompressionSettings.TC_EDITOR_ICON)
jvd_tex.set_editor_property('srgb', True)
jvd_tex.set_editor_property('mip_gen_settings', unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)

# Duplicate DA_Region_KalrayanHills -> DA_Region_JavadiHills
kal_path = '/Game/TheWhisperingWilds/World/Data/DA_Region_KalrayanHills'
jvd_path = '/Game/TheWhisperingWilds/World/Data/DA_Region_JavadiHills'
if not eal.does_asset_exist(jvd_path):
    if not eal.duplicate_asset(kal_path, jvd_path):
        raise RuntimeError('Failed duplicating DA_Region_KalrayanHills -> DA_Region_JavadiHills')
da = unreal.load_asset(jvd_path)
reg = unreal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry')
da.modify()
props = {
    'RegionId': 'TN_JAVADI',
    'DisplayName': 'Javadi Hills',
    'DisplayNameTa': 'ஜவ்வாது மலை',
    'TruthClassification': 'REAL',
    'TerrainProfile': 'Javadi (Jawadhu) Eastern Ghats plateau across Tiruvannamalai, Vellore & Tirupattur (208.23-1164.11 m, Copernicus GLO-30 DSM)',
    'LandscapeMaterialPath': '/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_TN_JavadiHills_Landscape',
    'VegetationProfile': 'Sandalwood,Bamboo,DryDeciduous,ScrubForest,HillGrassland,Riverbanks,Agriculture,RockyRidges',
    'ClimateSummary': 'Eastern Ghats tropical dry-deciduous hills; warm dry season and primary Northeast Monsoon rainfall (Oct-Dec)',
    'WeatherStatesCsv': 'Clear,Cloudy,LightRain,HeavyRain,Thunderstorm,MountainFog,Windy',
    'WildlifeSpeciesCsv': 'Spotted deer,Sambar deer,Wild boar,Indian grey mongoose,Bonnet macaque,Indian peafowl,Hill avifauna,Indian gaur (low density)',
    'AmbientAudioCuePath': '/Game/TheWhisperingWilds/World/JavadiHills/Audio/Amb_JVD_DryForestBirds',
    'NPCPopulationCsv': 'HillVillageCommunities[FICTIONAL],SanthaiVendors[FICTIONAL],MilletFarmers[FICTIONAL],ForestRangers[FICTIONAL]',
    'MissionHooksCsv': 'KavalurApproachSurvey[FICTIONAL],KomutteriBasinPatrol[FICTIONAL],CheyyarFarmSupply[FICTIONAL]',
    'LandmarksCsv': 'Jamunamarathur (REAL),Kavalur Observatory Surroundings (REAL),Alangayam (REAL),Komutteri Lake (REAL),Bheemanmadavu Falls (REAL),Cheyyaru River (REAL),Patrakadu Range (REAL),Beema Viewpoint [FICTIONAL],Cheyyar Farmstead [FICTIONAL],Kavalur Outpost [FICTIONAL]',
    'ImplementationStatus': 'Implemented (L_TN_JavadiHills)',
    'ReferenceLat': 12.550,
    'ReferenceLon': 78.860,
    'ExtentKm': 28.224,
    'ElevationMinM': 208.23,
    'ElevationMaxM': 1164.11,
    'bHasRealCoords': True,
    'SourceDemTile': 'Copernicus_DSM_COG_10_N12_00_E078_00_DEM',
    'StreamingDataLayer': 'DL_JVD_JamunamarathurValley',
    'WorldLevelPath': '/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills',
    'ConnectedRegionsCsv': 'TN_KALRAYAN,TN_PACHAIMALAI,TN_KOLLI_HILLS',
    'MacroMapNormX': 0.568,
    'MacroMapNormY': 0.125,
}
for k, v in props.items():
    da.set_editor_property(k, v)

csv_val = str(reg.get_editor_property('RegionIdsCsv')) if reg else ''
if reg and 'TN_JAVADI' not in csv_val:
    reg.modify()
    reg.set_editor_property('RegionIdsCsv', (csv_val + ',TN_JAVADI').strip(','))

saved = unreal.EditorLoadingAndSavingUtils.save_packages([p for p in (jvd_tex.get_outermost(), da.get_outermost(), reg.get_outermost() if reg else None) if p], False)
result = {
    'atlas_ok': bool(jvd_tex),
    'region_id': da.get_editor_property('RegionId'),
    'display_ta': str(da.get_editor_property('DisplayNameTa')),
    'registry_csv': str(reg.get_editor_property('RegionIdsCsv')) if reg else None,
    'saved': saved,
}
""")
print("  Atlas & Registry:", reg_res, flush=True)

# =========================================================================
# 2. ADD JAVADI ATLAS + PINS TO WBP_WorldMap & MARK AS VARIABLES
# =========================================================================
print("[2/4] Adding Javadi widgets to WBP_WorldMap via UMGToolSet...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing_by_name = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing_by_name["RootCanvas"]["widget"]

if "IMG_JavadiAtlas" not in existing_by_name:
    mcp(UMG, "AddWidget", {
        "widgetBlueprint": WBP_REF,
        "widgetClass": {"refPath": "/Script/UMG.Image"},
        "widgetDisplayName": "IMG_JavadiAtlas",
        "parentWidget": root_ref,
    })

jvd_pin_names = [
    "PIN_JVD_Alangayam",
    "PIN_JVD_Kavalur",
    "PIN_JVD_Jamunamarathur",
    "PIN_JVD_KomutteriLake",
    "PIN_JVD_BeemaFalls",
    "PIN_JVD_Patrakadu",
    "PIN_JVD_CheyyaruRiver",
    "PIN_JVD_CheyyarFarm",
]
for pname in jvd_pin_names + ["PIN_InsetJavadi"]:
    if pname not in existing_by_name:
        mcp(UMG, "AddWidget", {
            "widgetBlueprint": WBP_REF,
            "widgetClass": {"refPath": "/Script/UMG.TextBlock"},
            "widgetDisplayName": pname,
            "parentWidget": root_ref,
        })

kal_pin_names = [
    "PIN_KAL_ChinnaCrest", "PIN_KAL_Manimuktha", "PIN_KAL_Karumandurai",
    "PIN_KAL_Vellimalai", "PIN_KAL_PeriyarFalls", "PIN_KAL_GomukhiDam",
]
pcm_pin_names = [
    "PIN_PCM_PachaiPeak", "PIN_PCM_KoraiyarFalls", "PIN_PCM_CheckDam",
    "PIN_PCM_Pachaiyoor", "PIN_PCM_TuraiyurGate", "PIN_PCM_Kombaiyoor",
]
khl_pin_names = [
    "PIN_KHL_GhatHairpins", "PIN_KHL_GorgeFalls", "PIN_KHL_Malaiyoor",
    "PIN_KHL_CoffeeEstates", "PIN_KHL_CheckDam", "PIN_KHL_Seekupara",
]
anm_pin_names = [
    "PIN_ANM_Sholayar", "PIN_ANM_Waterfall", "PIN_ANM_ValparaiStation",
    "PIN_ANM_TopslipCamp", "PIN_ANM_GrassHills", "PIN_ANM_Kadamparai",
]
wg_left_pins = [
    "PIN_LandmarkLake", "PIN_MudumalaiShola", "PIN_Doddabetta", "PIN_LandmarkOutpost",
    "PIN_CoonoorTea", "PIN_AvalancheHamlet", "PIN_MissionMarker", "PIN_KallarWaterfall",
]

all_vars = (
    ["IMG_JavadiAtlas", "IMG_KalrayanAtlas", "IMG_PachaimalaiAtlas", "IMG_KolliAtlas", "IMG_AnamalaiAtlas", "PIN_PlayerMarker", "TXT_RegionStatus"]
    + jvd_pin_names + kal_pin_names + pcm_pin_names + khl_pin_names + anm_pin_names + wg_left_pins
)

info2 = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
by_name2 = {w["widgetName"]: w for w in info2["widgets"]}
for vname in all_vars:
    if vname in by_name2 and not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {
            "widgetBlueprint": WBP_REF,
            "widget": by_name2[vname]["widget"],
            "bIsVariable": True,
        })

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
time.sleep(0.8)

# =========================================================================
# 3. STYLE JAVADI ATLAS, NON-OVERLAPPING PINS, HEADERS & LEGEND
# =========================================================================
print("[3/4] Styling Javadi Hills pins, headers & legend...", flush=True)
res_style = wrpc("""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldMap')
wt = unreal.find_object(wbp, 'WidgetTree')
jvd_tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_JVD_WorldMap_Atlas')
roboto = unreal.load_asset('/Engine/EngineFonts/Roboto')
tamil_font = unreal.load_asset('/Game/TheWhisperingWilds/UI/Font_Tamil')

mf = unreal.find_object(wt, 'Map_Frame')
ij = unreal.find_object(wt, 'IMG_JavadiAtlas')
if mf and ij and jvd_tex:
    ij.modify()
    br = ij.get_editor_property('brush')
    br.set_editor_property('resource_object', jvd_tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ij.set_editor_property('brush', br)
    if mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot) and ij.slot and isinstance(ij.slot, unreal.CanvasPanelSlot):
        ij.slot.set_anchors(mf.slot.get_anchors())
        ij.slot.set_offsets(mf.slot.get_offsets())
        ij.slot.set_alignment(mf.slot.get_alignment())
        ij.slot.set_z_order(1)
    ij.set_visibility(unreal.SlateVisibility.COLLAPSED)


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


C_WHITE = (0.95, 0.96, 0.92, 1.0)
C_GOLD  = (1.00, 0.85, 0.30, 1.0)
C_MINT  = (0.44, 0.96, 0.72, 1.0)
C_TAMIL = (0.92, 0.88, 0.62, 1.0)
C_WATER = (0.45, 0.88, 1.00, 1.0)
C_FICT  = (1.00, 0.72, 0.36, 1.0)

ok = {}
ok['HDR'] = style_text('TXT_MapHeader', 'TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5F)', (0.08, 0.065), (0.68, 0.11), C_GOLD, 17.5, roboto)
ok['HDR_TA'] = style_text('TXT_MapHeaderTA', 'தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை (ஜவ்வாது மலை)', (0.08, 0.108), (0.68, 0.155), C_TAMIL, 13.0, tamil_font)

legend = (
    'TAMIL NADU WORLD KEY (STAGE 5A - 5F)\\n'
    '-----------------------------------------\\n'
    '[PLAYABLE] Western Ghats (20.16km DEM)\\n'
    '[PLAYABLE] Anamalai & Valparai (8.06km)\\n'
    '[PLAYABLE] Kolli Hills & E.Ghats (8.06km)\\n'
    '[PLAYABLE] Pachaimalai Hills (8.06km)\\n'
    '[PLAYABLE] Kalrayan Hills (28.22km DEM)\\n'
    '[PLAYABLE] Javadi Hills (28.22km DEM)\\n'
    '[PLY] Player Position (Live Tracking)\\n'
    '[REAL] Kavalur, Jamunamarathur, Alangayam,\\n'
    '       Komutteri Lake, Beema Falls, Cheyyaru\\n'
    '[FICTIONAL] Beema Viewpoint, Cheyyar Farm,\\n'
    '       Kavalur Outpost, Stylized Buildings\\n'
    '=== SH215/SH122 --- Trails/DEM Channels'
)
ok['LEGEND'] = style_text('TXT_MapLegend', legend, (0.695, 0.165), (0.945, 0.725), C_WHITE, 10.0, roboto, auto_wrap=True)

# TN State inset pin for Javadi Hills (~12.55N, 78.86E) north of Kalrayan (0.450, 0.308)
ok['JVD_INSET'] = style_text('PIN_InsetJavadi', '[*] JAVADI 12.6N', (0.458, 0.224), (0.564, 0.248), C_MINT, 8.5, roboto)

# Left DEM Javadi Hills pins (spaced cleanly inside border without overlap)
ok['ALG'] = style_text('PIN_JVD_Alangayam',      '[S] Alangayam Town (REAL)',           (0.108, 0.308), (0.268, 0.332), C_GOLD,  9.2, roboto)
ok['KVL'] = style_text('PIN_JVD_Kavalur',        '[O] Kavalur / Kavalanur (REAL)',      (0.140, 0.432), (0.313, 0.456), C_GOLD,  9.2, roboto)
ok['BMF'] = style_text('PIN_JVD_BeemaFalls',     '[W] Beema Falls & Ridge [R/FICT]',    (0.208, 0.334), (0.395, 0.358), C_WATER, 9.0, roboto)
ok['KML'] = style_text('PIN_JVD_KomutteriLake',  '[L] Komutteri Lake (REAL/DEM)',       (0.284, 0.402), (0.456, 0.426), C_WATER, 9.0, roboto)
ok['JM']  = style_text('PIN_JVD_Jamunamarathur', '[S] Jamunamarathur HQ (REAL)',        (0.278, 0.458), (0.448, 0.482), C_GOLD,  9.2, roboto)
ok['PTK'] = style_text('PIN_JVD_Patrakadu',      '[F] Patrakadu Range (REAL)',          (0.306, 0.514), (0.454, 0.538), C_MINT,  9.0, roboto)
ok['CHY'] = style_text('PIN_JVD_CheyyaruRiver',  '[W] Cheyyaru River (REAL OSM)',       (0.125, 0.675), (0.305, 0.699), C_WATER, 9.2, roboto)
ok['CHF'] = style_text('PIN_JVD_CheyyarFarm',    '[A] Cheyyar Farmstead [FICTIONAL]',   (0.272, 0.668), (0.458, 0.692), C_FICT,  9.0, roboto)

btn_ft = unreal.find_object(wt, 'BTN_FastTravelLocked')
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)

for pname in ('PIN_JVD_Alangayam', 'PIN_JVD_Kavalur', 'PIN_JVD_Jamunamarathur', 'PIN_JVD_KomutteriLake', 'PIN_JVD_BeemaFalls', 'PIN_JVD_Patrakadu', 'PIN_JVD_CheyyaruRiver', 'PIN_JVD_CheyyarFarm'):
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
# 4. ADD ApplyJavadiPins + REWIRE UpdatePlayerMarker FOR 6 PLAYABLE REGIONS
# =========================================================================
print("[4/4] Rewriting Apply*Pins & UpdatePlayerMarker for 6 playable regions...", flush=True)
wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("ApplyJavadiPins", "ApplyKalrayanPins", "ApplyPachaimalaiPins", "ApplyKolliPins", "ApplyAnamalaiPins", "ApplyWGPins"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})

jvd_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_JavadiAtlas"] + jvd_pin_names])
kal_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_KalrayanAtlas"] + kal_pin_names])
pcm_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_PachaimalaiAtlas"] + pcm_pin_names])
khl_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_KolliAtlas"] + khl_pin_names])
anm_vis = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in ["IMG_AnamalaiAtlas"] + anm_pin_names])
wg_vis  = "\n  ".join([f'(Widget|SetVisibility :self (Variables|WBP_WorldMap|Get{n}) :InVisibility "{{vis}}")' for n in wg_left_pins])


def build_apply_fn(fname, jvd_s, kal_s, pcm_s, khl_s, anm_s, wg_s):
    return (
        f"(fn {fname} ()\n"
        f"  {jvd_vis.format(vis=jvd_s)}\n"
        f"  {kal_vis.format(vis=kal_s)}\n"
        f"  {pcm_vis.format(vis=pcm_s)}\n"
        f"  {khl_vis.format(vis=khl_s)}\n"
        f"  {anm_vis.format(vis=anm_s)}\n"
        f"  {wg_vis.format(vis=wg_s)})"
    )


mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyJavadiPins"},      "code": build_apply_fn("ApplyJavadiPins",      "Visible",   "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyKalrayanPins"},    "code": build_apply_fn("ApplyKalrayanPins",    "Collapsed", "Visible",   "Collapsed", "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyPachaimalaiPins"}, "code": build_apply_fn("ApplyPachaimalaiPins", "Collapsed", "Collapsed", "Visible",   "Collapsed", "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyKolliPins"},       "code": build_apply_fn("ApplyKolliPins",       "Collapsed", "Collapsed", "Collapsed", "Visible",   "Collapsed", "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyAnamalaiPins"},    "code": build_apply_fn("ApplyAnamalaiPins",    "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Visible",   "Collapsed")})
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:ApplyWGPins"},          "code": build_apply_fn("ApplyWGPins",          "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Collapsed", "Visible")})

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
  (bind _halfExt (select _isJvd 1411200.0 (select _isKal 1411200.0 (select _isPcm 403200.0 (select _isKhl 403200.0 (select _isAnm 403200.0 (select _isTest 403200.0 1008000.0)))))))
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
  (bind _reg (select _isJvd "TN_JAVADI (28.22 km REAL DEM)" (select _isKal "TN_KALRAYAN (28.22 km REAL DEM)" (select _isPcm "TN_PACHAIMALAI (8.06 km REAL DEM)" (select _isKhl "TN_KOLLI_HILLS (8.06 km REAL DEM)" (select _isAnm "TN_ANAMALAI (8.06 km REAL DEM)" (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)")))))))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8))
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
            (CallFunction|ApplyWGPins)))))))
""".strip()

mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{WBP}:UpdatePlayerMarker"}, "code": update_fn_dsl})

# Explicitly wire 5-branch exec chain in UpdatePlayerMarker & Z-order PlayerMarker >= 6
fix_res = wrpc("""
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
jvd_call = kal_call = pcm_call = khl_call = anm_call = wg_call = set_txt = None
for n in uge.list_all_nodes():
    cname = n.get_class().get_name()
    title = str(bel.get_node_title(n))
    if cname == 'K2Node_IfThenElse':
        branches.append(n)
    elif 'ApplyJavadiPins' in title:
        jvd_call = n
    elif 'ApplyKalrayanPins' in title:
        kal_call = n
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


br_jvd = br_kal = br_pcm = br_khl = br_anm = None
for b in branches:
    c_pin = _pin(b, 'Condition')
    cond_val = ''
    if c_pin:
        for lp in c_pin.list_connected_pins():
            eq_n = lp.get_owning_node()
            b_pin = _pin(eq_n, 'B') if eq_n else None
            if b_pin:
                cond_val = str(b_pin.get_pin_value())
    if 'JavadiHills' in cond_val:
        br_jvd = b
    elif 'KalrayanHills' in cond_val:
        br_kal = b
    elif 'Pachaimalai' in cond_val:
        br_pcm = b
    elif 'KolliHills' in cond_val:
        br_khl = b
    elif 'Anamalai' in cond_val:
        br_anm = b

ok = {}
for call_n in (jvd_call, kal_call, pcm_call, khl_call, anm_call, wg_call):
    if call_n:
        for p in bel.list_all_pins(call_n):
            if str(p.get_pin_name()).lower() in ('execute', 'then'):
                p.break_pin_links()

if set_txt and br_jvd:
    pt = _pin(set_txt, 'then'); pe = _pin(br_jvd, 'execute')
    if pt and pe:
        pt.break_pin_links(); pe.break_pin_links()
        ok['txt_jvd'] = pt.try_create_connection(pe)

for tag, br, then_call, next_br in [
    ('jvd', br_jvd, jvd_call, br_kal),
    ('kal', br_kal, kal_call, br_pcm),
    ('pcm', br_pcm, pcm_call, br_khl),
    ('khl', br_khl, khl_call, br_anm),
]:
    if br and then_call:
        pt = _pin(br, 'then'); pk = _pin(then_call, 'execute')
        if pt and pk:
            pt.break_pin_links(); pk.break_pin_links()
            ok[f'{tag}_then'] = pt.try_create_connection(pk)
    if br and next_br:
        pe = _pin(br, 'else'); pn = _pin(next_br, 'execute')
        if pe and pn:
            pe.break_pin_links(); pn.break_pin_links()
            ok[f'{tag}_else'] = pe.try_create_connection(pn)

if br_anm and anm_call and wg_call:
    it = _pin(br_anm, 'then'); pa = _pin(anm_call, 'execute')
    ie = _pin(br_anm, 'else'); pw = _pin(wg_call, 'execute')
    if it and pa:
        it.break_pin_links(); pa.break_pin_links()
        ok['anm_then'] = it.try_create_connection(pa)
    if ie and pw:
        ie.break_pin_links(); pw.break_pin_links()
        ok['anm_else_wg'] = ie.try_create_connection(pw)

result = {'branches': len(branches), 'ok': ok}
""")
print("  5-branch exec wiring fix:", fix_res, flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
mcp(BP, "compile_blueprint", {"blueprint": WBP_REF})

chk = wrpc("""
import unreal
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
