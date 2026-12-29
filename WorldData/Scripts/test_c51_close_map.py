import json, re, subprocess, time, urllib.request

URL = "http://127.0.0.1:8000/mcp"
h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=h, method="POST")
    with urllib.request.urlopen(req, timeout=30) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid:
            h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c51close", "version": "1"}}})
try:
    post({"jsonrpc": "2.0", "method": "notifications/initialized"})
except Exception:
    pass


def call(t, a):
    r = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": "SlateInspectorToolset.SlateInspectorToolset", "tool_name": t, "arguments": a}}})
    return json.loads(r["result"]["content"][0]["text"])["returnValue"]


def grab(path):
    ps = f'''
Add-Type -TypeDefinition @"
using System; using System.Drawing; using System.Runtime.InteropServices;
public class GC51d {{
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
[GC51d]::G($p.MainWindowHandle, "{path}")
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps], check=False)


# Clean stale observers first
for ob in (call("ListObservers", {}) or []):
    if isinstance(ob, dict) and ob.get("identifier"):
        try: call("Unobserve", {"identifier": ob["identifier"]})
        except Exception: pass

oid = call("Observe", {"ref": "w1", "maxDepth": 60})
time.sleep(0.8)
# Start PIE via wrpc
subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", r"D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1", "-TimeoutSec", "30", "-Code", "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='b'"], check=False)
time.sleep(5)
# Focus PIE viewport
sn0 = str(call("Snapshot", {"ref": "", "maxDepth": 60, "bIncludeSourceLocations": False}))
best = (0, None)
for l in sn0.splitlines():
    m = re.search(r"\[pos=(\d+),(\d+)\s+size=(\d+),(\d+)\]\s+\[ref=([^\]]+)\]", l)
    if not m: continue
    w, hh, rf = int(m.group(3)), int(m.group(4)), m.group(5)
    if rf in ("w1", "sp1", "i1", "i2", "i3") or w >= 1300: continue
    if ("image" in l.lower() or "viewport" in l.lower() or "canvas" in l.lower()) and w >= 500 and hh >= 250 and w * hh > best[0]:
        best = (w * hh, rf)
if best[1]:
    call("Click", {"ref": best[1], "button": "left", "doubleClick": False})
    time.sleep(0.4)
    call("Click", {"ref": best[1], "button": "left", "doubleClick": False})
    time.sleep(0.4)

# Open via real Slate M key
call("PressKey", {"key": "M"})
time.sleep(1.0)
print("OPENED_BY_M:", call("WaitFor", {"text": "CLOSE MAP", "textGone": ""}))
# Hover restricted POI / capture live tooltip if available
sn = str(call("Snapshot", {"ref": "", "maxDepth": 60, "bIncludeSourceLocations": False}))
btn_ref = None
for l in sn.splitlines():
    if l.strip().startswith('button "CLOSE MAP"'):
        m = re.search(r"\[ref=([^\]]+)\]", l)
        if m: btn_ref = m.group(1); break
print("CLOSE_BTN_REF:", btn_ref)
if btn_ref:
    print("CLICK_BTN:", call("Click", {"ref": btn_ref, "button": "left", "doubleClick": False}))
    time.sleep(0.8)
    closed_btn = call("WaitFor", {"text": "", "textGone": "CLOSE MAP"})
    print("CLOSED_BY_BTN:", closed_btn)
    if not closed_btn:
        call("PressKey", {"key": "M"})
        time.sleep(0.8)
        print("CLOSED_BY_M_FALLBACK:", call("WaitFor", {"text": "", "textGone": "CLOSE MAP"}))
else:
    call("PressKey", {"key": "M"})
    time.sleep(0.8)
    print("CLOSED_BY_M:", call("WaitFor", {"text": "", "textGone": "CLOSE MAP"}))

grab(r"D:\TheWhisperingWilds\Docs\World\Screenshots\s5h_c51_08_mkey_map_closed.png")
try: call("Unobserve", {"identifier": oid})
except Exception: pass
subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", r"D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1", "-TimeoutSec", "30", "-Code", "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='e'"], check=False)
print("DONE")
