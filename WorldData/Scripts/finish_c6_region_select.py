"""Finish WBP_WorldRegionSelect ApplyThumb & OnClicked(BTN_Reg_AGS) and save."""
import json, os, re, time, urllib.request, uuid

URL = "http://127.0.0.1:8000/mcp"
RPC_DIR = r"D:\TheWhisperingWilds\Saved\WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")
BP = "editor_toolset.toolsets.blueprint.BlueprintTools"
UMG = "UMGToolSet.UMGToolSet"
RS = "/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect.WBP_WorldRegionSelect"
h = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
inited = False


def post(p):
    req = urllib.request.Request(URL, data=json.dumps(p).encode("utf-8"), headers=h, method="POST")
    with urllib.request.urlopen(req, timeout=180) as r:
        sid = r.headers.get("Mcp-Session-Id")
        if sid:
            h["Mcp-Session-Id"] = sid
        b = r.read().decode("utf-8")
        return json.loads(b) if b else {}


def mcp(ts, tn, a):
    global inited
    if not inited:
        post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "c6f", "version": "1"}}})
        try: post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        except Exception: pass
        inited = True
    r = post({"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "call_tool", "arguments": {"toolset_name": ts, "tool_name": tn, "arguments": a}}})
    txt = r["result"]["content"][0]["text"]
    if r["result"].get("isError"):
        raise RuntimeError(txt)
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
                    raise RuntimeError(d.get("error"))
                return d.get("result")
    raise TimeoutError("WWRPC timeout")


thumb_dsl = """(fn ApplyThumb (ThumbIdx)
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_WG) :bShow (== ThumbIdx 0))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_ANM) :bShow (== ThumbIdx 1))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_KHL) :bShow (== ThumbIdx 2))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_PCM) :bShow (== ThumbIdx 3))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_KAL) :bShow (== ThumbIdx 4))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_JVD) :bShow (== ThumbIdx 5))
  (CallFunction|SetWidgetVis :W (Variables|WBP_WorldRegionSelect|GetIMG_Thumb_AGY) :bShow (== ThumbIdx 6)))"""
mcp(BP, "write_graph_dsl", {"graph": {"refPath": RS + ":ApplyThumb"}, "code": thumb_dsl})
print("APPLY_THUMB_OK", flush=True)

eg_txt = open(os.path.join(RPC_DIR, "rs_eg.dsl"), "r", encoding="utf-8").read()
old_pat = r"\(event OnClicked\(BTN_Reg_AGS\)\s*\(CallFunction\|ApplySelection[^\n]+\)\)"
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
assert n_rep == 1, f"Match count {n_rep}"
mcp(BP, "write_graph_dsl", {"graph": {"refPath": RS + ":EventGraph"}, "code": eg_new})
print("EVENT_GRAPH_OK", flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": {"refPath": RS}})
mcp(BP, "compile_blueprint", {"blueprint": {"refPath": RS}})
r = wrpc(r"""
import unreal
wbp = unreal.load_asset('/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect')
bge = unreal.BlueprintGraphEditor
e = sum(len(list(bge.get_graph_editor(g).list_nodes_with_errors())) for g in (getattr(wbp, 'ubergraph_pages', []) or []) + (getattr(wbp, 'function_graphs', []) or []))
w = sum(len(list(bge.get_graph_editor(g).list_nodes_with_warnings())) for g in (getattr(wbp, 'ubergraph_pages', []) or []) + (getattr(wbp, 'function_graphs', []) or []))
ok = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
d = [len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()), len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())]
result = {'rs_errs': e, 'rs_warns': w, 'saved': bool(ok), 'dirty': d}
""")
print("FINAL_RS:", r, flush=True)
