"""Stage 5H C6.1.3: Live PIE verification of:
1. Initial intro -> Skip -> Replay #1 -> Skip -> Replay #2 -> Skip -> Replay #3 -> Skip -> Menu
   (verifying exact WBP_DialogueSubtitle_C & WBP_SkipPrompt_C total & viewport counts = 1/1 -> 1/0).
2. Updated WBP_MainMenu footer branding (Stage 5H — Tamil Nadu Open World).
3. All 9 playable/prototype regions in WBP_WorldRegionSelect (7 older playable + Nilgiris + Agasthyamalai).
4. Launch L_TN_Agasthyamalai -> real Slate PressKey('M') -> verify updated WBP_WorldMap header/Tamil/legend
   and reimported T_AGY_WorldMap_Atlas playable footer, 14/14 pins, fast travel locked, prior branches intact.
"""
import ast
import json
import os
import re
import subprocess
import time
import urllib.request
import uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
SHOT_DIR = r"D:\TheWhisperingWilds\Docs\World\Screenshots"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c61_verification.json"
SL = "SlateInspectorToolset.SlateInspectorToolset"
h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
inited = False


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=h, method="POST")
    with urllib.request.urlopen(req, timeout=60) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid:
            h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


def mcp(t, a):
    global inited
    if not inited:
        post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c61v", "version": "1"}}})
        try:
            post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception:
            pass
        inited = True
    r = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": SL, "tool_name": t, "arguments": a}}})
    txt = r["result"]["content"][0]["text"]
    try:
        return json.loads(txt).get("returnValue")
    except Exception:
        return txt


def wrpc(code, timeout_sec=60):
    for attempt in range(3):
        rid = uuid.uuid4().hex
        for p in (RES_PATH, CMD_PATH):
            if os.path.exists(p):
                try:
                    os.remove(p)
                except Exception:
                    pass
        tmp = CMD_PATH + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump({"id": rid, "code": code}, f)
            f.flush()
            os.fsync(f.fileno())
        os.replace(tmp, CMD_PATH)
        end = time.time() + timeout_sec
        while time.time() < end:
            time.sleep(0.25)
            if os.path.exists(RES_PATH):
                try:
                    d = json.load(open(RES_PATH, "r", encoding="utf-8"))
                except Exception:
                    continue
                if d.get("id") == rid:
                    if not d.get("ok"):
                        raise RuntimeError(d.get("error"))
                    return d.get("result")
        time.sleep(0.5)
    raise TimeoutError("WWRPC timeout")


def grab(fname):
    p = os.path.join(SHOT_DIR, fname)
    ps = f'''
Add-Type -TypeDefinition @"
using System; using System.Drawing; using System.Runtime.InteropServices;
public class GC61 {{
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
if ($p) {{ [GC61]::G($p.MainWindowHandle, "{p}") }}
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps], check=False)
    print(f"SHOT {fname}: {os.path.getsize(p) if os.path.exists(p) else 0} B", flush=True)


def jload(raw):
    if isinstance(raw, dict):
        return raw
    s = str(raw).strip()
    if (s.startswith("'") and s.endswith("'")) or (s.startswith('"') and s.endswith('"')):
        s = ast.literal_eval(s)
    return json.loads(s) if isinstance(s, str) else s


def snap_widgets(tag):
    raw = wrpc(f"""
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
ws = unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False)
sub = [{{'n': o.get_name(), 'vp': bool(o.is_in_viewport())}} for o in ws if 'DialogueSubtitle' in o.get_class().get_name()]
skp = [{{'n': o.get_name(), 'vp': bool(o.is_in_viewport())}} for o in ws if 'SkipPrompt' in o.get_class().get_name()]
mnu = [{{'n': o.get_name(), 'vp': bool(o.is_in_viewport())}} for o in ws if 'MainMenu' in o.get_class().get_name()]
cap_vp = sum(1 for o in ws if 'Caption' in o.get_class().get_name() and o.is_in_viewport())
result = json.dumps({{
    'tag': '{tag}',
    'sub_total': len(sub), 'sub_vp': sum(1 for x in sub if x['vp']),
    'skp_total': len(skp), 'skp_vp': sum(1 for x in skp if x['vp']),
    'mnu_vp': sum(1 for x in mnu if x['vp']),
    'cap_vp': cap_vp,
    'sub_names': [x['n'] for x in sub],
    'skp_names': [x['n'] for x in skp],
}})
""")
    d = jload(raw)
    print("WIDGETS:", d, flush=True)
    return d


def skip_intro():
    wrpc("""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
oc = next(a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'OpeningCinematic' in a.get_class().get_name())
oc.call_method('SkipCinematic', ())
result = 'skipped'
""")
    time.sleep(1.0)


def replay_intro():
    wrpc("""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mm = next(o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'MainMenu' in o.get_class().get_name() and o.is_in_viewport())
mm.get_editor_property('BTN_ReplayIntro').on_clicked.broadcast()
result = 'replayed'
""")
    time.sleep(2.5)


def main():
    report = {"intro_lifecycle": [], "main_menu": {}, "regions": {}, "world_map": {}}

    # Clean stale observers
    try:
        for ob in (mcp("ListObservers", {}) or []):
            if isinstance(ob, dict) and ob.get("identifier"):
                mcp("Unobserve", {"identifier": ob["identifier"]})
    except Exception:
        pass

    # Start PIE cleanly on L_WhisperingWilds
    wrpc("import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end'")
    time.sleep(2.5)
    wrpc("import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'")
    time.sleep(4.5)
    for _ in range(25):
        ok = wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); oc=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'OpeningCinematic' in a.get_class().get_name()), None) if w else None; result=bool(w and oc)")
        if str(ok) == "True":
            break
        time.sleep(1.0)
    time.sleep(1.5)

    # 1. Initial Intro
    report["intro_lifecycle"].append(snap_widgets("initial_intro"))
    grab("s5h_c61_01_intro_initial.png")

    # 2. Skip -> Main Menu (check branding text!)
    skip_intro()
    report["intro_lifecycle"].append(snap_widgets("after_initial_skip"))
    mm_txt = jload(wrpc("""
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mm = next(o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'MainMenu' in o.get_class().get_name() and o.is_in_viewport())
wt = unreal.find_object(mm, 'WidgetTree')
def _t(nm):
    obj = None
    try: obj = mm.get_editor_property(nm)
    except Exception: obj = unreal.find_object(wt, nm) if wt else None
    return str(obj.get_text()) if obj else None
result = json.dumps({
    'header': _t('TXT_Header'),
    'header_ta': _t('TXT_HeaderTA'),
    'version': _t('TXT_Version'),
    'footer': _t('TXT_Footer'),
})
"""))
    report["main_menu"] = mm_txt
    print("MAIN_MENU_TEXT:", mm_txt, flush=True)
    grab("s5h_c61_02_main_menu_branded.png")

    # 3-5. Replay Intro 3 times with Skip in between!
    for i in (1, 2, 3):
        replay_intro()
        s = snap_widgets(f"replay_{i}_active")
        report["intro_lifecycle"].append(s)
        if i == 3:
            grab("s5h_c61_03_intro_replay3.png")
        skip_intro()
        report["intro_lifecycle"].append(snap_widgets(f"after_replay_{i}_skip"))

    # 6. Open WORLD / REGIONS -> verify all 9 playable/prototype + planned false!
    wrpc("""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mm = next(o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'MainMenu' in o.get_class().get_name() and o.is_in_viewport())
mm.get_editor_property('BTN_WorldSelect').on_clicked.broadcast()
result = 'opened_rs'
""")
    time.sleep(1.5)
    regs = jload(wrpc("""
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next(o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WorldRegionSelect' in o.get_class().get_name())
wt = unreal.find_object(rs, 'WidgetTree')
def _w(nm):
    try: return rs.get_editor_property(nm)
    except Exception: return unreal.find_object(wt, nm) if wt else None
sub_w = _w('TXT_SubHeader')
out = {'subheader': str(sub_w.get_text()) if sub_w else None, 'buttons': {}}
for bn in ('BTN_Reg_WG','BTN_Reg_ANM','BTN_Reg_KHL','BTN_Reg_PCM','BTN_Reg_KAL','BTN_Reg_JVD','BTN_Reg_NLT','BTN_Reg_SHV','BTN_Reg_AGS','BTN_Reg_DLT'):
    b = _w(bn)
    if b:
        b.on_clicked.broadcast()
        out['buttons'][bn] = {'id': str(rs.get_editor_property('SelectedId')), 'playable': bool(rs.get_editor_property('bSelectedPlayable'))}
_w('BTN_Reg_AGS').on_clicked.broadcast()
result = json.dumps(out)
"""))
    report["regions"] = regs
    print("REGIONS:", regs, flush=True)

    # Launch L_TN_Agasthyamalai!
    wrpc("""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
rs = next(o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WorldRegionSelect' in o.get_class().get_name())
rs.get_editor_property('BTN_Launch').on_clicked.broadcast()
result = 'launched_agy'
""")
    for _ in range(45):
        time.sleep(1.5)
        try:
            wn = wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc=unreal.GameplayStatics.get_player_controller(w,0) if w else None; result=w.get_name() if (w and pc and pc.get_controlled_pawn()) else ''")
            if "L_TN_Agasthyamalai" in str(wn):
                break
        except Exception:
            pass
    time.sleep(4.0)
    print("TRAVELLED_TO_AGY", flush=True)

    # 7. Real Slate PressKey('M') on L_TN_Agasthyamalai -> verify updated WBP_WorldMap & Atlas!
    try:
        mcp("Observe", {"ref": "w1", "maxDepth": 60})
    except Exception:
        pass
    time.sleep(1.0)
    snap = str(mcp("Snapshot", {"ref": "", "maxDepth": 60, "bIncludeSourceLocations": False}))
    best_vp = (0, None)
    for line in snap.splitlines():
        m = re.search(r'\[pos=(\d+),(\d+)\s+size=(\d+),(\d+)\]\s+\[ref=([^\]]+)\]', line)
        if not m:
            continue
        w_sz, h_sz, rf = int(m.group(3)), int(m.group(4)), m.group(5)
        if rf in ("w1", "sp1", "i1", "i2", "i3") or w_sz >= 1300:
            continue
        if ("viewport" in line.lower() or "image" in line.lower() or "canvas" in line.lower()) and w_sz >= 500 and h_sz >= 250:
            if w_sz * h_sz > best_vp[0]:
                best_vp = (w_sz * h_sz, rf)
    vp_ref = best_vp[1]
    if vp_ref:
        mcp("Click", {"ref": vp_ref, "button": "left", "doubleClick": False})
        time.sleep(0.4)
        mcp("Click", {"ref": vp_ref, "button": "left", "doubleClick": False})
        time.sleep(0.4)
    mcp("PressKey", {"key": "M"})
    time.sleep(1.5)

    wm_info = jload(wrpc("""
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
wms = [o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()]
wm = wms[0] if wms else None
assert wm, 'WBP_WorldMap not found!'
wt = unreal.find_object(wm, 'WidgetTree')
def _wt(nm):
    obj = None
    try: obj = wm.get_editor_property(nm)
    except Exception: obj = unreal.find_object(wt, nm) if wt else None
    return str(obj.get_text()) if obj else None
ia = wm.get_editor_property('IMG_AgasthyamalaiAtlas')
tex = ia.get_editor_property('brush').get_editor_property('resource_object') if ia else None
prior = {nm: str(wm.get_editor_property(nm).get_visibility()) for nm in ('IMG_AnamalaiAtlas','IMG_KolliAtlas','IMG_PachaimalaiAtlas','IMG_KalrayanAtlas','IMG_JavadiAtlas')}
pins = sum(1 for nm in ('PIN_AGY_Papanasam','PIN_AGY_Checkpost','PIN_AGY_Ambasamudram','PIN_AGY_Vikramasingapuram','PIN_AGY_AgasthiyarFalls','PIN_AGY_ManimutharDam','PIN_AGY_ManimutharFalls','PIN_AGY_MundanthuraiGate','PIN_AGY_KaraiyarDamView','PIN_AGY_Banatheertham','PIN_AGY_ServalarValley','PIN_AGY_UpperKodayar','PIN_AGY_ManjolaiCorridor','PIN_AGY_AgasthyamalaPeak') if wm.get_editor_property(nm) and 'VISIBLE' in str(wm.get_editor_property(nm).get_visibility()).upper())
result = json.dumps({
    'bMapOpen': bool(wmc.get_editor_property('bMapOpen')) if wmc else None,
    'widget_count': len(wms),
    'header': _wt('TXT_MapHeader'),
    'header_ta': _wt('TXT_MapHeaderTA'),
    'legend': _wt('TXT_MapLegend'),
    'status': str(wm.get_editor_property('TXT_RegionStatus').get_text()),
    'atlas_tex': tex.get_name() if tex else None,
    'atlas_size': [int(tex.blueprint_get_size_x()), int(tex.blueprint_get_size_y())] if tex else None,
    'img_agy_vis': str(ia.get_visibility()),
    'prior_vis': prior,
    'pins_vis': pins,
    'ft_enabled': bool(wm.get_editor_property('BTN_FastTravelLocked').get_is_enabled()),
})
"""))
    report["world_map"] = wm_info
    print("WORLD_MAP:", wm_info, flush=True)
    grab("s5h_c61_04_world_map_branded.png")

    mcp("PressKey", {"key": "M"})
    time.sleep(0.8)
    try:
        for ob in (mcp("ListObservers", {}) or []):
            if isinstance(ob, dict) and ob.get("identifier"):
                mcp("Unobserve", {"identifier": ob["identifier"]})
    except Exception:
        pass
    wrpc("import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end'")

    # Save report
    with open(OUT_JSON, "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=2)
    print("VERIFY_C61_DONE", flush=True)


if __name__ == "__main__":
    main()
