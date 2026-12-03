# Audio Provenance — Intro, Main Menu, Environmental, Occupation & NPC Audio

> Status: **Original in-project procedural / synthesized audio assets** (not licensed commercial recordings / not third-party human-recorded tracks).
> All assets documented below were generated in-repository (`scripts/generate-intro-menu-music-clean.js`, `scripts/generate-phase7-audio.js`, and earlier in-repo generator passes) with zero third-party recording copyright claims. Replace with live-recorded or commercially licensed tracks at ship time if commissioned.

## 1) Intro & Main Menu Music (`Cinematic` / `Music` Mixer Buses)

| Track | Path | Duration / Format | Source | Rights / Provenance | Notes |
|---|---|---|---|---|---|
| Cinematic Intro Theme | `unity/Assets/_Project/Resources/Audio/Music/bgm_intro_cinematic.wav` | ~72.0s, mono, 44100 Hz, 16-bit WAV | Original procedural composition (`scripts/generate-intro-menu-music-clean.js`) | In-project generated asset (no third-party license) | Soft dawn instrumental (tanpura drone, bamboo flute/veena envelope, loop crossfade); plays on `Cinematic` bus during opening sunrise. |
| Main Menu Theme | `unity/Assets/_Project/Resources/Audio/Music/bgm_main_menu.wav` | ~96.0s, mono, 44100 Hz, 16-bit WAV | Original procedural composition (`scripts/generate-intro-menu-music-clean.js`) | In-project generated asset (no third-party license) | Peaceful Tamil Nadu dusk/dawn melody; crossfades on `Music` bus upon reaching `MainMenu`. |
| Temple Dawn Bell | `unity/Assets/_Project/Audio/Ambience/temple_bell.wav` | Short resonant strike, 44100 Hz WAV | Original procedural brass-bell modal synthesis (`scripts/generate-phase7-audio.js`) | In-project generated asset | Rich inharmonic temple bell partials + warm bronze decay; triggered on intro sunrise beat. |
| Temple Courtyard Ambience | `unity/Assets/_Project/Audio/Ambience/temple_ambience.wav` | Seamless loop, 44100 Hz WAV | Original procedural tanpura/breeze synthesis | In-project generated asset | Paired with `birds.wav` during intro morning light & main menu idle. |

## 2) Regional Environmental Beds (`Environment` & `SFX` Mixer Buses)

Managed by `RegionalSoundscapeManager` (`Assets/_Project/Scripts/Audio/RegionalSoundscapeManager.cs`) with location crossfades, `WeatherSystem` overlays (`Rain` / `Wind`), and `WorldTimeSystem.OnDayPhaseChanged` layers (`Night` cricket chorus):

- **Chennai (`chennai`)**: `env_chennai.wav` + morning bird / street atmosphere
- **Thanjavur (`thanjavur`)**: `env_thanjavur.wav` + delta breeze & temple bell cues
- **Pichavaram (`pichavaram`)**: `env_pichavaram.wav` + lapping water / heron reeds
- **Chettinad (`chettinad`)**: `env_chettinad.wav` + courtyard chime / sparrow chatter
- **Mamallapuram (`mamallapuram`)**: `env_mamallapuram.wav` + Bay of Bengal surf swell
- **Madurai (`madurai`)**: `env_madurai.wav` + Meenakshi bazaar bells & jasmine market bustle
- **Nilgiris / Agasthyamalai (`nilgiris`)**: `env_nilgiris.wav` + mountain wind & wildlife calls
- **Kanyakumari (`kanyakumari`)**: `env_kanyakumari.wav` + tri-sea wind & rocky wave crash
- **Ancient Temple (`ancient_temple`)**: `temple_ambience.wav` + stone sanctuary bell (`temple_bell.wav`)
- **Dynamic Overlays**: `weather_rain.wav`, `weather_wind.wav`, `env_night_crickets.wav`

## 3) Occupation Action SFX (`SFX` Mixer Bus, Cooldown-Gated)

Stored under `unity/Assets/_Project/Resources/Audio/SFX/Occupations/` and routed through `AudioManager.PlayOccupationSFX(...)`:

| Gameplay System | Clips | Connected Scripts |
|---|---|---|
| Farming tools & planting | `sfx_farm_tool.wav` | `FarmPlot` (`PrepareSoil`, `WaterPlot`, `TryPlant`, `TryApplyCompost`, `TryApplyWeatherProtection`) |
| Crop harvesting | `sfx_crop_harvest.wav` | `FarmPlot.TryHarvest` |
| Woodcutting | `sfx_woodcut_chop.wav`, `sfx_woodcut_fell.wav` | `TimberTreeInstance.TryChopOrInspect` |
| Fishing & water | `sfx_fishing_cast.wav`, `sfx_fishing_reel.wav` | `FishingSpotInteractable.TryCastOrReel` |
| Livestock & dairy | `sfx_livestock_care.wav` | `LivestockPenInteractable`, `DairyChurnInteractable` |
| Stone carving | `sfx_stone_carve.wav` | `ArtisanResourceNodeInteractable`, `ArtisanStationInteractable` (`StoneCarver`) |
| Chettinad tile & timber | `sfx_tile_craft.wav` | `ArtisanResourceNodeInteractable`, `ArtisanStationInteractable` (`ChettinadTile`) |
| Madurai flower gathering | `sfx_flower_gather.wav` | `ArtisanResourceNodeInteractable`, `ArtisanStationInteractable` (`MaduraiGarland`) |
| Cooking & hearth firewood | `sfx_cooking_firewood.wav`, `sfx_cooking_simmer.wav` | `CookingHearthInteractable`, `CookingPrepStationInteractable` |
| Food markets & Santhai trading | `sfx_market_coin.wav` | `VendorInteraction`, `MarketEconomyManager` |

## 4) Localized NPC Voice Cues (`Dialogue` Mixer Bus)

Stored under `unity/Assets/_Project/Resources/Audio/Voice/EN/` and `TA/`, played by `NPCVoiceBarkPlayer`, `DialogueUI`, and `NPCSocialManager`:
- `greet_warm.wav` (warm EN/TA greeting intonation)
- `dialogue_elder.wav` (measured elder storytelling intonation)
- `dialogue_artisan.wav` (brisk craftsperson/merchant intonation)
- `chatter_murmur.wav` (subtle neighborhood social murmur)

*(Note: Full voice actor lines remain specified for live Tamil recording in `unity/Assets/_Project/Audio/Voice/README.md`.)*

## 5) Unity AudioMixer (`WW_AudioMixer.mixer`) & Import Optimization

- **Mixer Asset**: `unity/Assets/_Project/Audio/WW_AudioMixer.mixer` (paired with `unity/Assets/_Project/Resources/Audio/WW_AudioMixerRef.asset`)
- **Bus Hierarchy**: `Master` -> `Music`, `Environment`, `SFX`, `Dialogue`, `Cinematic`, `UI`
- **Exposed Parameters**: `WW_MasterVolume`, `WW_MusicVolume`, `WW_EnvironmentVolume`, `WW_SFXVolume`, `WW_DialogueVolume`, `WW_CinematicVolume`, `WW_UIVolume`
- **Snapshots**: `MainMenu`, `Introduction`, `Exploration`, `Gameplay`, `Cinematic`
- **AudioImporter Settings** (`CreateWWAudioMixer.OptimizeAudioImporters`): Long music/ambience/weather beds set to `Streaming` + `Vorbis` (quality 0.70); short UI/SFX/Dialogue cues set to `DecompressOnLoad` + `ADPCM` for zero-hitch playback.
- **Volume/Mute Noise Fix**: Volume sliders and mute toggles in `SettingsMenuUI` / `MenuButtonAnimator` no longer trigger rogue `UIAudioSource` beeps or pointer-hover tones.

*Updated: Phase 7 Complete Audio Production & Cinematic Introduction.*