"""Create BP_WG_WeatherFX (RainSheet Niagara follower + Thunderstorm Lightning Flash) and spawn in L_TN_WesternGhats."""

import unreal

eal = unreal.EditorAssetLibrary
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
pinlib = unreal.BlueprintGraphPinLibrary
sds = unreal.get_engine_subsystem(unreal.SubobjectDataSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

ENV_DIR = "/Game/TheWhisperingWilds/World/Environment"
BP_PATH = f"{ENV_DIR}/BP_WG_WeatherFX"

# Require PIE stopped beforehand (editor_request_end_play is async across ticks)
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    raise RuntimeError("PIE is still running; stop PIE before rebuilding BP_WG_WeatherFX")

# Load existing BP cleanly or create fresh; clear only non-Event nodes before re-wiring
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label() == "Env_WeatherFX_WG":
        unreal.EditorLevelLibrary.destroy_actor(a)

if eal.does_asset_exist(BP_PATH):
    bp = unreal.load_asset(BP_PATH)
    eg_old = bel.find_event_graph(bp)
    ge_old = bge.get_graph_editor(eg_old)
    non_ev = [n for n in ge_old.list_all_nodes() if n.get_class().get_name() != "K2Node_Event"]
    if non_ev:
        ge_old.remove_nodes(non_ev)
else:
    bp = bel.create_blueprint_asset_with_parent(BP_PATH, unreal.Actor)
    handles = sds.k2_gather_subobject_data_for_blueprint(bp)
    root_h = handles[0] if handles else unreal.SubobjectDataHandle()
    p_root = unreal.AddNewSubobjectParams(); p_root.blueprint_context = bp; p_root.new_class = unreal.SceneComponent; p_root.parent_handle = root_h
    scene_h, _ = sds.add_new_subobject(p_root)

    p_rain = unreal.AddNewSubobjectParams(); p_rain.blueprint_context = bp; p_rain.new_class = unreal.NiagaraComponent; p_rain.parent_handle = scene_h
    rain_h, _ = sds.add_new_subobject(p_rain)
    sds.rename_subobject(rain_h, unreal.Text("RainSheetComp"))

    p_lt = unreal.AddNewSubobjectParams(); p_lt.blueprint_context = bp; p_lt.new_class = unreal.PointLightComponent; p_lt.parent_handle = scene_h
    lt_h, _ = sds.add_new_subobject(p_lt)
    sds.rename_subobject(lt_h, unreal.Text("LightningFlashLight"))

# 2. Member variables: WeatherDirectorRef (BP_WeatherDirector), EnvMPC (MaterialParameterCollection)
wd_bp = unreal.load_asset(f"{ENV_DIR}/BP_WeatherDirector")
wd_pin_t = bel.get_object_reference_type(wd_bp.generated_class())
mpc_pin_t = bel.get_object_reference_type(unreal.MaterialParameterCollection)
existing_vars = set(str(v) for v in bel.list_member_variable_names(bp))
if "WeatherDirectorRef" not in existing_vars:
    bel.add_member_variable(bp, unreal.Name("WeatherDirectorRef"), wd_pin_t)
    bel.set_blueprint_variable_instance_editable(bp, unreal.Name("WeatherDirectorRef"), True)
if "EnvMPC" not in existing_vars:
    bel.add_member_variable(bp, unreal.Name("EnvMPC"), mpc_pin_t)
    bel.set_blueprint_variable_instance_editable(bp, unreal.Name("EnvMPC"), True)

bel.compile_blueprint(bp)

# Configure component defaults on CDO cleanly
ns_rain = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_RainSheet")
mpc_env = unreal.load_asset(f"{ENV_DIR}/MPC_Environment")
cdo = unreal.get_default_object(bp.generated_class())
cdo.set_editor_property("EnvMPC", mpc_env)
for nc in cdo.get_components_by_class(unreal.NiagaraComponent):
    if ns_rain:
        nc.set_asset(ns_rain)
    nc.set_relative_location(unreal.Vector(0.0, 0.0, 680.0), False, True)
    nc.set_relative_rotation(unreal.Rotator(pitch=180.0, yaw=0.0, roll=0.0), False, True)
    nc.set_relative_scale3d(unreal.Vector(5.0, 5.0, 2.2))
    nc.set_visibility(False)
for plc in cdo.get_components_by_class(unreal.PointLightComponent):
    plc.set_relative_location(unreal.Vector(0.0, 0.0, 2600.0), False, True)
    plc.set_editor_property("intensity", 0.0)
    plc.set_editor_property("attenuation_radius", 220000.0)
    plc.set_cast_shadows(False)
    plc.set_light_color(unreal.LinearColor(0.76, 0.88, 1.0, 1.0))

# 3. Wire EventGraph -> Event Tick:
#    a) K2_SetActorLocation(GetPlayerCameraManager(0).GetCameraLocation())
#    b) RainVal = GetScalarParameterValue(EnvMPC, "RainIntensity"); RainSheetComp.SetVisibility(RainVal > 0.12)
#    c) Branch(WeatherDirectorRef.WeatherState == 4) -> LightningFlashLight.SetIntensity(ThunderPulse * 200000) else SetIntensity(0)
eg = bel.find_event_graph(bp)
ge = bge.get_graph_editor(eg)

def pin(node, pname):
    for p in bel.list_input_pins(node) + bel.list_output_pins(node):
        if str(pinlib.get_pin_name(p)) == pname:
            return p
    return None

wire_log = []
def wire(pa, pb, tag=""):
    if pa and pb:
        ok = pinlib.try_create_connection(pa, pb)
        wire_log.append((tag, bool(ok)))
        return ok
    wire_log.append((tag, f"MISSING({pa is not None},{pb is not None})"))
    return False

ev_tick = next((n for n in ge.list_all_nodes() if "Tick" in str(bel.get_node_title(n))), None)

wd_class_path = wd_bp.generated_class().get_path_name()

n_pcm = ge.add_call_function_node("/Script/Engine.GameplayStatics:GetPlayerCameraManager")
n_pcm_valid = ge.add_call_function_node("/Script/Engine.KismetSystemLibrary:IsValid")
n_br_pcm = ge.add_branch_node()
n_camloc = ge.add_call_function_node("/Script/Engine.PlayerCameraManager:GetCameraLocation")
n_setloc = ge.add_call_function_node("/Script/Engine.Actor:K2_SetActorLocation")

n_mpc_get = ge.add_get_member_variable_node(unreal.Name("EnvMPC"))
n_rain_val = ge.add_call_function_node("/Script/Engine.KismetMaterialLibrary:GetScalarParameterValue")
if pin(n_rain_val, "ParameterName"):
    pinlib.set_pin_value(pin(n_rain_val, "ParameterName"), "RainIntensity")
n_gt = ge.add_call_function_node("/Script/Engine.KismetMathLibrary:Greater_DoubleDouble")
n_rain_var = ge.add_get_member_variable_node(unreal.Name("RainSheetComp"))
n_setvis = ge.add_call_function_node("/Script/Engine.SceneComponent:SetVisibility")

n_wd_var = ge.add_get_member_variable_node(unreal.Name("WeatherDirectorRef"))
# IsValid on WeatherDirectorRef!
n_valid = ge.add_call_function_node("/Script/Engine.KismetSystemLibrary:IsValid")
n_br_valid = ge.add_branch_node()

# Read WeatherState & ThunderPulse from WeatherDirectorRef
n_get_ws = ge.add_get_member_variable_node(unreal.Name("WeatherState"), wd_class_path)
n_eq_4 = ge.add_call_function_node("/Script/Engine.KismetMathLibrary:EqualEqual_IntInt")
n_br_storm = ge.add_branch_node()
n_get_tp = ge.add_get_member_variable_node(unreal.Name("ThunderPulse"), wd_class_path)
n_mul_tp = ge.add_call_function_node("/Script/Engine.KismetMathLibrary:Multiply_DoubleDouble")

n_lt_var = ge.add_get_member_variable_node(unreal.Name("LightningFlashLight"))
n_set_int_on = ge.add_call_function_node("/Script/Engine.LightComponent:SetIntensity")
n_set_int_off = ge.add_call_function_node("/Script/Engine.LightComponent:SetIntensity")

# Wire Data + Exec FIRST so PromotableOperator pins resolve concrete types from A before setting literal B!
wire(pin(n_pcm, "ReturnValue"), pin(n_pcm_valid, "Object"), "pcm->valid")
wire(pin(n_pcm_valid, "ReturnValue"), pin(n_br_pcm, "Condition"), "valid->br_pcm")
wire(pin(n_pcm, "ReturnValue"), pin(n_camloc, "self"), "pcm->camloc")
wire(pin(n_camloc, "ReturnValue"), pin(n_setloc, "NewLocation"), "camloc->setloc")
wire(pin(n_mpc_get, "EnvMPC"), pin(n_rain_val, "Collection"), "mpc->rainval")
wire(pin(n_rain_val, "ReturnValue"), pin(n_gt, "A"), "rainval->gt")
wire(pin(n_rain_var, "RainSheetComp"), pin(n_setvis, "self"), "raincomp->setvis")
wire(pin(n_gt, "ReturnValue"), pin(n_setvis, "bNewVisibility"), "gt->vis")

wire(pin(n_wd_var, "WeatherDirectorRef"), pin(n_valid, "Object"), "wd->valid")
wire(pin(n_valid, "ReturnValue"), pin(n_br_valid, "Condition"), "wdvalid->br")
wire(pin(n_wd_var, "WeatherDirectorRef"), pin(n_get_ws, "self"), "wd->ws")
wire(pin(n_wd_var, "WeatherDirectorRef"), pin(n_get_tp, "self"), "wd->tp")
wire(pin(n_get_ws, "WeatherState"), pin(n_eq_4, "A"), "ws->eq4")
wire(pin(n_eq_4, "ReturnValue"), pin(n_br_storm, "Condition"), "eq4->brstorm")
wire(pin(n_get_tp, "ThunderPulse"), pin(n_mul_tp, "A"), "tp->mul")
wire(pin(n_lt_var, "LightningFlashLight"), pin(n_set_int_on, "self"), "lt->inton")
wire(pin(n_lt_var, "LightningFlashLight"), pin(n_set_int_off, "self"), "lt->intoff")
wire(pin(n_mul_tp, "ReturnValue"), pin(n_set_int_on, "NewIntensity"), "mul->inton")

# Now set concrete literal pin values after type promotion!
pinlib.set_pin_value(pin(n_gt, "B"), "0.12")
pinlib.set_pin_value(pin(n_eq_4, "B"), "4")
pinlib.set_pin_value(pin(n_mul_tp, "B"), "220000.0")
pinlib.set_pin_value(pin(n_set_int_off, "NewIntensity"), "0.0")

# Verify literal values stuck!
pin_vals = {
    "gt_B": pinlib.get_pin_value(pin(n_gt, "B")),
    "eq4_B": pinlib.get_pin_value(pin(n_eq_4, "B")),
    "mul_B": pinlib.get_pin_value(pin(n_mul_tp, "B")),
    "off_I": pinlib.get_pin_value(pin(n_set_int_off, "NewIntensity")),
}

# Exec chain (note: GetScalarParameterValue is impure in UE5.8, must be in exec flow!)
wire(pin(ev_tick, "then"), pin(n_br_pcm, "execute"), "tick->br_pcm")
wire(pin(n_br_pcm, "then"), pin(n_setloc, "execute"), "br_pcmT->setloc")
wire(pin(n_setloc, "then"), pin(n_rain_val, "execute"), "setloc->rainval")
wire(pin(n_br_pcm, "else"), pin(n_rain_val, "execute"), "br_pcmF->rainval")
wire(pin(n_rain_val, "then"), pin(n_setvis, "execute"), "rainval->setvis")
wire(pin(n_setvis, "then"), pin(n_br_valid, "execute"), "setvis->br_valid")
wire(pin(n_br_valid, "then"), pin(n_br_storm, "execute"), "br_validT->br_storm")
wire(pin(n_br_storm, "then"), pin(n_set_int_on, "execute"), "br_stormT->inton")
wire(pin(n_br_storm, "else"), pin(n_set_int_off, "execute"), "br_stormF->intoff")

bel.compile_blueprint(bp)
errs = list(ge.list_nodes_with_errors())
warns = list(ge.list_nodes_with_warnings())
eal.save_loaded_asset(bp, False)

# Spawn Env_WeatherFX_WG in L_TN_WesternGhats & link to Env_Weather
by_label = {a.get_actor_label(): a for a in unreal.EditorLevelLibrary.get_all_level_actors()}
if "Env_WeatherFX_WG" in by_label:
    unreal.EditorLevelLibrary.destroy_actor(by_label["Env_WeatherFX_WG"])
fx = unreal.EditorLevelLibrary.spawn_actor_from_class(bp.generated_class(), unreal.Vector(0.0, 0.0, 220000.0))
fx.set_actor_label("Env_WeatherFX_WG")
fx.set_editor_property("is_spatially_loaded", False)
wd_actor = by_label.get("Env_Weather")
if wd_actor:
    fx.set_editor_property("WeatherDirectorRef", wd_actor)
fx.set_editor_property("EnvMPC", mpc_env)
dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
dle.add_actor_to_data_layer(fx, dl_map["DL_Sky"])

saved = unreal.EditorLoadingAndSavingUtils.save_packages([bp.get_outermost(), fx.get_outermost()], False)
bad_wires = [w for w in wire_log if w[1] is not True]
result = {"bp_errors": [str(e) for e in errs], "bp_warns": [str(w) for w in warns], "pin_vals": pin_vals, "bad_wires": bad_wires, "wire_count": len(wire_log), "saved": saved}
