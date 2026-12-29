"""Stage 5H C6.2 + C6.3 + C6.4 (Part A): Verify all 9 playable regions in
BP_TWW_GameInstance, no-save Continue disabled, Main Menu -> New Game ->
WBP_WorldRegionSelect -> select Agasthyamalai & KMTR -> capture s5h_c6_01 & 02 ->
click ENTER REGION -> verify valid GVAS save created & L_TN_Agasthyamalai loads!
"""
import json, os, re, subprocess, time, urllib.request, uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
SHOT_DIR = r"D:\TheWhisperingWilds\Docs\World\Screenshots"
SL = "SlateInspectorToolset.SlateInspectorToolset"
h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
inited = False


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=h, method="POST")
    with urllib.request.urlopen(req, timeout=60) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid: h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


def mcp(t, a):
    global inited
    if not inited:
        post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c6e2e", "version": "1"}}})
        try: post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception: pass
        inited = True
    r = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": SL, "tool_name": t, "arguments": a}}})
    txt = r["result"]["content"][0]["text"]
    try: return json.loads(txt).get("returnValue")
    except Exception: return txt


def wrpc(code, timeout_sec=60):
    for attempt in range(3):
        rid = uuid.uuid4().hex
        if os.path.exists(RES_PATH):
            try: os.remove(RES_PATH)
            except Exception: pass
        tmp = CMD_PATH + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump({"id": rid, "code": code}, f); f.flush(); os.fsync(f.fileno())
        os.replace(tmp, CMD_PATH)
        end = time.time() + timeout_sec
        while time.time() < end:
            time.sleep(0.3)
            if os.path.exists(RES_PATH):
                try: d = json.load(open(RES_PATH, "r", encoding="utf-8"))
                except Exception: continue
                if d.get("id") == rid:
                    if not d.get("ok"): raise RuntimeError(d.get("error"))
                    return d.get("result")
        time.sleep(0.5)
    raise TimeoutError("WWRPC timeout")


def grab(fname):
    p = os.path.join(SHOT_DIR, fname)
    ps = f'''
Add-Type -TypeDefinition @"
using System; using System.Drawing; using System.Runtime.InteropServices;
public class GC6 {{
  [StructLayout(LayoutKind.Sequential)] public struct RECT {{ public int L,T,R,B; }}
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  public static void G(IntPtr h, string p) {{
    RECT r; if (!GetWindowRect(h, out r)) return;
    using (var b = new Bitmap(r.R-r.L, r.B-r.T)) {{
      using (var g = Graphics.FromImage(b)) {{ IntPtr d = g.GetHdc(); PrintWindow(h, d, 2); g.ReleaseHdc(d); }}
      b.Save(p, System.Drawing.Imaging.ImageFormat.Png);
    }}
  }}
}}
"@ -ReferencedAssemblies System.Drawing
$p = Get-Process UnrealEditor | Where-Object {{ $_.MainWindowHandle -ne [IntPtr]::Zero }} | Select-Object -First 1
if ($p) {{ [GC6]::G($p.MainWindowHandle, "{p}") }}
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps], check=False)
    print(f"SHOT {fname}: {os.path.getsize(p) if os.path.exists(p) else 0} B", flush=True)


def main():
    # Clean stale observers
    for ob in (mcp("ListObservers", {}) or []):
        if isinstance(ob, dict) and ob.get("identifier"):
            try: mcp("Unobserve", {"identifier": ob["identifier"]})
            except Exception: pass

    # Start PIE on L_WhisperingWilds (real startup map!)
    wrpc("import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='r'")
    time.sleep(2)
    wrpc("import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='b'")
    time.sleep(4)
    for _ in range(30):
        ok = wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); gi=unreal.GameplayStatics.get_game_instance(w) if w else None; result=bool(w and gi)")
        if str(ok) == "True": break
        time.sleep(1.5)
    time.sleep(2)

    # 1. Verify ALL 9 playable regions + 2 planned regions rejected via GameInstance.IsVerifiedPlayableLevel!
    gi_check = wrpc(r"""
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
gi = unreal.GameplayStatics.get_game_instance(w)
tests = [
    '/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats',
    '/Game/TheWhisperingWilds/Maps/L_TN_Anamalai',
    '/Game/TheWhisperingWilds/Maps/L_TN_KolliHills',
    '/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai',
    '/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills',
    '/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills',
    '/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris',
    '/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills',
    '/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai',
    '/Game/TheWhisperingWilds/Maps/Planned/L_TN_CauveryDelta',
    '/Game/TheWhisperingWilds/Maps/Planned/L_TN_Chennai',
]
res = {}
for t in tests:
    r = gi.call_method('IsVerifiedPlayableLevel', (t,))
    res[t.split('/')[-1]] = [bool(r[0]), str(r[1])] if isinstance(r, tuple) else str(r)
gi.call_method('RefreshSaveStatus')
nosave = {
    'bHasValidSave': bool(gi.get_editor_property('bHasValidSave')),
    'SaveStatusText': str(gi.get_editor_property('SaveStatusText')),
    'SaveSlotName': str(gi.get_editor_property('SaveSlotName')),
}
with open(r'D:\TheWhisperingWilds\Saved\WWRPC\c6_gi_check.json','w',encoding='utf-8') as f:
    json.dump({'world': w.get_name(), 'playable_matrix': res, 'nosave': nosave}, f, indent=2)
result = {'world': w.get_name(), 'nosave_valid': nosave['bHasValidSave'], 'agy_ok': res['L_TN_Agasthyamalai']}
""")
    print("GI_CHECK:", gi_check, flush=True)

    # Wait for intro/title sequence to finish and show WBP_MainMenu!
    time.sleep(2)
    mm_info = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
ws = [o.get_class().get_name() for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False)]
mm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_MainMenu' in o.get_class().get_name()), None)
result = {'widgets': ws, 'mm_present': bool(mm), 'mm_vis': str(mm.get_visibility()) if mm else None}
""")
    print("INTRO_OR_MENU:", mm_info, flush=True)

    # Wait up to 30s if intro is still playing (also capture intro frame)
    if "mm_present': True" not in str(mm_info):
        grab("s5h_c6_00_intro_title.png")
        for _ in range(15):
            time.sleep(2)
            mm_info2 = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_MainMenu' in o.get_class().get_name()), None)
ws = [o.get_class().get_name() for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False)]
result = {'mm_present': bool(mm), 'vis': str(mm.get_visibility()) if mm else None, 'widgets': ws}
""")
            if "mm_present': True" in str(mm_info2):
                print("AFTER_WAIT_MENU:", mm_info2, flush=True)
                break

    # Open WBP_WorldRegionSelect via MainMenu BTN_WorldSelect (WORLD / REGIONS)!
    rs_open = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_MainMenu' in o.get_class().get_name()), None)
assert mm, 'WBP_MainMenu missing!'
cont_en = bool(mm.get_editor_property('BTN_Continue').get_is_enabled())
mm.get_editor_property('BTN_WorldSelect').on_clicked.broadcast()
result = {'method': 'BTN_WorldSelect.on_clicked', 'nosave_continue_enabled': cont_en, 'mm_found': True}
""")
    print("RS_OPEN:", rs_open, flush=True)
    time.sleep(2.0)
    # Scroll RegionList down slightly to show Agasthyamalai & KMTR PLAYABLE in s5h_c6_01!
    wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldRegionSelect' in o.get_class().get_name()), None)
if rs:
    wt = unreal.find_object(rs, 'WidgetTree')
    sb = unreal.find_object(wt, 'RegionScroll') if wt else None
    b = unreal.find_object(wt, 'BTN_Reg_AGS') if wt else None
    if sb and b: sb.scroll_widget_into_view(b, False)
result = 'scrolled'
""")
    time.sleep(0.8)
    grab("s5h_c6_01_region_select_playable.png")

    # Scroll RegionList down to show Agasthyamalai & KMTR + click BTN_Reg_AGS!
    sel = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldRegionSelect' in o.get_class().get_name()), None)
assert rs, 'WBP_WorldRegionSelect missing!'
wt = unreal.find_object(rs, 'WidgetTree')
def _w(nm):
    try: return rs.get_editor_property(nm)
    except Exception: return unreal.find_object(wt, nm) if wt else None
sb = _w('RegionScroll')
btn_ags = _w('BTN_Reg_AGS')
if sb and btn_ags:
    sb.scroll_widget_into_view(btn_ags, False)
btn_ags.on_clicked.broadcast()
ta = _w('IMG_Thumb_AGY')
bl = _w('BTN_Launch')
result = {
    'sub_header': str(_w('TXT_SubHeader').get_text()),
    'sel_id': str(rs.get_editor_property('SelectedId')),
    'sel_name': str(_w('TXT_SelName').get_text()),
    'sel_name_ta': str(_w('TXT_SelNameTA').get_text()),
    'sel_badge': str(_w('TXT_SelBadge').get_text()),
    'sel_meta': str(_w('TXT_SelMeta').get_text()),
    'sel_level': str(_w('TXT_SelLevel').get_text()),
    'sel_playable': bool(rs.get_editor_property('bSelectedPlayable')),
    'thumb_vis': str(ta.get_visibility()) if ta else None,
    'launch_enabled': bool(bl.get_is_enabled()) if bl else None,
    'launch_text': str(_w('TXT_Launch').get_text()),
}
""")
    print("AGS_SELECTED:", sel, flush=True)
    time.sleep(1.5)
    grab("s5h_c6_02_agasthyamalai_selected.png")

    # Verify ALL 7 prior playable region buttons + NLT + AGS still select properly, then re-select AGS & LAUNCH!
    prior = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldRegionSelect' in o.get_class().get_name()), None)
checks = {}
wt = unreal.find_object(rs, 'WidgetTree')
for bname in ('BTN_Reg_WG','BTN_Reg_ANM','BTN_Reg_KHL','BTN_Reg_PCM','BTN_Reg_KAL','BTN_Reg_JVD','BTN_Reg_NLT','BTN_Reg_SHV','BTN_Reg_AGS'):
    b = unreal.find_object(wt, bname) if wt else None
    if not b:
        b = rs.get_editor_property(bname)
    b.on_clicked.broadcast()
    checks[bname] = {'id': str(rs.get_editor_property('SelectedId')), 'lvl': str(rs.get_editor_property('SelectedLevel')), 'playable': bool(rs.get_editor_property('bSelectedPlayable'))}
result = checks
""")
    print("ALL_REGIONS_SELECT:", prior, flush=True)

    # Verify BTN_Launch creates save & opens L_TN_Agasthyamalai!
    wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldRegionSelect' in o.get_class().get_name()), None)
wt = unreal.find_object(rs, 'WidgetTree')
bl = unreal.find_object(wt, 'BTN_Launch') if wt else rs.get_editor_property('BTN_Launch')
bl.on_clicked.broadcast()
result = 'launched'
""")
    time.sleep(0.5)
    grab("s5h_c6_03_new_game_transition.png")

    # Wait up to 90s for L_TN_Agasthyamalai to load inside PIE!
    loaded = False
    cur_world = ""
    for _ in range(45):
        time.sleep(2)
        try:
            cw = wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); result=w.get_name() if w else 'loading'", timeout_sec=15)
            cur_world = str(cw)
            if "L_TN_Agasthyamalai" in cur_world:
                loaded = True
                break
        except Exception:
            pass
    print(f"NEW_GAME_LOAD: loaded={loaded} world={cur_world}", flush=True)
    time.sleep(4)
    grab("s5h_c6_04_player_spawn.png")

    spawn_info = wrpc(r"""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn() if pc else None
ploc = pawn.get_actor_location() if pawn else None
gi = unreal.GameplayStatics.get_game_instance(w)
gi.call_method('RefreshSaveStatus')
ps = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.PlayerStart)
result = {
    'world': w.get_name(),
    'pawn_loc': [round(ploc.x,1), round(ploc.y,1), round(ploc.z,1)] if ploc else None,
    'player_starts': [[round(a.get_actor_location().x,1), round(a.get_actor_location().y,1), round(a.get_actor_location().z,1)] for a in ps],
    'save_valid': bool(gi.get_editor_property('bHasValidSave')),
    'saved_region_id': str(gi.get_editor_property('SavedRegionId')),
    'saved_level_path': str(gi.get_editor_property('SavedLevelPath')),
    'saved_region_name': str(gi.get_editor_property('SavedRegionName')),
    'saved_region_ta': str(gi.get_editor_property('SavedRegionNameTa')),
}
""")
    print("SPAWN_AND_SAVE:", spawn_info, flush=True)

    # List SaveGames directory
    sg_dir = r"D:\TheWhisperingWilds\Saved\SaveGames"
    sgs = []
    if os.path.exists(sg_dir):
        for fn in os.listdir(sg_dir):
            fp = os.path.join(sg_dir, fn)
            sgs.append({"name": fn, "bytes": os.path.getsize(fp)})
    print("SAVEGAMES:", sgs, flush=True)

    # Clean summary JSON
    out = {"gi_check": str(gi_check), "intro_or_menu": str(mm_info), "rs_open": str(rs_open), "ags_selected": str(sel), "all_regions": str(prior), "new_game_loaded": loaded, "cur_world": cur_world, "spawn_and_save": str(spawn_info), "savegames": sgs}
    with open(r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c6_e2e_part1.json", "w", encoding="utf-8") as f:
        json.dump(out, f, indent=2, ensure_ascii=False)
    wrpc("import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'")
    print("PART1_DONE", flush=True)


if __name__ == "__main__":
    main()
