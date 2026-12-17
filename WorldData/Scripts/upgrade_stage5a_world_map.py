"""Upgrade WBP_WorldMap & BP_WorldMapController for Stage 5A (Western Ghats + Tamil Nadu Atlas).

Runs externally against the live Unreal Editor via:
  1) WWRPC (Saved/WWRPC) for texture import & widget styling/slots, and
  2) Editor MCP (http://127.0.0.1:8000/mcp) for UMGToolSet widget creation/variable toggles
     and BlueprintTools graph DSL compilation.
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
    with urllib.request.urlopen(req, timeout=60) as resp:
        sid = resp.headers.get("Mcp-Session-Id")
        if sid:
            _headers["Mcp-Session-Id"] = sid
        body = resp.read().decode("utf-8")
        return json.loads(body) if body else {}


def mcp(toolset, tool, args):
    global _mcp_inited
    if not _mcp_inited:
        post_mcp({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "stage5a_map", "version": "1.0"}}})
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


def wrpc(code, timeout_sec=60):
    os.makedirs(RPC_DIR, exist_ok=True)
    req_id = uuid.uuid4().hex
    if os.path.exists(RES_PATH):
        os.remove(RES_PATH)
    tmp = CMD_PATH + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump({"id": req_id, "code": code}, f)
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
AT = "editor_toolset.toolsets.asset.AssetTools"

# =========================================================================
# PART 1: IMPORT T_TN_WorldMap_Atlas TEXTURE VIA WWRPC
# =========================================================================
print("[1/5] Importing T_TN_WorldMap_Atlas.png...", flush=True)
res_tex = wrpc("""
import unreal
tex_path = "/Game/TheWhisperingWilds/UI/T_TN_WorldMap_Atlas"
tex = unreal.load_asset(tex_path)
if not tex:
    task = unreal.AssetImportTask()
    task.filename = r"D:/TheWhisperingWilds/WorldData/Derived/T_TN_WorldMap_Atlas.png"
    task.destination_path = "/Game/TheWhisperingWilds/UI"
    task.destination_name = "T_TN_WorldMap_Atlas"
    task.automated = True
    task.replace_existing = True
    task.save = True
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    tex = unreal.load_asset(tex_path)
    if tex:
        tex.modify()
        tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_EDITOR_ICON)
        tex.set_editor_property("lod_group", unreal.TextureGroup.TEXTUREGROUP_UI)
        tex.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
        tex.set_editor_property("srgb", True)
        unreal.EditorAssetLibrary.save_loaded_asset(tex, False)
result = {"tex": tex.get_path_name() if tex else None}
""")
print("  Texture:", res_tex, flush=True)

# =========================================================================
# PART 2: ENSURE STAGE 5A WIDGETS EXIST & SET VARIABLE FLAGS VIA UMGToolSet
# =========================================================================
print("[2/5] Updating WBP_WorldMap widget tree via UMGToolSet...", flush=True)
info = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
existing_by_name = {w["widgetName"]: w for w in info["widgets"]}
root_ref = existing_by_name["RootCanvas"]["widget"]

new_pin_names = [
    "PIN_MudumalaiShola",
    "PIN_Doddabetta",
    "PIN_AvalancheHamlet",
    "PIN_CoonoorTea",
    "PIN_KallarWaterfall",
    "PIN_InsetAnamalai",
    "PIN_InsetPasumai",
]

for pname in new_pin_names:
    if pname not in existing_by_name:
        mcp(UMG, "AddWidget", {
            "widgetBlueprint": WBP_REF,
            "widgetClass": {"refPath": "/Script/UMG.TextBlock"},
            "widgetDisplayName": pname,
            "parentWidget": root_ref,
        })
        print(f"  Added widget: {pname}", flush=True)

# Re-query widgets and expose dynamic marker widgets as Blueprint variables
info2 = mcp(UMG, "GetWidgets", {"widgetBlueprint": WBP_REF})
by_name2 = {w["widgetName"]: w for w in info2["widgets"]}
for vname in ("PIN_PlayerMarker", "TXT_RegionStatus"):
    if not by_name2[vname]["bIsVariable"]:
        mcp(UMG, "ToggleWidgetAsVariable", {
            "widgetBlueprint": WBP_REF,
            "widget": by_name2[vname]["widget"],
            "bIsVariable": True,
        })
        print(f"  Exposed Blueprint variable: {vname}", flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})

# =========================================================================
# PART 3: STYLE FONTS, TEXTS, ANCHORS, MAP BRUSH & LOCKED FAST TRAVEL VIA WWRPC
# =========================================================================
print("[3/5] Styling Stage 5A pins, atlas brush, and Tamil headers...", flush=True)
res_style = wrpc("""
import unreal

wbp = unreal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldMap")
wt = unreal.find_object(wbp, "WidgetTree")
tex = unreal.load_asset("/Game/TheWhisperingWilds/UI/T_TN_WorldMap_Atlas")
roboto = unreal.load_asset("/Engine/EngineFonts/Roboto")
tamil_font = unreal.load_asset("/Game/TheWhisperingWilds/UI/Font_Tamil")

# 1. Bind atlas texture to Map_Frame cleanly
mf = unreal.find_object(wt, "Map_Frame")
if mf and tex:
    mf.modify()
    bg = mf.get_editor_property("background")
    bg.set_editor_property("resource_object", tex)
    bg.set_editor_property("draw_as", unreal.SlateBrushDrawType.IMAGE)
    bg.set_editor_property("tint_color", unreal.SlateColor(specified_color=unreal.LinearColor(1.0, 1.0, 1.0, 1.0)))
    mf.set_editor_property("background", bg)
    mf.set_editor_property("padding", unreal.Margin(0.0, 0.0, 0.0, 0.0))

def style_text(name, text, a_min, a_max, rgba, size, font_obj=None, auto_wrap=False):
    tb = unreal.find_object(wt, name)
    if not tb:
        return False
    tb.modify()
    tb.set_text(unreal.Text(text))
    tb.set_color_and_opacity(unreal.SlateColor(specified_color=unreal.LinearColor(*rgba)))
    tb.set_shadow_offset(unreal.Vector2D(1.5, 1.5))
    tb.set_shadow_color_and_opacity(unreal.LinearColor(0.0, 0.0, 0.0, 0.94))
    tb.set_auto_wrap_text(auto_wrap)
    fi = tb.get_editor_property("font")
    if font_obj:
        fi.set_editor_property("font_object", font_obj)
    fi.set_editor_property("size", float(size))
    tb.set_editor_property("font", fi)
    if tb.slot and isinstance(tb.slot, unreal.CanvasPanelSlot):
        tb.slot.set_anchors(unreal.Anchors(minimum=unreal.Vector2D(*a_min), maximum=unreal.Vector2D(*a_max)))
        tb.slot.set_offsets(unreal.Margin(0.0, 0.0, 0.0, 0.0))
        tb.slot.set_alignment(unreal.Vector2D(0.0, 0.0))
        tb.slot.set_z_order(10 if "PlayerMarker" in name else 4)
    return True

# Colors
C_WHITE   = (0.95, 0.96, 0.92, 1.0)
C_GOLD    = (1.00, 0.85, 0.30, 1.0)
C_TAMIL   = (0.92, 0.88, 0.62, 1.0)
C_WATER   = (0.45, 0.88, 1.00, 1.0)
C_WILD    = (0.58, 0.96, 0.64, 1.0)
C_TEA     = (0.68, 0.94, 0.48, 1.0)
C_FICT    = (1.00, 0.82, 0.45, 1.0)
C_MISSION = (1.00, 0.56, 0.24, 1.0)
C_PLAYER  = (0.20, 1.00, 0.55, 1.0)
C_TN_REAL = (0.76, 0.88, 0.84, 1.0)
C_ROAD    = (0.96, 0.78, 0.44, 1.0)

ok = {}
# Headers & Status & Legend
ok["HDR"] = style_text("TXT_MapHeader", "TAMIL NADU - WESTERN GHATS & STATE OVERVIEW (STAGE 5A)", (0.08, 0.065), (0.68, 0.11), C_GOLD, 18.0, roboto)
ok["HDR_TA"] = style_text("TXT_MapHeaderTA", "தமிழ்நாடு - மேற்குத் தொடர்ச்சி மலை மற்றும் மண்டல வரைபடம்", (0.08, 0.108), (0.68, 0.155), C_TAMIL, 14.0, tamil_font)
ok["STATUS"] = style_text("TXT_RegionStatus", "ACTIVE: TN_WESTERN_GHATS (COPERNICUS DEM 11.40 N, 76.70 E | 20.16 km) - Fast Travel Locked", (0.08, 0.89), (0.86, 0.94), C_WHITE, 12.5, roboto)
legend = (
    "TAMIL NADU WORLD KEY (STAGE 5A)\\n"
    "--------------------------------------\\n"
    "[ACTIVE] Western Ghats (20.16 km DEM)\\n"
    "[PLY] Player Position (Live Tracking)\\n"
    "[!] Mission: Anamalai Watchtower\\n"
    "[L] Landmarks: Pykara & Kallar Reservoirs,\\n"
    "    Doddabetta 2633m (REAL), Coonoor Falls\\n"
    "[W] Wildlife: Mudumalai Shola, Elephant\\n"
    "    Corridor, Hornbill & Nilgiri Tahr\\n"
    "[FICTIONAL] Avalanche Hamlet, Ooty Outpost,\\n"
    "    Pasumai Thadam (Game POIs)\\n"
    "[REAL TN] Chennai, Mamallapuram, Pichavaram,\\n"
    "    Kolli Hills, Cauvery Delta, Chettinad,\\n"
    "    Anamalai, Agasthyamalai\\n"
    "=== Ghat Highway  --- Shola/Forest Trail\\n"
    "~~~ Mountain Rivers & Waterfall Plunge"
)
ok["LEGEND"] = style_text("TXT_MapLegend", legend, (0.695, 0.165), (0.945, 0.685), C_WHITE, 11.5, roboto, auto_wrap=True)

# Left DEM Pins (aligned to Copernicus hillshade inside Map_Frame)
ok["LAKE"]      = style_text("PIN_LandmarkLake",    "[L] Pykara Reservoir (REAL)",          (0.125, 0.242), (0.285, 0.268), C_WATER,   10.0, roboto)
ok["MUDU"]      = style_text("PIN_MudumalaiShola",  "[W] Mudumalai Shola",                 (0.172, 0.292), (0.315, 0.318), C_WILD,    10.0, roboto)
ok["DODDA"]     = style_text("PIN_Doddabetta",      "^ Doddabetta Peak 2633m (REAL)",      (0.276, 0.370), (0.442, 0.396), C_GOLD,    10.0, roboto)
ok["OOTY"]      = style_text("PIN_LandmarkOutpost", "[L] Ooty Hub [FICTIONAL Outpost]",    (0.266, 0.516), (0.442, 0.542), C_FICT,    10.0, roboto)
ok["PLY"]       = style_text("PIN_PlayerMarker",    "[PLY] ARUN (YOU)",                    (0.242, 0.482), (0.402, 0.508), C_PLAYER,  11.0, roboto)
ok["COONOOR"]   = style_text("PIN_CoonoorTea",      "[L] Coonoor Tea Terraces",            (0.292, 0.618), (0.444, 0.644), C_TEA,     10.0, roboto)
ok["AVALANCHE"] = style_text("PIN_AvalancheHamlet", "[L] Avalanche Hamlet [FICTIONAL]",    (0.222, 0.678), (0.395, 0.704), C_FICT,    10.0, roboto)
ok["MISSION"]   = style_text("PIN_MissionMarker",   "[!] Mission: Anamalai Watchtower",    (0.102, 0.720), (0.285, 0.746), C_MISSION, 10.0, roboto)
ok["KALLAR"]    = style_text("PIN_KallarWaterfall", "[L] Kallar Waterfall & Pool",         (0.250, 0.778), (0.442, 0.804), C_WATER,   10.0, roboto)
ok["ROAD"]      = style_text("ROAD_CorridorLine",   "=== Ghat Highway  --- Forest Trails  ~~~ Mountain Rivers ===", (0.102, 0.842), (0.448, 0.868), C_ROAD, 9.5, roboto)

# Right Tamil Nadu State Inset Pins
ok["CHENNAI"]  = style_text("PIN_Chennai",        "[REAL] Chennai",               (0.566, 0.242), (0.676, 0.266), C_TN_REAL, 9.5, roboto)
ok["MAMA"]     = style_text("PIN_Mamallapuram",   "[REAL] Mamallapuram",          (0.556, 0.296), (0.676, 0.320), C_TN_REAL, 9.5, roboto)
ok["WG_INSET"] = style_text("PIN_Nilgiris",       "[*] WESTERN GHATS (ACTIVE)",   (0.464, 0.376), (0.625, 0.402), C_GOLD,    9.5, roboto)
ok["KOLLI"]    = style_text("PIN_KolliHills",     "[REAL] Kolli Hills",           (0.496, 0.428), (0.618, 0.452), C_TN_REAL, 9.5, roboto)
ok["PASUMAI"]  = style_text("PIN_InsetPasumai",   "[FICTIONAL] Pasumai",          (0.464, 0.462), (0.605, 0.486), C_FICT,    9.5, roboto)
ok["PICHA"]    = style_text("PIN_Pichavaram",     "[REAL] Pichavaram",            (0.552, 0.490), (0.676, 0.514), C_TN_REAL, 9.5, roboto)
ok["ANAMALAI"] = style_text("PIN_InsetAnamalai",  "[REAL] Anamalai",              (0.468, 0.526), (0.585, 0.550), C_TN_REAL, 9.5, roboto)
ok["DELTA"]    = style_text("PIN_Delta",          "[REAL] Cauvery Delta",         (0.522, 0.558), (0.670, 0.582), C_TN_REAL, 9.5, roboto)
ok["CHETT"]    = style_text("PIN_Chettinad",      "[REAL] Chettinad",             (0.502, 0.628), (0.642, 0.652), C_TN_REAL, 9.5, roboto)
ok["AGAST"]    = style_text("PIN_Agasthyamalai",  "[REAL] Agasthyamalai",         (0.478, 0.742), (0.635, 0.766), C_TN_REAL, 9.5, roboto)

# Keep Fast Travel STRICTLY locked
btn_ft = unreal.find_object(wt, "BTN_FastTravelLocked")
lbl_ft = unreal.find_object(wt, "LBL_FastTravelLocked")
if btn_ft:
    btn_ft.modify()
    btn_ft.set_is_enabled(False)
if lbl_ft:
    style_text("LBL_FastTravelLocked", "FAST TRAVEL: DISABLED (Unlocked in Future Gameplay / Save Stages)", (0.695, 0.695), (0.945, 0.755), (0.85, 0.65, 0.55, 1.0), 11.0, roboto, auto_wrap=True)

unreal.BlueprintEditorLibrary.compile_blueprint(wbp)
unreal.EditorAssetLibrary.save_loaded_asset(wbp, False)
result = {"styled_count": sum(1 for v in ok.values() if v), "failed": [k for k, v in ok.items() if not v], "ft_enabled": btn_ft.get_is_enabled() if btn_ft else None}
""")
print("  Style result:", res_style, flush=True)

# =========================================================================
# PART 4: ADD CachedPlayerLoc VAR & WIRE UpdatePlayerMarker IN WBP_WorldMap
# =========================================================================
print("[4/5] Wiring live player tracking & coordinate status in WBP_WorldMap...", flush=True)
existing_vars = set(mcp(BP, "list_variables", {"blueprint": WBP_REF}) or [])
if "CachedPlayerLoc" not in existing_vars:
    mcp(BP, "add_struct_variable", {
        "blueprint": WBP_REF,
        "name": "CachedPlayerLoc",
        "struct_type": {"refPath": "/Script/CoreUObject.Vector"},
    })
    print("  Added CachedPlayerLoc struct variable", flush=True)

wbp_funcs = {f["name"] for f in (mcp(BP, "list_functions", {"blueprint": WBP_REF}) or [])}
for fn_name in ("RefreshPlayerLocation", "UpdatePlayerMarker"):
    if fn_name not in wbp_funcs:
        mcp(BP, "add_function_graph", {"blueprint": WBP_REF, "graph_name": fn_name})
        print(f"  Created {fn_name} function graph", flush=True)

refresh_fn_dsl = """
(fn RefreshPlayerLocation ()
  (bind _pawn (Game|GetPlayerPawn 0))
  (Utilities|IsValid _pawn
    (:"Is Valid"
      (Variables|Default|SetCachedPlayerLoc (Transformation|GetActorLocation :self _pawn)))
    (:"Is Not Valid"
      (bind _pcm (Game|GetPlayerCameraManager 0))
      (Utilities|IsValid _pcm
        (:"Is Valid"
          (Variables|Default|SetCachedPlayerLoc (Camera|GetCameraLocation :self _pcm)))
        (:"Is Not Valid")))))
""".strip()

mcp(BP, "write_graph_dsl", {
    "graph": {"refPath": f"{WBP}:RefreshPlayerLocation"},
    "code": refresh_fn_dsl,
})
print("  Wrote RefreshPlayerLocation DSL", flush=True)

update_fn_dsl = """
(fn UpdatePlayerMarker ()
  (CallFunction|RefreshPlayerLocation)
  (bind _lvl (Game|GetCurrentLevelName true))
  (bind _isTest (Utilities|String|EqualExactly(String) _lvl "L_TN_TestRegion_Nilgiris"))
  (bind _halfExt (select _isTest 403200.0 1008000.0))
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
  (bind _reg (select _isTest "TN_NILGIRIS (8.06 km Stage 4)" "TN_WESTERN_GHATS (20.16 km REAL DEM)"))
  (bind _s1 (Utilities|String|Append "ACTIVE: " _reg))
  (bind _s2 (Utilities|String|Append _s1 " | Pos (m): X="))
  (bind _s3 (Utilities|String|Append _s2 _xm))
  (bind _s4 (Utilities|String|Append _s3 ", Y="))
  (bind _s5 (Utilities|String|Append _s4 _ym))
  (bind _s6 (Utilities|String|Append _s5 ", Elev="))
  (bind _s7 (Utilities|String|Append _s6 _zm))
  (bind _s8 (Utilities|String|Append _s7 "m | Fast Travel Locked"))
  (Widget|SetText(Text) :self (Variables|WBP_WorldMap|GetTXT_RegionStatus) :InText (Utilities|Text|ToText(String) _s8)))
""".strip()

mcp(BP, "write_graph_dsl", {
    "graph": {"refPath": f"{WBP}:UpdatePlayerMarker"},
    "code": update_fn_dsl,
})
print("  Wrote UpdatePlayerMarker DSL", flush=True)

wbp_eg_dsl = """
(event UserInterface|EventPreConstruct (IsDesignTime))

(event UserInterface|EventConstruct
  (CallFunction|UpdatePlayerMarker))

(event UserInterface|EventTick (MyGeometry InDeltaTime)
  (CallFunction|UpdatePlayerMarker))

(event OnClicked(BTN_CloseMap)
  (Widget|RemoveFromParent self))
""".strip()

mcp(BP, "write_graph_dsl", {
    "graph": {"refPath": f"{WBP}:EventGraph"},
    "code": wbp_eg_dsl,
})
print("  Wrote WBP_WorldMap EventGraph DSL", flush=True)

mcp(UMG, "CompileWidgetBlueprint", {"widgetBlueprint": WBP_REF})
mcp(BP, "compile_blueprint", {"blueprint": WBP_REF})

# =========================================================================
# PART 5: FIX BP_WorldMapController 'M' KEY INPUT & SAVE UI ASSETS
# =========================================================================
print("[5/5] Verifying BP_WorldMapController M-key binding & saving assets...", flush=True)
WMC = "/Game/TheWhisperingWilds/UI/BP_WorldMapController.BP_WorldMapController"
wmc_dsl = """
(event EventBeginPlay)

(event Collision|EventActorBeginOverlap (OtherActor))

(event EventTick (DeltaSeconds)
  (bind _pc (Game|GetPlayerController 0))
  (Utilities|IsValid _pc
    (:"Is Valid"
      (if (Game|Player|WasInputKeyJustPressed _pc "(KeyName=\\"M\\")")
        (CallFunction|ToggleWorldMap)))))
""".strip()

# Try setting clean FKey via WWRPC on WasInputKeyJustPressed directly so pin serializes exact KeyName="M"
res_wmc = wrpc("""
import unreal
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
pinlib = unreal.BlueprintGraphPinLibrary
ctrl = unreal.load_asset("/Game/TheWhisperingWilds/UI/BP_WorldMapController")
ceg = bel.find_event_graph(ctrl)
cge = bge.get_graph_editor(ceg)
key_after = None
for n in cge.list_all_nodes():
    if "WasInputKey" in str(bel.get_node_title(n)):
        for p in bel.list_input_pins(n):
            if str(pinlib.get_pin_name(p)) == "Key":
                pinlib.set_pin_value(p, "M")
                key_after = pinlib.get_pin_value(p)
bel.compile_blueprint(ctrl)
errs = [str(e) for e in cge.list_nodes_with_errors()]
warns = [str(w) for w in cge.list_nodes_with_warnings()]

wbp = unreal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldMap")
eg = bel.find_event_graph(wbp)
ge = bge.get_graph_editor(eg)
ufn = bel.find_graph(wbp, unreal.Name("UpdatePlayerMarker"))
uge = bge.get_graph_editor(ufn)
wbp_errs = [str(e) for e in ge.list_nodes_with_errors()] + ([str(e) for e in uge.list_nodes_with_errors()] if uge else [])
wbp_warns = [str(w) for w in ge.list_nodes_with_warnings()] + ([str(w) for w in uge.list_nodes_with_warnings()] if uge else [])

saved = unreal.EditorLoadingAndSavingUtils.save_packages([ctrl.get_outermost(), wbp.get_outermost()], False)
result = {"wmc_key_after": key_after, "wmc_errs": errs, "wmc_warns": warns, "wbp_errs": wbp_errs, "wbp_warns": wbp_warns, "saved": saved}
""")
print("  Compile & save check:", res_wmc, flush=True)
