"""Stage 5H C5.1.4: Real Slate keyboard 'M' key open/close/reopen + mouse click
verification via UE 5.8 SlateInspectorToolset (ProcessKeyDownEvent / ProcessMouseButtonDownEvent).
Zero direct calls to ToggleWorldMap()!
"""
import ctypes, json, os, time, urllib.request, uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
SHOT_DIR = r"D:\TheWhisperingWilds\Docs\World\Screenshots"
SL = "SlateInspectorToolset.SlateInspectorToolset"
_h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
_inited = False


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=_h, method="POST")
    with urllib.request.urlopen(req, timeout=60) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid:
            _h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


def mcp(tool, args):
    global _inited
    if not _inited:
        post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c51_slate", "version": "1"}}})
        try:
            post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception:
            pass
        _inited = True
    r = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": SL, "tool_name": tool, "arguments": args}}})
    txt = r["result"]["content"][0]["text"]
    try:
        return json.loads(txt).get("returnValue")
    except Exception:
        return txt


def wrpc(code, timeout_sec=60):
    for attempt in range(2):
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
                try:
                    d = json.load(open(RES_PATH, "r", encoding="utf-8"))
                except Exception:
                    continue
                if d.get("id") == rid:
                    if not d.get("ok"):
                        raise RuntimeError(d.get("error"))
                    return d.get("result")
    raise TimeoutError("WWRPC timeout")


def grab_window(out_path):
    # Grab UE window via PowerShell PrintWindow cleanly
    import subprocess
    ps = f'''
Add-Type -TypeDefinition @"
using System; using System.Drawing; using System.Runtime.InteropServices;
public class GC51 {{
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
if ($p) {{ [GC51]::G($p.MainWindowHandle, "{out_path}") }}
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps], check=False)


def pie_state():
    raw = wrpc("""
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
wms = [o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()]
wm = wms[0] if wms else None
ft = wm.get_editor_property('BTN_FastTravelLocked') if wm else None
pins = sum(1 for nm in ('PIN_AGY_Papanasam','PIN_AGY_Checkpost','PIN_AGY_Ambasamudram','PIN_AGY_Vikramasingapuram','PIN_AGY_AgasthiyarFalls','PIN_AGY_ManimutharDam','PIN_AGY_ManimutharFalls','PIN_AGY_MundanthuraiGate','PIN_AGY_KaraiyarDamView','PIN_AGY_Banatheertham','PIN_AGY_ServalarValley','PIN_AGY_UpperKodayar','PIN_AGY_ManjolaiCorridor','PIN_AGY_AgasthyamalaPeak') if wm and wm.get_editor_property(nm) and 'VISIBLE' in str(wm.get_editor_property(nm).get_visibility()).upper())
result = {
    'bMapOpen': bool(wmc.get_editor_property('bMapOpen')) if wmc else None,
    'in_vp': bool(wm and wm.is_in_viewport()),
    'widget_count': len(wms),
    'show_mouse': bool(pc.get_editor_property('show_mouse_cursor')),
    'ft_enabled': bool(ft.get_is_enabled()) if ft else None,
    'pins_vis': pins,
    'status': str(wm.get_editor_property('TXT_RegionStatus').get_text()) if wm else None,
}
""")
    return eval(raw) if isinstance(raw, str) else raw


def main():
    # Start PIE cleanly
    wrpc("import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='r'")
    time.sleep(2)
    wrpc("import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='b'")
    time.sleep(5)
    for _ in range(30):
        if str(wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc=unreal.GameplayStatics.get_player_controller(w,0) if w else None; result=bool(w and pc and pc.get_controlled_pawn())")) == "True":
            break
        time.sleep(2)
    wrpc("import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); unreal.GameplayStatics.get_player_controller(w,0).get_controlled_pawn().set_actor_location(unreal.Vector(412159.0,-918109.2,8500.0),False,False); unreal.GameplayStatics.flush_level_streaming(w); result='p'")
    time.sleep(2)

    obs_id = mcp("Observe", {"ref": "w1", "maxDepth": 60})
    time.sleep(1.0)
    snap = str(mcp("Snapshot", {"ref": "", "maxDepth": 60, "bIncludeSourceLocations": False}))

    # Find largest PIE viewport / canvas ref (pos x<900, size w>600, h>250, excluding root w1/sp1/i1-3)
    import re
    best_vp = (0, None, "")
    for line in snap.splitlines():
        m = re.search(r'\[pos=(\d+),(\d+)\s+size=(\d+),(\d+)\]\s+\[ref=([^\]]+)\]', line)
        if not m:
            continue
        x, y, w, h, rf = int(m.group(1)), int(m.group(2)), int(m.group(3)), int(m.group(4)), m.group(5)
        if rf in ("w1", "sp1", "i1", "i2", "i3") or w >= 1300:
            continue
        if ("viewport" in line.lower() or "image" in line.lower() or "canvas" in line.lower()) and w >= 500 and h >= 250:
            area = w * h
            if area > best_vp[0]:
                best_vp = (area, rf, line.strip()[:120])
    vp_ref = best_vp[1]
    if not vp_ref:
        # Fallback: click any widget with area between 200k and 900k
        for line in snap.splitlines():
            m = re.search(r'\[pos=(\d+),(\d+)\s+size=(\d+),(\d+)\]\s+\[ref=([^\]]+)\]', line)
            if not m:
                continue
            w, h, rf = int(m.group(3)), int(m.group(4)), m.group(5)
            if 500 <= w <= 1250 and 250 <= h <= 700 and rf not in ("w1", "sp1"):
                vp_ref = rf; break

    # Call Click on the PIE viewport twice (first activates window, second focuses viewport)
    click_vp = mcp("Click", {"ref": vp_ref, "button": "left", "doubleClick": False}) if vp_ref else False
    time.sleep(0.5)
    if vp_ref:
        mcp("Click", {"ref": vp_ref, "button": "left", "doubleClick": False})
        time.sleep(0.4)

    # 1. REAL SLATE 'M' KEY -> OPEN!
    before = pie_state()
    pk1 = mcp("PressKey", {"key": "M"})
    time.sleep(1.2)
    after_open = pie_state()
    grab_window(os.path.join(SHOT_DIR, "s5h_c51_07_mkey_map_open.png"))

    # Inspect WBP_WorldMap buttons in live Slate tree!
    time.sleep(0.6)
    snap_open = str(mcp("Snapshot", {"ref": "", "maxDepth": 30, "bIncludeSourceLocations": False}))
    close_ref = None
    ft_ref = None
    poi_ref = None
    for line in snap_open.splitlines():
        m = re.search(r'ref=([^\s\]]+)', line)
        if not m:
            continue
        if "CLOSE MAP" in line or "BTN_CloseMap" in line:
            close_ref = m.group(1)
        elif "FAST TRAVEL" in line or "BTN_FastTravelLocked" in line:
            ft_ref = m.group(1)
        elif "[R]" in line or "Banatheertham" in line:
            poi_ref = m.group(1)

    ft_click_res = None
    if ft_ref:
        ft_click_res = mcp("Click", {"ref": ft_ref, "button": "left", "doubleClick": False})
        time.sleep(0.4)
    poi_hover_res = None
    if poi_ref:
        poi_hover_res = mcp("Hover", {"ref": poi_ref})
        time.sleep(0.4)
    after_ft_click = pie_state()
    grab_window(os.path.join(SHOT_DIR, "s5h_c51_09_map_poi_hover.png"))

    # 2. REAL SLATE 'M' KEY -> CLOSE!
    pk2 = mcp("PressKey", {"key": "M"})
    time.sleep(1.0)
    after_close = pie_state()
    grab_window(os.path.join(SHOT_DIR, "s5h_c51_08_mkey_map_closed.png"))

    # 3. REAL SLATE 'M' KEY -> REOPEN (verify zero duplicate widgets!)
    pk3 = mcp("PressKey", {"key": "M"})
    time.sleep(1.0)
    after_reopen = pie_state()

    # 4. Close via real Slate Click on CLOSE MAP button if ref found!
    close_click_res = None
    if close_ref:
        snap_r = str(mcp("Snapshot", {"ref": "", "maxDepth": 30, "bIncludeSourceLocations": False}))
        for line in snap_r.splitlines():
            m = re.search(r'ref=([^\s\]]+)', line)
            if m and ("CLOSE MAP" in line or "BTN_CloseMap" in line):
                close_ref = m.group(1); break
        close_click_res = mcp("Click", {"ref": close_ref, "button": "left", "doubleClick": False})
        time.sleep(0.8)
    after_close_btn = pie_state()

    if obs_id:
        try: mcp("Unobserve", {"identifier": str(obs_id)})
        except Exception: pass

    wrpc("import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'")

    rep = {
        "vp_ref": vp_ref, "click_vp": click_vp,
        "before": before,
        "press_m_open": pk1, "after_open": after_open,
        "ft_ref": ft_ref, "ft_click": ft_click_res, "after_ft_click": after_ft_click,
        "poi_ref": poi_ref, "poi_hover": poi_hover_res,
        "press_m_close": pk2, "after_close": after_close,
        "press_m_reopen": pk3, "after_reopen": after_reopen,
        "close_ref": close_ref, "close_click": close_click_res, "after_close_btn": after_close_btn,
        "snap_vp_lines": [l.strip()[:140] for l in snap.splitlines() if "ref=" in l and ("size=" in l)][:35],
        "snap_map_lines": [l.strip()[:140] for l in snap_open.splitlines() if any(k in l for k in ("CLOSE MAP", "FAST TRAVEL", "TAMIL NADU", "ACTIVE:", "[R]", "[S]", "button"))][:20],
    }
    with open(r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c51_mkey_report.json", "w", encoding="utf-8") as f:
        json.dump(rep, f, indent=2, ensure_ascii=False)
    print(json.dumps({k: v for k, v in rep.items() if k not in ("snap_vp_lines", "snap_map_lines")}, indent=2))


if __name__ == "__main__":
    main()
