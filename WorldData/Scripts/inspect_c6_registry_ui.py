"""Stage 5H C6.1: Read-only audit of DA_WorldRegionRegistry, DA_Region_Agasthyamalai,
DA_Region_Agasthyamalai_KMTR, DA_Region_ShevaroyHills, BP_TWW_GameInstance, and WBP_WorldRegionSelect.
"""
import json, unreal


def _sp(obj, name):
    try:
        v = obj.get_editor_property(name)
        if v is None:
            return None
        if isinstance(v, (bool, int, float, str)):
            return v
        if hasattr(v, "get_path_name"):
            return v.get_path_name()
        return str(v)
    except Exception:
        return None


def dump_da(path):
    a = unreal.EditorAssetLibrary.load_asset(path)
    if not a:
        return None
    d = {"path": a.get_path_name(), "class": a.get_class().get_name()}
    for pn in dir(a):
        if pn.startswith("_") or pn in ("call_method", "cast", "get_class", "get_default_object", "get_editor_property", "get_fname", "get_full_name", "get_name", "get_outer", "get_outermost", "get_package", "get_path_name", "get_typed_outer", "get_world", "is_package_external", "modify", "rename", "reset_editor_property", "set_editor_properties", "set_editor_property", "static_class", "acquire_editor_element_handle", "get_editor_property_names"):
            continue
        v = _sp(a, pn)
        if v is not None and not str(v).startswith("<bound"):
            d[pn] = v
    return d


def main():
    eal = unreal.EditorAssetLibrary
    reg = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry")
    reg_info = {"loaded": bool(reg), "class": reg.get_class().get_name() if reg else None, "props": {}}
    if reg:
        for pn in ("Regions", "regions", "AllRegions", "RegionList", "Entries"):
            try:
                v = reg.get_editor_property(pn)
                if v is not None:
                    reg_info["props"][pn] = [str(x.get_path_name() if hasattr(x, "get_path_name") else x) for x in v]
            except Exception:
                pass
        # Brute-list array props
        for pn in dir(reg):
            if pn.startswith("_"): continue
            try:
                v = reg.get_editor_property(pn)
                if isinstance(v, unreal.Array):
                    reg_info["props"][pn] = [str(x.get_path_name() if hasattr(x, "get_path_name") else x) for x in v]
            except Exception:
                pass

    # Check all DA_Region_* assets
    all_das = {}
    for nm in sorted(eal.list_assets("/Game/TheWhisperingWilds/World/Data", recursive=False)):
        base = nm.split("/")[-1].split(".")[0]
        if base.startswith("DA_Region_"):
            da = eal.load_asset(nm.split(".")[0])
            if da:
                all_das[base] = {
                    "id": _sp(da, "RegionId"),
                    "name": _sp(da, "DisplayName"),
                    "ta": _sp(da, "TamilName"),
                    "map": _sp(da, "MapAsset") or _sp(da, "LevelAsset") or _sp(da, "MapPath") or _sp(da, "TargetMap"),
                    "status": _sp(da, "PlayabilityStatus") or _sp(da, "Status"),
                    "playable": _sp(da, "bIsPlayable") if _sp(da, "bIsPlayable") is not None else _sp(da, "IsPlayable"),
                    "extent_km": _sp(da, "ExtentKm"),
                    "atlas": _sp(da, "AtlasTexture") or _sp(da, "WorldMapAtlas") or _sp(da, "ThumbnailTexture"),
                }

    # Dump full details of the 2 Agasthyamalai DAs + ShevaroyHills DA
    agy_8 = dump_da("/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai")
    agy_kmtr = dump_da("/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR")
    shv = dump_da("/Game/TheWhisperingWilds/World/Data/DA_Region_ShevaroyHills")

    # Inspect WBP_WorldRegionSelect widgets
    wbp_rs = eal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldRegionSelect")
    wt = unreal.find_object(wbp_rs, "WidgetTree") if wbp_rs else None
    widgets = []
    if wt:
        for nm in ("BTN_Agasthyamalai", "BTN_ShevaroyHills", "BTN_JavadiHills", "TXT_Counts", "TXT_Summary", "TXT_PlayableCount", "ScrollBox_Regions"):
            w = unreal.find_object(wt, nm)
            if w:
                widgets.append({"n": nm, "c": w.get_class().get_name()})
        # Walk all children
        rc = unreal.find_object(wt, "RootCanvas")
        def walk(p, depth=0):
            if depth > 6 or not hasattr(p, "get_children_count"): return
            for i in range(p.get_children_count()):
                ch = p.get_child_at(i)
                if not ch: continue
                nm = ch.get_name()
                txt = str(ch.get_text())[:45] if hasattr(ch, "get_text") else ""
                if any(k in nm for k in ("Agasth", "AGY", "Shev", "SHV", "Count", "Summary", "Header", "Card", "Region", "Btn", "BTN", "List", "Scroll", "Grid", "Detail", "Play", "Launch", "Status", "Title", "Thumb", "Atlas", "Desc", "Tamil")):
                    widgets.append({"d": depth, "n": nm, "c": ch.get_class().get_name(), "t": txt})
                walk(ch, depth + 1)
        if rc:
            walk(rc)

    # Check BP_TWW_GameInstance functions
    gi = eal.load_asset("/Game/TheWhisperingWilds/Core/BP_TWW_GameInstance")
    gi_props = []
    if gi:
        cdo = unreal.get_default_object(gi.generated_class())
        for pn in dir(cdo):
            if any(k in pn.lower() for k in ("region", "level", "save", "slot", "playable", "map", "intro", "continue")):
                if not pn.startswith("_"):
                    gi_props.append({pn: _sp(cdo, pn)})

    out = {"registry": reg_info, "all_das": all_das, "agy_8km": agy_8, "agy_kmtr": agy_kmtr, "shv": shv, "rs_widgets": widgets[:120], "gi_props": gi_props}
    with open(r"D:\TheWhisperingWilds\Saved\WWRPC\c6_inspect.json", "w", encoding="utf-8") as f:
        json.dump(out, f, indent=2, ensure_ascii=False)
    return {"reg_props": list(reg_info["props"].keys()), "das": len(all_das), "rs_widgets": len(widgets), "gi_props": len(gi_props)}


result = main()
