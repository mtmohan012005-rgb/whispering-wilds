"""Patch ONLY OnClicked(BTN_Reg_AGS) -> ApplySelection input pins in-place!
Preserves Construct, BTN_Launch, BTN_Back, and all 14 other region buttons untouched.
"""
import unreal

wbp = unreal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect")
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
eg = bel.find_graph(wbp, unreal.Name("EventGraph"))
ge = bge.get_graph_editor(eg)

# Find the ApplySelection call node whose 'Rid' pin equals 'TN_AGASTHYAMALAI'
target = None
for n in ge.list_all_nodes():
    title = str(bel.get_node_title(n))
    if "ApplySelection" in title or "Apply Selection" in title:
        for p in bel.list_all_pins(n):
            if str(p.get_pin_name()) == "Rid" and str(p.get_pin_value()) == "TN_AGASTHYAMALAI":
                target = n
                break
    if target:
        break

assert target is not None, "Could not find TN_AGASTHYAMALAI ApplySelection node!"

NEW_VALS = {
    "Rid": "TN_AGASTHYAMALAI_KMTR",
    "NameEN": "Agasthyamalai & KMTR",
    "NameTA": "\u0b85\u0b95\u0ba4\u0bcd\u0ba4\u0bbf\u0baf\u0bae\u0bb2\u0bc8 & \u0b95\u0bb3\u0b95\u0bcd\u0b95\u0bbe\u0b9f\u0bc1 \u0bae\u0bc1\u0ba3\u0bcd\u0b9f\u0ba8\u0bcd\u0ba4\u0bc1\u0bb1\u0bc8",
    "Badge": "PLAYABLE (Stage 5H)  |  REAL terrain / FICTIONAL checkpost",
    "Meta": "32.26 km x 32.26 km | 50-1,819 m | Copernicus GLO-30",
    "Desc": "Southern Western Ghats rainforest & KMTR corridor covering Papanasam, Karaiyar Upper Dam, Manimuthar, Agasthyar Falls, shola ridges & restricted core zones.",
    "LevelPath": "/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai",
    "bPlayable": "true",
    "ThumbIdx": "6",
}

updated = {}
for p in bel.list_all_pins(target):
    nm = str(p.get_pin_name())
    if nm in NEW_VALS:
        p.set_pin_value(NEW_VALS[nm])
        updated[nm] = str(p.get_pin_value())

bel.compile_blueprint(wbp)
e = sum(len(list(bge.get_graph_editor(g).list_nodes_with_errors())) for g in (getattr(wbp, "ubergraph_pages", []) or []) + (getattr(wbp, "function_graphs", []) or []))
w = sum(len(list(bge.get_graph_editor(g).list_nodes_with_warnings())) for g in (getattr(wbp, "ubergraph_pages", []) or []) + (getattr(wbp, "function_graphs", []) or []))
ok = unreal.EditorLoadingAndSavingUtils.save_packages([wbp.get_outermost()], False)
d = [len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()), len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())]
result = {"updated": updated, "rs_errs": e, "rs_warns": w, "saved": bool(ok), "dirty": d}
