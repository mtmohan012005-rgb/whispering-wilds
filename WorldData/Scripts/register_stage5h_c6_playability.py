"""Stage 5H C6.1 + C6.2: Register TN_AGASTHYAMALAI_KMTR as playable!

Updates EXACTLY 4 assets (zero edits to DA_Region_Agasthyamalai 8 km, WBP_WorldMap,
startup maps, BP_DayNightDirector, BP_WeatherDirector, or M_WG_Landscape):
  1. /Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR
  2. /Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry
  3. /Game/TheWhisperingWilds/Core/BP_TWW_GameInstance (IsVerifiedPlayableLevel)
  4. /Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect (IMG_Thumb_AGY, ApplyThumb,
     RegEN_AGS, RegST_AGS, dynamic TXT_SubHeader, OnClicked(BTN_Reg_AGS))
"""
import json, os, re, time, urllib.request, uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
UMG = "UMGToolSet.UMGToolSet"
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"
GI_REF = {"refPath": "/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance.BP_TWW_GameInstance"}
RS_PATH = "/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect.WBP_WorldRegionSelect"
RS_REF = {"refPath": RS_PATH}
_h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
_inited = False


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=_h, method="POST")
    with urllib.request.urlopen(req, timeout=180) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid:
            _h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


def mcp(ts, tn, args):
    global _inited
    if not _inited:
        post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c6_reg", "version": "1.0"}}})
        try: post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception: pass
        _inited = True
    res = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": ts, "tool_name": tn, "arguments": args}}})
    txt = res["result"]["content"][0]["text"]
    if res["result"].get("isError"):
        raise RuntimeError(f"MCP error {ts}.{tn}: {txt}")
    try:
        return json.loads(txt).get("returnValue")
    except Exception:
        return txt


def wrpc(code, timeout_sec=120):
    rid = uuid.uuid4().hex
    if os.path.exists(RES_PATH):
        try: os.remove(RES_PATH)
        except Exception: pass
    tmp = CMD_PATH + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump({"id": rid, "code": code}, f)
        f.flush()
        os.fsync(f.fileno())
    os.replace(tmp, CMD_PATH)
    end = time.time() + timeout_sec
    while time.time() < end:
        time.sleep(0.3)
        if os.path.exists(RES_PATH):
            try: d = json.load(open(RES_PATH, "r", encoding="utf-8"))
            except Exception: continue
            if d.get("id") == rid:
                if not d.get("ok"):
                    raise RuntimeError("WWRPC error:\n" + str(d.get("error")))
                return d.get("result")
    raise TimeoutError("WWRPC timeout")


print("[1/4] Updating DA_Region_Agasthyamalai_KMTR & DA_WorldRegionRegistry...", flush=True)
r1 = wrpc(r"""
import unreal
eal = unreal.EditorAssetLibrary
kmtr = eal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR')
da8 = eal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai')
reg = eal.load_asset('/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry')
assert kmtr and da8 and reg, 'Missing DataAsset!'

kmtr.modify()
kmtr.set_editor_property('ImplementationStatus', 'PLAYABLE (Stage 5H Verified)')

csv_raw = str(reg.get_editor_property('RegionIdsCsv'))
ids = [x.strip() for x in csv_raw.split(',') if x.strip()]
assert len(ids) == len(set(ids)), f'Duplicate IDs already present: {ids}'
if 'TN_AGASTHYAMALAI_KMTR' not in ids:
    ids.append('TN_AGASTHYAMALAI_KMTR')
reg.modify()
reg.set_editor_property('RegionIdsCsv', ','.join(ids))

ok = unreal.EditorLoadingAndSavingUtils.save_packages([kmtr.get_outermost(), reg.get_outermost()], False)
result = {
    'kmtr_id': str(kmtr.get_editor_property('RegionId')),
    'kmtr_status': str(kmtr.get_editor_property('ImplementationStatus')),
    'kmtr_level': str(kmtr.get_editor_property('WorldLevelPath')),
    'kmtr_extent': float(kmtr.get_editor_property('ExtentKm')),
    'da8_untouched_id': str(da8.get_editor_property('RegionId')),
    'da8_untouched_extent': float(da8.get_editor_property('ExtentKm')),
    'reg_count': len(ids),
    'reg_unique': len(ids) == len(set(ids)),
    'reg_has_kmtr': 'TN_AGASTHYAMALAI_KMTR' in ids,
    'reg_has_8km': 'TN_AGASTHYAMALAI' in ids,
    'saved': bool(ok),
}
""")
print("  DataAssets:", r1, flush=True)

print("[2/4] Updating BP_TWW_GameInstance:IsVerifiedPlayableLevel...", flush=True)
gi_dsl = """(fn IsVerifiedPlayableLevel (LevelPath)
  (if (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats") (Utilities|String|EqualExactly(String) LevelPath "L_TN_WesternGhats"))
    (return true "L_TN_WesternGhats")
    (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai") (Utilities|String|EqualExactly(String) LevelPath "L_TN_Anamalai"))
      (return true "L_TN_Anamalai")
      (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills") (Utilities|String|EqualExactly(String) LevelPath "L_TN_KolliHills"))
        (return true "L_TN_KolliHills")
        (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai") (Utilities|String|EqualExactly(String) LevelPath "L_TN_Pachaimalai"))
          (return true "L_TN_Pachaimalai")
          (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills") (Utilities|String|EqualExactly(String) LevelPath "L_TN_KalrayanHills"))
            (return true "L_TN_KalrayanHills")
            (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills") (Utilities|String|EqualExactly(String) LevelPath "L_TN_JavadiHills"))
              (return true "L_TN_JavadiHills")
              (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris") (Utilities|String|EqualExactly(String) LevelPath "L_TN_TestRegion_Nilgiris"))
                (return true "L_TN_TestRegion_Nilgiris")
                (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills") (Utilities|String|EqualExactly(String) LevelPath "L_TN_ShevaroyHills"))
                  (return true "L_TN_ShevaroyHills")
                  (elif (or (Utilities|String|EqualExactly(String) LevelPath "/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai") (Utilities|String|EqualExactly(String) LevelPath "L_TN_Agasthyamalai"))
                    (return true "L_TN_Agasthyamalai")
                    (else
                      (return false ""))))))))))))"""
mcp(BP, "write_graph_dsl", {"graph": {"refPath": "/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance.BP_TWW_GameInstance:IsVerifiedPlayableLevel"}, "code": gi_dsl})
mcp(BP, "compile_blueprint", {"blueprint": GI_REF})
r2 = wrpc(r"""
import unreal
gi = unreal.load_asset('/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance')
bge = unreal.BlueprintGraphEditor
errs = warns = 0
for g in (getattr(gi, 'ubergraph_pages', []) or []) + (getattr(gi, 'function_graphs', []) or []):
    ge = bge.get_graph_editor(g)
    errs += len(list(ge.list_nodes_with_errors()))
    warns += len(list(ge.list_nodes_with_warnings()))
saved = unreal.EditorLoadingAndSavingUtils.save_packages([gi.get_outermost()], False)
result = {'gi_errs': errs, 'gi_warns': warns, 'saved': bool(saved)}
""")
print("  GameInstance:", r2, flush=True)

print("[3/4] Adding IMG_Thumb_AGY & updating WBP_WorldRegionSelect widgets...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": RS_REF})
by_name = {w["widgetName"]: w for w in info["widgets"]}
if "IMG_Thumb_AGY" not in by_name:
    mcp(UMG, "AddWidget", {
        "widgetBlueprint": RS_REF,
        "widgetClass": {"refPath": "/Script/UMG.Image"},
        "widgetDisplayName": "IMG_Thumb_AGY",
        "parentWidget": by_name["ThumbOverlay"]["widget"],
    })
info2 = mcp(UMG, "GetWidgets", {"widgetBlueprint": RS_REF})
by_name2 = {w["widgetName"]: w for w in info2["widgets"]}
if not by_name2["IMG_Thumb_AGY"]["bIsVariable"]:
    mcp(UMG, "ToggleWidgetAsVariable", {"widgetBlueprint": RS_REF, "widget": by_name2["IMG_Thumb_AGY"]["widget"], "bIsVariable": True})
mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": RS_REF})

r3 = wrpc(r"""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect')
wt = unreal.find_object(wbp, 'WidgetTree')
tex = unreal.load_asset('/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas')
tj = unreal.find_object(wt, 'IMG_Thumb_JVD')
ta = unreal.find_object(wt, 'IMG_Thumb_AGY')
if ta and tj and tex:
    ta.modify()
    br = ta.get_editor_property('brush')
    br.set_editor_property('resource_object', tex)
    br.set_editor_property('draw_as', unreal.SlateBrushDrawType.IMAGE)
    br.set_editor_property('image_size', tj.get_editor_property('brush').get_editor_property('image_size'))
    br.set_editor_property('tint_color', unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    ta.set_editor_property('brush', br)
    if ta.slot and tj.slot:
        try: ta.slot.set_editor_property('horizontal_alignment', tj.slot.get_editor_property('horizontal_alignment'))
        except Exception: pass
        try: ta.slot.set_editor_property('vertical_alignment', tj.slot.get_editor_property('vertical_alignment'))
        except Exception: pass
    ta.set_visibility(unreal.SlateVisibility.COLLAPSED)

en_ags = unreal.find_object(wt, 'RegEN_AGS')
st_ags = unreal.find_object(wt, 'RegST_AGS')
st_jvd = unreal.find_object(wt, 'RegST_JVD')
if en_ags:
    en_ags.modify()
    en_ags.set_text(unreal.Text('Agasthyamalai & KMTR'))
if st_ags:
    st_ags.modify()
    st_ags.set_text(unreal.Text('PLAYABLE (Stage 5H)'))
    if st_jvd:
        st_ags.set_color_and_opacity(st_jvd.get_editor_property('color_and_opacity'))

# Dynamically count actual region cards inside RegionList (NO hardcoding!)
rlist = unreal.find_object(wt, 'RegionList')
playable = proto = planned = 0
if rlist:
    for i in range(rlist.get_children_count()):
        btn = rlist.get_child_at(i)
        if not btn or not hasattr(btn, 'get_children_count'): continue
        vb = btn.get_child_at(0)
        if not vb or not hasattr(vb, 'get_children_count'): continue
        for j in range(vb.get_children_count()):
            tb = vb.get_child_at(j)
            if tb and tb.get_name().startswith('RegST_'):
                t = str(tb.get_text()).upper()
                if 'PLAYABLE' in t: playable += 1
                elif 'PROTOTYPE' in t: proto += 1
                else: planned += 1
sub = unreal.find_object(wt, 'TXT_SubHeader')
sub_txt = f'{playable} Playable Regions  |  {proto} Prototype  |  {planned} Planned'
if sub:
    sub.modify()
    sub.set_text(unreal.Text(sub_txt))

unreal.BlueprintEditorLibrary.compile_blueprint(wbp)
result = {'counts': [playable, proto, planned], 'subheader': sub_txt, 'thumb_ok': bool(ta and tex)}
""")
print("  Widgets & Dynamic Counts:", r3, flush=True)

print("[4/4] Updating ApplyThumb & OnClicked(BTN_Reg_AGS) in WBP_WorldRegionSelect...", flush=True)
thumb_dsl = """(fn ApplyThumb (ThumbIdx)
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_WG) :bShow (== ThumbIdx 0))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_ANM) :bShow (== ThumbIdx 1))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_KHL) :bShow (== ThumbIdx 2))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_PCM) :bShow (== ThumbIdx 3))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_KAL) :bShow (== ThumbIdx 4))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_JVD) :bShow (== ThumbIdx 5))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_AGY) :bShow (== ThumbIdx 6)))"""
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{RS_PATH}:ApplyThumb"}, "code": thumb_dsl})

rs_eg_path = os.path.join(RPC_DIR, "rs_eg.dsl")
eg_txt = open(rs_eg_path, "r", encoding="utf-8").read()
old_pat = r'\(event OnClicked\(BTN_Reg_AGS\)\s*\(CallFunction\|ApplySelection[^\n]+\)\)'
new_ags = (
    '(event OnClicked(BTN_Reg_AGS)\n'
    '  (CallFunction|ApplySelection "TN_AGASTHYAMALAI_KMTR" "Agasthyamalai & KMTR" '
    '"\u0b85\u0b95\u0ba4\u0bcd\u0ba4\u0bbf\u0baf\u0bae\u0bb2\u0bc8 & '
    '\u0b95\u0bb3\u0b95\u0bcd\u0b95\u0bbe\u0b9f\u0bc1 '
    '\u0bae\u0bc1\u0ba3\u0bcd\u0b9f\u0ba8\u0bcd\u0ba4\u0bc1\u0bb1\u0bc8" '
    '"PLAYABLE (Stage 5H)  |  REAL terrain / FICTIONAL checkpost" '
    '"32.26 km x 32.26 km | 50-1,819 m | Copernicus GLO-30" '
    '"Southern Western Ghats rainforest & KMTR corridor covering Papanasam, Karaiyar Upper Dam, Manimuthar, Agasthyar Falls, shola ridges & restricted core zones." '
    '"/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai" true 6))'
)
eg_new, n_rep = re.subn(old_pat, new_ags, eg_txt)
assert n_rep == 1, f"Expected 1 OnClicked(BTN_Reg_AGS) match, got {n_rep}"
mcp(BP, "write_graph_dsl", {"graph": {"refPath": f"{RS_PATH}:EventGraph"}, "code": eg_new})

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": RS_REF})
mcp(BP, "compile_blueprint", {"blueprint": RS_REF})
r4 = wrpc(r"""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect')
bge = unreal.BlueprintGraphEditor
errs = warns = 0
for g in (getattr(wbp, 'ubergraph_pages', []) or []) + (getattr(wbp, 'function_graphs', []) or []):
    ge = bge.get_graph_editor(g)
    errs += len(list(ge.list_nodes_with_errors()))
    warns += len(list(ge.list_nodes_with_warnings()))
saved = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
dirty = [len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()), len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())]
result = {'rs_errs': errs, 'rs_warns': warns, 'saved': bool(saved), 'dirty': dirty}
""")
print("  RegionSelect Final:", r4, flush=True)
