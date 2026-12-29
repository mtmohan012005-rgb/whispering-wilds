"""Stage 5H C5: Import T_AGY_WorldMap_Atlas (1400x920), create non-registered
DA_Region_Agasthyamalai_KMTR (leaving 8km DA_Region_Agasthyamalai & DA_WorldRegionRegistry untouched),
and inspect current WBP_WorldMap widgets & functions via MCP before upgrading.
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
    with urllib.request.urlopen(req, timeout=120) as resp:
        sid = resp.headers.get("Mcp-Session-Id")
        if sid:
            _headers["Mcp-Session-Id"] = sid
        body = resp.read().decode("utf-8")
        return json.loads(body) if body else {}


def mcp(toolset, tool, args):
    global _inited
    if not _inited:
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "s5h_c5", "version": "1.0"}}})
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
                    raise RuntimeError(d.get("error"))
                return d.get("result")
    raise TimeoutError("WWRPC timeout")


print("[1] Importing T_AGY_WorldMap_Atlas & creating DA_Region_Agasthyamalai_KMTR (unregistered)...")
r1 = wrpc(r"""
import unreal
eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()

src_png = r'D:\TheWhisperingWilds\WorldData\Derived\T_AGY_WorldMap_Atlas.png'
task = unreal.AssetImportTask()
task.filename = src_png
task.destination_path = '/Game/TheWhisperingWilds/UI'
task.destination_name = 'T_AGY_WorldMap_Atlas'
task.replace_existing = True
task.automated = True
task.save = False
at.import_asset_tasks([task])

tex = eal.load_asset('/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas')
if not tex:
    raise RuntimeError('Failed importing T_AGY_WorldMap_Atlas')
tex.set_editor_property('compression_settings', unreal.TextureCompressionSettings.TC_EDITOR_ICON)
tex.set_editor_property('srgb', True)
tex.set_editor_property('mip_gen_settings', unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)

# Duplicate DA_Region_JavadiHills -> DA_Region_Agasthyamalai_KMTR (do NOT touch 8km DA_Region_Agasthyamalai or Registry!)
src_da = '/Game/TheWhisperingWilds/World/Data/DA_Region_JavadiHills'
dst_da = '/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR'
if not eal.does_asset_exist(dst_da):
    if not eal.duplicate_asset(src_da, dst_da):
        raise RuntimeError('Failed duplicating DA_Region_JavadiHills')
da = unreal.load_asset(dst_da)
da.modify()
props = {
    'RegionId': 'TN_AGASTHYAMALAI_KMTR',
    'DisplayName': 'Agasthyamalai & KMTR',
    'DisplayNameTa': '\u0b85\u0b95\u0ba4\u0bcd\u0ba4\u0bbf\u0baf\u0bae\u0bb2\u0bc8 & \u0b95\u0bb3\u0b95\u0bcd\u0b95\u0bbe\u0b9f\u0bc1 \u0bae\u0bc1\u0ba3\u0bcd\u0b9f\u0ba8\u0bcd\u0ba4\u0bc1\u0bb1\u0bc8',
    'TruthClassification': 'REAL',
    'TerrainProfile': 'Agasthyamalai & KMTR Southern Western Ghats (32.256 km, 50.46-1818.68 m, Copernicus GLO-30 DSM)',
    'LandscapeMaterialPath': '/Game/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape',
    'VegetationProfile': 'EvergreenLowland,EvergreenMid,SemiEvergreen,MoistDeciduous,SholaForest,MontaneGrassland,BambooCane,RiparianForest',
    'ClimateSummary': 'Southern Western Ghats wet tropical monsoon preset (game presets: Clear, Cloudy, LightRain, HeavyRain, Thunderstorm, MountainMist)',
    'WeatherStatesCsv': 'Clear,PartlyCloudy,Overcast,LightRain,HeavyRain,Thunderstorm,MountainMist',
    'WildlifeSpeciesCsv': 'Lion-tailed macaque (gen),Nilgiri langur (gen),Indian gaur,Sambar deer,Spotted deer,Nilgiri tahr (gen),Great hornbill,Hill avifauna',
    'AmbientAudioCuePath': '/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_RainforestChorus',
    'NPCPopulationCsv': 'PapanasamFoothillGateway[REAL],AmbasamudramGateway[REAL],ForestCheckpost[FICTIONAL]',
    'MissionHooksCsv': 'Stage5H_C5_IntegrationOnly_NoQuestsYet',
    'LandmarksCsv': 'Papanasam[REAL],Checkpost[FICTIONAL],Ambasamudram[REAL],Vikramasingapuram[REAL],AgasthyarFalls[REAL],ManimutharDam[REAL],ManimutharFalls[REAL],MundanthuraiGate[REAL],KaraiyarDam[REAL],Banatheertham[R],Servalar[R],UpperKodayar[R],Manjolai[R],AgasthyamalaPeak[R]',
    'ImplementationStatus': 'Stage 5H C5 Integrated (Unplayable in Region Selector)',
    'ReferenceLat': 8.630,
    'ReferenceLon': 77.330,
    'ExtentKm': 32.256,
    'ElevationMinM': 50.46,
    'ElevationMaxM': 1818.68,
    'bHasRealCoords': True,
    'SourceDemTile': 'Copernicus_DSM_COG_10_N08_00_E077_00_DEM',
    'StreamingDataLayer': 'DL_AGY_PapanasamMundanthurai',
    'WorldLevelPath': '/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai',
    'ConnectedRegionsCsv': 'TN_ANAMALAI,TN_WESTERN_GHATS_ESCARPMENT',
    'MacroMapNormX': 0.320,
    'MacroMapNormY': 0.840,
}
for k, v in props.items():
    da.set_editor_property(k, v)

ok = unreal.EditorLoadingAndSavingUtils.save_packages([tex.get_outermost(), da.get_outermost()], False)
# Check SM_SkySphere scale too
eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
skysph = next((a for a in eas.get_all_level_actors() if a.get_actor_label() == 'SM_SkySphere'), None)
result = {
    'tex_ok': bool(tex), 'tex_size': [tex.blueprint_get_size_x(), tex.blueprint_get_size_y()],
    'da_id': str(da.get_editor_property('RegionId')), 'saved': bool(ok),
    'sky_sphere_scale': list(skysph.get_actor_scale3d().to_tuple()) if skysph else None,
    'sky_sphere_hidden': bool(skysph.is_hidden_ed()) if skysph else None,
}
""")
print("  Import/DA:", r1)

print("[2] Inspecting WBP_WorldMap via MCP...")
WBP_REF = {"refPath": "/Game/TheWhisperingWilds/UI/WBP_WorldMap.WBP_WorldMap"}
UMG = "UMGToolSet.UMGToolSet"
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"
w_info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
f_info = mcp(BP, "list_functions", {"blueprint": WBP_REF})
print("  Widgets:", [w["widgetName"] for w in w_info["widgets"]])
print("  Functions:", [f["name"] for f in (f_info or [])])
