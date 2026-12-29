"""Stage 5H C6.1.2: Make BP_OpeningCinematic.SpawnIntroHUD reuse singleton
SubtitleWidget (WBP_DialogueSubtitle) and SkipWidget (WBP_SkipPrompt) instances
instead of creating new widgets on every Replay Intro.
Zero C++, preserves exact bilingual SetSubtitle line, Z-orders (8 and 30), and
existing intro cinematic sequences.
"""
import json
import unreal

# Reload cleanly from disk if a prior partial edit remained in memory
bp_pre = unreal.load_asset("/Game/TheWhisperingWilds/Cinematics/BP_OpeningCinematic")
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
g_pre = bel.find_graph(bp_pre, unreal.Name("SpawnIntroHUD"))
if len(list(bge.get_graph_editor(g_pre).list_all_nodes())) != 12:
    unreal.EditorLoadingAndSavingUtils.reload_packages(
        [bp_pre.get_outermost()],
        unreal.ReloadPackagesInteractionMode.ASSUME_POSITIVE,
    )
bp = unreal.load_asset("/Game/TheWhisperingWilds/Cinematics/BP_OpeningCinematic")
g = bel.find_graph(bp, unreal.Name("SpawnIntroHUD"))
assert g, "SpawnIntroHUD graph not found!"
ge = bge.get_graph_editor(g)


def pin(node, name, direction=None):
    for p in bel.list_all_pins(node):
        if str(p.get_pin_name()) != name:
            continue
        if direction and direction not in str(p.get_pin_direction()):
            continue
        return p
    return None


def find_node(name_exact):
    for n in ge.list_all_nodes():
        if n.get_name() == name_exact:
            return n
    return None


# Existing nodes verified from C6.1 T3D & BlueprintGraphEditor inspection:
# K2Node_FunctionEntry_0 -> (was CreateWidget_6)
# K2Node_CreateWidget_6 -> K2Node_MacroInstance_6 (IsValid) -> AddToViewport(13, Z=8) -> Set SubtitleWidget(6) -> SetSubtitle(14)
# SetSubtitle(14) -> (was CreateWidget_7)
# K2Node_CreateWidget_7 -> K2Node_MacroInstance_7 (IsValid) -> AddToViewport(15, Z=30) -> Set SkipWidget(7)
entry = find_node("K2Node_FunctionEntry_0")
cw_sub = find_node("K2Node_CreateWidget_6")
set_sub = find_node("K2Node_VariableSet_6")
call_set_subtitle = find_node("K2Node_CallFunction_14")
cw_skp = find_node("K2Node_CreateWidget_7")
assert all((entry, cw_sub, set_sub, call_set_subtitle, cw_skp)), "Expected SpawnIntroHUD nodes missing!"

# Guard against double-patching
if any("sub_reuse_guard" in str(n.get_name()) for n in ge.list_all_nodes()) or len(list(ge.list_all_nodes())) > 14:
    raise RuntimeError(f"SpawnIntroHUD already patched (nodes={len(list(ge.list_all_nodes()))})!")

IS_VALID_MACRO = "/Engine/EditorBlueprintResources/StandardMacros.StandardMacros:IsValid"
FN_IS_IN_VP = "/Script/UMG.Widget:IsInViewport"
FN_ADD_TO_VP = "/Script/UMG.UserWidget:AddToViewport"

# 1. Disconnect Entry.then -> CreateWidget_6 and SetSubtitle.then -> CreateWidget_7
#    Keep SetSubtitle.self connected to K2Node_Self_3 (it is BP_OpeningCinematic's own method!)
pin(entry, "then").break_pin_links()
pin(call_set_subtitle, "then").break_pin_links()

# 2. Subtitle singleton reuse branch:
#    Entry.then -> IsValid(Get SubtitleWidget)
#      Is Valid -> Branch(IsInViewport(Get SubtitleWidget))
#        True  -> SetSubtitle(self=Get SubtitleWidget)
#        False -> AddToViewport(Get SubtitleWidget, Z=8) -> SetSubtitle(self=Get SubtitleWidget)
#      Is Not Valid -> CreateWidget_6 ... -> Set SubtitleWidget -> SetSubtitle(self=Get SubtitleWidget)
get_sub_1 = ge.add_get_member_variable_node("SubtitleWidget")
mac_sub_valid = ge.add_macro_node(IS_VALID_MACRO)
fn_sub_invp = ge.add_call_function_node(FN_IS_IN_VP)
br_sub_invp = ge.add_branch_node()
fn_sub_add = ge.add_call_function_node(FN_ADD_TO_VP)

assert fn_sub_invp is not None, "Failed adding Widget:IsInViewport node!"
assert pin(entry, "then").try_create_connection(pin(mac_sub_valid, "exec"))
assert pin(get_sub_1, "SubtitleWidget").try_create_connection(pin(mac_sub_valid, "InputObject"))
assert pin(get_sub_1, "SubtitleWidget").try_create_connection(pin(fn_sub_invp, "self"))
assert pin(get_sub_1, "SubtitleWidget").try_create_connection(pin(fn_sub_add, "self"))
pin(fn_sub_add, "ZOrder").set_pin_value("8")

assert pin(mac_sub_valid, "Is Valid").try_create_connection(pin(br_sub_invp, "execute"))
assert pin(fn_sub_invp, "ReturnValue").try_create_connection(pin(br_sub_invp, "Condition"))
assert pin(br_sub_invp, "then").try_create_connection(pin(call_set_subtitle, "execute"))
assert pin(br_sub_invp, "else").try_create_connection(pin(fn_sub_add, "execute"))
assert pin(fn_sub_add, "then").try_create_connection(pin(call_set_subtitle, "execute"))

assert pin(mac_sub_valid, "Is Not Valid").try_create_connection(pin(cw_sub, "execute"))

# 3. SkipPrompt singleton reuse branch:
#    SetSubtitle.then -> IsValid(Get SkipWidget)
#      Is Valid -> Branch(IsInViewport(Get SkipWidget))
#        True  -> (done)
#        False -> AddToViewport(Get SkipWidget, Z=30)
#      Is Not Valid -> CreateWidget_7 ... -> AddToViewport(Z=30) -> Set SkipWidget
get_skp = ge.add_get_member_variable_node("SkipWidget")
mac_skp_valid = ge.add_macro_node(IS_VALID_MACRO)
fn_skp_invp = ge.add_call_function_node(FN_IS_IN_VP)
assert fn_skp_invp is not None, "Failed adding Widget:IsInViewport node for SkipWidget!"
br_skp_invp = ge.add_branch_node()
fn_skp_add = ge.add_call_function_node(FN_ADD_TO_VP)

assert pin(call_set_subtitle, "then").try_create_connection(pin(mac_skp_valid, "exec"))
assert pin(get_skp, "SkipWidget").try_create_connection(pin(mac_skp_valid, "InputObject"))
assert pin(get_skp, "SkipWidget").try_create_connection(pin(fn_skp_invp, "self"))
assert pin(get_skp, "SkipWidget").try_create_connection(pin(fn_skp_add, "self"))
pin(fn_skp_add, "ZOrder").set_pin_value("30")

assert pin(mac_skp_valid, "Is Valid").try_create_connection(pin(br_skp_invp, "execute"))
assert pin(fn_skp_invp, "ReturnValue").try_create_connection(pin(br_skp_invp, "Condition"))
assert pin(br_skp_invp, "else").try_create_connection(pin(fn_skp_add, "execute"))
assert pin(mac_skp_valid, "Is Not Valid").try_create_connection(pin(cw_skp, "execute"))

bp.modify()
bel.compile_blueprint(bp)

all_graphs = (getattr(bp, "ubergraph_pages", []) or []) + (getattr(bp, "function_graphs", []) or [])
errs = sum(len(list(bge.get_graph_editor(gr).list_nodes_with_errors())) for gr in all_graphs)
warns = sum(len(list(bge.get_graph_editor(gr).list_nodes_with_warnings())) for gr in all_graphs)
if errs > 0:
    details = []
    for gr in all_graphs:
        for en in bge.get_graph_editor(gr).list_nodes_with_errors():
            details.append(f"{gr.get_name()}:{en.get_name()}:{bel.get_node_title(en)}")
    raise RuntimeError(f"Compile errors after patch: {details}")

saved = unreal.EditorLoadingAndSavingUtils.save_packages([bp.get_outermost()], False)
result = json.dumps({
    "spawn_intro_nodes_after": len(list(ge.list_all_nodes())),
    "bp_errs": errs,
    "bp_warns": warns,
    "saved": bool(saved),
    "dirty_m": [str(x.get_name()) for x in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()],
    "dirty_c": [str(x.get_name()) for x in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()],
})
