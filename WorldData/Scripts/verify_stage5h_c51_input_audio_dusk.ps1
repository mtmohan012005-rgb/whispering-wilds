$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
$outJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c51_input_audio_dusk_report.json"

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# c51v" + ("v" * (Get-Random -Minimum 4 -Maximum 22)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed: $out"
}

function Shoot-PIE([string]$fname) {
  $rp = Join-Path $rawShotDir $fname
  Remove-Item $rp -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 2
  Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$fname', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='s'" | Out-Null
  for ($si = 0; $si -lt 35; $si++) { if (Test-Path $rp) { break }; Start-Sleep -Milliseconds 400 }
  Start-Sleep -Milliseconds 600
  if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $fname) -Force; Write-Host "SHOT_OK $fname ($((Get-Item $rp).Length) B)" }
  else { Write-Host "SHOT_MISS $fname" }
}

function Set-SW([double]$hour, [int]$ws, [double]$rain, [double]$wet, [double]$wind, [double]$cloud, [double]$fogMul, [double]$sunMul, [double]$skyMul, [string]$lbl) {
  $tmp = "D:\TheWhisperingWilds\Saved\WWRPC\c51_sw.json"
  Remove-Item $tmp -Force -ErrorAction SilentlyContinue
  Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
dn = next((a for a in all_a if 'DayNight' in a.get_class().get_name()), None)
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
sun = next((a for a in all_a if a.get_actor_label() == 'DirectionalLight'), None)
sky = next((a for a in all_a if a.get_actor_label() == 'SkyLight'), None)
moon = next((a for a in all_a if a.get_actor_label() == 'MoonDirectionalLight'), None)
fog = next((a for a in all_a if a.get_class().get_name() == 'ExponentialHeightFog'), None)
if wd:
    wd.set_editor_property('WeatherState', int($ws)); wd.set_editor_property('TransitionSpeed', 50.0)
    wd.set_editor_property('Rain', float($rain)); wd.set_editor_property('Wetness', float($wet))
    wd.set_editor_property('Wind', float($wind)); wd.set_editor_property('Cloud', float($cloud))
    wd.set_editor_property('FogMul', float($fogMul)); wd.set_editor_property('SunMul', float($sunMul)); wd.set_editor_property('SkyMul', float($skyMul))
    wd.call_method('PublishWeather')
if dn:
    dn.set_editor_property('AutoAdvance', False); dn.set_editor_property('Hour', float($hour))
    dn.call_method('ApplyEnvironment'); dn.call_method('ApplySunTint')
mpc = unreal.load_asset('/Game/TheWhisperingWilds/World/Environment/MPC_Environment')
def gs(k):
    v = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, k) if mpc else None
    return round(float(v), 3) if v is not None else None
p = {
    'label':'$lbl','hour':float($hour),'ws':int($ws),
    'sun_pitch': round(float(sun.get_actor_rotation().pitch),2) if sun else None,
    'sun_int': round(float(sun.get_component_by_class(unreal.DirectionalLightComponent).intensity),2) if sun else None,
    'sky_int': round(float(sky.get_component_by_class(unreal.SkyLightComponent).intensity),3) if sky else None,
    'moon_int': round(float(moon.get_component_by_class(unreal.DirectionalLightComponent).intensity),3) if moon else None,
    'fog_den': round(float(fog.get_component_by_class(unreal.ExponentialHeightFogComponent).fog_density),5) if fog else None,
    'NightFactor': gs('NightFactor'), 'SunMul': gs('SunMultiplier'), 'SkyMul': gs('SkyMultiplier'),
}
with open(r'$tmp','w',encoding='utf-8') as f: json.dump(p,f)
result='ok'
"@ | Out-Null
  Start-Sleep -Seconds 2
  $obj = Get-Content -Raw $tmp | ConvertFrom-Json
  Write-Host ("DUSK[$lbl]=" + ($obj | ConvertTo-Json -Compress))
  return $obj
}

Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinInput5H {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int nCmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    public static void FocusViewportAndClickCenter(IntPtr h) {
        ShowWindow(h, 9); SetForegroundWindow(h);
        RECT r; GetWindowRect(h, out r);
        int cx = r.L + (int)((r.R - r.L) * 0.42);
        int cy = r.T + (int)((r.B - r.T) * 0.50);
        SetCursorPos(cx, cy);
        System.Threading.Thread.Sleep(150);
        mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
        System.Threading.Thread.Sleep(60);
        mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
        System.Threading.Thread.Sleep(250);
    }
    public static void PressRealM() {
        keybd_event(0x4D, 0x32, 0, UIntPtr.Zero);
        System.Threading.Thread.Sleep(90);
        keybd_event(0x4D, 0x32, 0x0002, UIntPtr.Zero);
    }
    public static bool Grab(IntPtr h, string path) {
        ShowWindow(h, 9); SetForegroundWindow(h);
        RECT r; if (!GetWindowRect(h, out r)) return false;
        using (var bmp = new Bitmap(r.R - r.L, r.B - r.T)) {
            using (var g = Graphics.FromImage(bmp)) { IntPtr hdc = g.GetHdc(); PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        return true;
    }
}
"@ -ReferencedAssemblies System.Drawing

# Start PIE cleanly
Invoke-SafeWRPC 45 "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='r'" | Out-Null
Start-Sleep -Seconds 2
Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='b'" | Out-Null
Start-Sleep -Seconds 5
for ($i=0; $i -lt 30; $i++) {
  $ok = Invoke-SafeWRPC 20 "import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc=unreal.GameplayStatics.get_player_controller(w,0) if w else None; result=bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { break }; Start-Sleep -Seconds 2
}
Start-Sleep -Seconds 3

Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    for sa in pawn.get_components_by_class(unreal.SpringArmComponent):
        sa.set_editor_property('do_collision_test', False); sa.set_editor_property('target_arm_length', 0.0)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_editor_property('gravity_scale', 0.0); cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
    p0 = unreal.Vector(-429000.0, 68000.0, 64200.0)
    p1 = unreal.Vector(-414000.0, 84000.0, 60300.0)
    rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
    pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'forest'
"@ | Out-Null
Start-Sleep -Seconds 3

# 1. Optimized Weather Screenshots (Banatheertham Forest)
Set-SW 12.50 3 0.90 0.90 0.82 0.92 2.75 0.38 0.58 "Opt_HeavyRain" | Out-Null
Shoot-PIE "s5h_c51_01_heavy_rain_opt.png"
Set-SW 12.50 4 1.00 1.00 1.00 1.00 3.25 0.32 0.52 "Opt_Thunderstorm" | Out-Null
Shoot-PIE "s5h_c51_02_thunderstorm_opt.png"

# Exact-frame Lightning Flash Capture!
$ltTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c51_lightning.json"
$ltRp = Join-Path $rawShotDir "s5h_c51_06_lightning_flash.png"
Remove-Item $ltTmp,$ltRp -Force -ErrorAction SilentlyContinue
Invoke-SafeWRPC 45 @"
import unreal, time, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
wfx = next((a for a in all_a if 'WeatherFX' in a.get_class().get_name()), None)
lt = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
st = {'t0': time.time(), 'shot': False, 'peak_int': 0.0, 'peak_tp': 0.0, 'cast_shadows': bool(lt.get_editor_property('cast_shadows')) if lt else None}
h = [None]
def cb(_dt):
    el = time.time() - st['t0']
    li = float(lt.intensity) if lt else 0.0
    tp = float(wd.get_editor_property('ThunderPulse')) if wd else 0.0
    st['peak_int'] = max(st['peak_int'], round(li, 1))
    st['peak_tp'] = max(st['peak_tp'], round(tp, 3))
    if not st['shot'] and (li >= 50000.0 or tp >= 0.5):
        unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5h_c51_06_lightning_flash.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True)
        st['shot'] = True
        st['capture_int'] = round(li, 1)
        st['capture_tp'] = round(tp, 3)
        st['capture_t'] = round(el, 2)
    if (st['shot'] and el >= st.get('capture_t', el) + 0.5) or el >= 12.0:
        st['elapsed_s'] = round(el, 2)
        del st['t0']
        with open(r'$ltTmp','w',encoding='utf-8') as f: json.dump(st, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'watching_lightning'
"@ | Out-Null
for ($wi=0; $wi -lt 55; $wi++) { Start-Sleep -Milliseconds 350; if (Test-Path $ltTmp) { break } }
$ltRes = Get-Content -Raw $ltTmp | ConvertFrom-Json
Start-Sleep -Seconds 1
if (Test-Path $ltRp) { Copy-Item $ltRp (Join-Path $docShotDir "s5h_c51_06_lightning_flash.png") -Force; Write-Host "SHOT_OK s5h_c51_06_lightning_flash.png ($((Get-Item $ltRp).Length) B)" }
Write-Host ("LIGHTNING=" + ($ltRes | ConvertTo-Json -Compress))

Set-SW 7.25 5 0.04 0.20 0.20 0.42 1.90 0.86 0.88 "Opt_MountainMist" | Out-Null
Shoot-PIE "s5h_c51_03_mountain_mist_opt.png"

# 2. C5.1.6 Twilight Curve Investigation (Papanasam vista!)
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(420000.0, -911000.0, 10964.2)
p1 = unreal.Vector(398500.0, -924000.0, 10103.1)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'papanasam'
"@ | Out-Null
Start-Sleep -Seconds 2
$duskList = @()
$duskList += Set-SW 17.50 1 0.0 0.10 0.24 0.44 1.35 0.90 0.90 "Dusk_1730"
$duskList += Set-SW 18.10 1 0.0 0.10 0.24 0.44 1.35 0.90 0.90 "Twilight_1806"; Shoot-PIE "s5h_c51_04_twilight_1806.png"
$duskList += Set-SW 18.50 0 0.0 0.06 0.16 0.22 1.15 1.00 1.00 "Evening_1830";  Shoot-PIE "s5h_c51_05_evening_1830.png"
$duskList += Set-SW 23.00 0 0.0 0.04 0.10 0.10 1.00 1.00 1.00 "Night_2300"

# 3. C5.1.5 LIVE WASAPI Audio Audit (NO -NoSound!)
Set-SW 9.50 0 0.0 0.08 0.16 0.28 1.10 1.00 1.00 "Audio_ClearDay" | Out-Null
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
# Place pawn near Papanasam + Agasthiyar Falls audio!
if pawn: pawn.set_actor_location(unreal.Vector(412159.0, -918109.2, 8500.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
unreal.SystemLibrary.execute_console_command(w, 'au.DumpActiveSounds')
result = 'aud_near'
"@ | Out-Null
Start-Sleep -Seconds 2
$audTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c51_audio.json"
Invoke-SafeWRPC 45 @"
import unreal, json, math
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
ploc = pc.get_controlled_pawn().get_actor_location()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.AmbientSound)
seen_snd = {}
rows = []
for a in sorted(all_a, key=lambda x: x.get_actor_label()):
    ac = a.get_component_by_class(unreal.AudioComponent)
    if not ac: continue
    snd = ac.sound.get_name() if ac.sound else None
    loc = a.get_actor_location()
    dist_m = round(math.dist((ploc.x,ploc.y,ploc.z),(loc.x,loc.y,loc.z))/100.0, 1)
    att = ac.get_editor_property('attenuation_settings')
    ao = ac.get_editor_property('override_attenuation')
    allow_spat = bool(ac.get_editor_property('allow_spatialization'))
    playing = bool(ac.is_playing())
    dls = [d.get_name() for d in a.get_data_layer_assets()] if hasattr(a, 'get_data_layer_assets') else []
    rows.append({'label': a.get_actor_label(), 'sound': snd, 'vol': round(float(ac.volume_multiplier),2), 'auto_act': bool(ac.get_editor_property('auto_activate')), 'playing': playing, 'dist_m': dist_m, 'spatialized': allow_spat, 'override_att': bool(ao), 'att_asset': att.get_name() if att else None, 'dls': dls})
    if playing and snd: seen_snd[snd] = seen_snd.get(snd, 0) + 1
# Check BP_WeatherDirector audio properties
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wd_audio = {}
if wd:
    for p in ('WindAudio','ForestAudio','RainAudio','ThunderAudio'):
        try: v = wd.get_editor_property(p); wd_audio[p] = v.get_actor_label() if v else None
        except Exception: wd_audio[p] = '<not_present>'
with open(r'$audTmp','w',encoding='utf-8') as f:
    json.dump({'actors': rows, 'playing_sound_counts': seen_snd, 'wd_audio': wd_audio}, f, indent=2)
result = {'total_amb': len(rows), 'playing': sum(1 for r in rows if r['playing']), 'dups': {k:v for k,v in seen_snd.items() if v>1}}
"@ | Out-Null
$audNear = Get-Content -Raw $audTmp | ConvertFrom-Json
$dumpLines = @(Get-Content "D:\TheWhisperingWilds\Saved\Logs\TheWhisperingWilds.log" -Tail 120 | Where-Object { $_ -match "ActiveSound|Amb_|AudioMixer" } | Select-Object -Last 20)
Write-Host ("AUDIO_NEAR total={0} playing={1} dups={2}" -f $audNear.actors.Count, (@($audNear.actors | Where-Object { $_.playing }).Count), (@($audNear.playing_sound_counts.PSObject.Properties | Where-Object { $_.Value -gt 1 }).Count))

# Test distance attenuation (move 4 km away to Karaiyar/wilderness)
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pc.get_controlled_pawn().set_actor_location(unreal.Vector(-194000.0, -246500.0, 23800.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'moved'
"@ | Out-Null
Start-Sleep -Seconds 2
$audFar = Invoke-SafeWRPC 45 @"
import unreal, math
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
ploc = unreal.GameplayStatics.get_player_controller(w,0).get_controlled_pawn().get_actor_location()
out = {}
for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.AmbientSound):
    ac = a.get_component_by_class(unreal.AudioComponent)
    if ac: out[a.get_actor_label()] = {'playing': bool(ac.is_playing()), 'dist_m': round(math.dist((ploc.x,ploc.y,ploc.z),(a.get_actor_location().x,a.get_actor_location().y,a.get_actor_location().z))/100.0, 1)}
result = out
"@
Write-Host "AUDIO_FAR=$audFar"

# 4. C5.1.4 ACTUAL KEYBOARD M-KEY INPUT TEST (real Win32 keybd_event on focused PIE viewport!)
Invoke-SafeWRPC 45 "import unreal; unreal.GameplayStatics.get_player_controller(unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(),0).get_controlled_pawn().set_actor_location(unreal.Vector(412159.0,-918109.2,8500.0), False, False); result='p'" | Out-Null
Start-Sleep -Seconds 1
$ueProc = Get-Process -Name "UnrealEditor" | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
[WinInput5H]::FocusViewportAndClickCenter($ueProc.MainWindowHandle)
Start-Sleep -Milliseconds 300
[WinInput5H]::PressRealM()
Start-Sleep -Seconds 2

$mTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c51_mkey.json"
Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
wms = [o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()]
wm = wms[0] if wms else None
open_ok = bool(wm and wm.is_in_viewport() and wm.get_visibility() != unreal.SlateVisibility.COLLAPSED)
ft = wm.get_editor_property('BTN_FastTravelLocked') if wm else None
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
d = {
    'opened_by_real_m': open_ok,
    'widget_count': len(wms),
    'show_mouse_open': bool(pc.b_show_mouse_cursor) if hasattr(pc,'b_show_mouse_cursor') else None,
    'ft_enabled': bool(ft.get_is_enabled()) if ft else None,
    'pm_pos': [round(pm.slot.get_anchors().minimum.x,4), round(pm.slot.get_anchors().minimum.y,4)] if (pm and pm.slot) else None,
    'status': str(wm.get_editor_property('TXT_RegionStatus').get_text()) if wm else None,
}
with open(r'$mTmp','w',encoding='utf-8') as f: json.dump(d, f)
result = d
"@ | Out-Null
$mOpen = Get-Content -Raw $mTmp | ConvertFrom-Json
[WinInput5H]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5h_c51_07_mkey_map_open.png")) | Out-Null
Write-Host ("MKEY_OPEN=" + ($mOpen | ConvertTo-Json -Compress))

# Press real M again to CLOSE!
Start-Sleep -Milliseconds 300
[WinInput5H]::SetForegroundWindow($ueProc.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds 200
[WinInput5H]::PressRealM()
Start-Sleep -Seconds 2
$mClose = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
wms = [o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()]
wm = wms[0] if wms else None
closed = bool(not wm or not wm.is_in_viewport() or wm.get_visibility() == unreal.SlateVisibility.COLLAPSED)
result = {'closed_by_real_m': closed, 'widget_count': len(wms), 'show_mouse_closed': bool(pc.b_show_mouse_cursor) if hasattr(pc,'b_show_mouse_cursor') else None}
"@
[WinInput5H]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5h_c51_08_mkey_map_closed.png")) | Out-Null
Write-Host "MKEY_CLOSE=$mClose"

# Also inspect BP_WorldMapController M-key binding & WBP_WorldMap mouse handlers for honest reporting
$wmcInfo = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
result = {'wmc_input_enabled': bool(wmc.get_editor_property('auto_receive_input') != unreal.AutoReceiveInput.DISABLED) if wmc else None, 'auto_recv': str(wmc.get_editor_property('auto_receive_input')) if wmc else None}
"@
Write-Host "WMC_INFO=$wmcInfo"

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null

$rep = [PSCustomObject]@{
  timestamp = (Get-Date).ToString("o")
  lightning_capture = $ltRes
  dusk_investigation = $duskList
  audio_near = $audNear
  audio_far_raw = $audFar
  audio_log_lines = $dumpLines
  mkey_open = $mOpen
  mkey_close_raw = $mClose
  wmc_info_raw = $wmcInfo
}
[System.IO.File]::WriteAllText($outJson, ((($rep | ConvertTo-Json -Depth 7) -replace "`r`n","`n").TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Host "SAVED=$outJson"
