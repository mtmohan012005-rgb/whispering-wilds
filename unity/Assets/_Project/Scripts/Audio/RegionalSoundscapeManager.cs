// ============================================================================
// THE WHISPERING WILDS — REGIONAL SOUNDSCAPE MANAGER
// ============================================================================
//
// Manages multi-layered spatial ambient audio, regional environmental crossfades,
// weather beds (rain/wind), time-of-day transitions (night crickets/dawn chorus),
// and periodic acoustic cues across all Tamil Nadu regions & sacred ruins.
// Routes channels cleanly to AudioMixer Environment and SFX groups.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Campaign;
using WhisperingWilds.World;

namespace WhisperingWilds.Audio
{
    [System.Serializable]
    public class RegionAudioProfile
    {
        public string regionId;
        public string displayName;
        public AudioClip primaryAmbienceClip;
        public AudioClip secondaryAmbienceClip;
        public AudioClip periodicSFXClip;
        public float periodicSFXIntervalMin = 15f;
        public float periodicSFXIntervalMax = 45f;
        [Range(0f, 1f)] public float baseVolume = 1.0f;
    }

    [DisallowMultipleComponent]
    public class RegionalSoundscapeManager : MonoBehaviour
    {
        private static RegionalSoundscapeManager _instance;
        public static RegionalSoundscapeManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<RegionalSoundscapeManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambienceSourceA;
        [SerializeField] private AudioSource ambienceSourceB;
        [SerializeField] private AudioSource weatherSource;
        [SerializeField] private AudioSource timeOfDaySource;
        [SerializeField] private AudioSource periodicSFXSource;

        [Header("Crossfade Settings")]
        [Tooltip("Default transition duration between regions in seconds.")]
        public float defaultCrossfadeDuration = 2.0f;

        [Header("Environmental Overlay Clips")]
        [SerializeField] private AudioClip rainLoopClip;
        [SerializeField] private AudioClip windLoopClip;
        [SerializeField] private AudioClip nightCricketsClip;

        [Header("Regional Profiles")]
        public List<RegionAudioProfile> regionalProfiles = new List<RegionAudioProfile>();

        // Runtime state
        private AudioSource _activeSource;
        private Coroutine _crossfadeRoutine;
        private Coroutine _periodicSFXRoutine;
        private RegionAudioProfile _currentProfile;
        private WeatherType _currentWeather = WeatherType.Clear;
        private DayPhase _currentDayPhase = DayPhase.Morning;
        private bool _regionHooked;
        private bool _weatherHooked;
        private bool _timeHooked;

        public string CurrentRegionId => _currentProfile != null ? _currentProfile.regionId : string.Empty;
        public WeatherType CurrentWeatherState => _currentWeather;
        public DayPhase CurrentDayPhaseState => _currentDayPhase;

        public void EnsureInitialized()
        {
            InitializeSources();
            EnsureDefaultProfiles();
            AutoLoadAudioClips();
            HookEnvironmentEvents();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component so shared manager GameObjects survive.
                if (Application.isPlaying) Destroy(this);
                else DestroyImmediate(this);
                return;
            }
            Instance = this;

            EnsureInitialized();
        }

        private void Start()
        {
            if (_instance != this) return;
            HookEnvironmentEvents();
            RefreshEnvironmentalLayers();
        }

        private void OnEnable()
        {
            if (_instance != this) return;
            HookEnvironmentEvents();
        }

        private void OnDisable()
        {
            UnhookEnvironmentEvents();
        }

        private void OnDestroy()
        {
            UnhookEnvironmentEvents();
            if (Instance == this) Instance = null;
        }

        private void HookEnvironmentEvents()
        {
            if (!Application.isPlaying) return;

            if (!_regionHooked && RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadCompleted += HandleRegionLoaded;
                _regionHooked = true;
            }
            if (!_weatherHooked && WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.OnWeatherChanged += HandleWeatherChanged;
                _currentWeather = WeatherSystem.Instance.CurrentWeather;
                _weatherHooked = true;
            }
            if (!_timeHooked && WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayPhaseChanged += HandleDayPhaseChanged;
                _currentDayPhase = WorldTimeSystem.Instance.CurrentDayPhase;
                _timeHooked = true;
            }
        }

        private void UnhookEnvironmentEvents()
        {
            if (_regionHooked && RegionalSceneManager.Instance != null)
            {
                RegionalSceneManager.Instance.OnRegionLoadCompleted -= HandleRegionLoaded;
            }
            _regionHooked = false;

            if (_weatherHooked && WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.OnWeatherChanged -= HandleWeatherChanged;
            }
            _weatherHooked = false;

            if (_timeHooked && WorldTimeSystem.Instance != null)
            {
                WorldTimeSystem.Instance.OnDayPhaseChanged -= HandleDayPhaseChanged;
            }
            _timeHooked = false;
        }

        private void HandleRegionLoaded(string regionId)
        {
            TransitionToRegion(regionId);
            RefreshEnvironmentalLayers();
        }

        private void HandleWeatherChanged(WeatherType weather)
        {
            _currentWeather = weather;
            RefreshEnvironmentalLayers();
        }

        private void HandleDayPhaseChanged(DayPhase phase)
        {
            _currentDayPhase = phase;
            RefreshEnvironmentalLayers();
        }

        private void InitializeSources()
        {
            if (ambienceSourceA == null) ambienceSourceA = gameObject.AddComponent<AudioSource>();
            if (ambienceSourceB == null) ambienceSourceB = gameObject.AddComponent<AudioSource>();
            if (weatherSource == null) weatherSource = gameObject.AddComponent<AudioSource>();
            if (timeOfDaySource == null) timeOfDaySource = gameObject.AddComponent<AudioSource>();
            if (periodicSFXSource == null) periodicSFXSource = gameObject.AddComponent<AudioSource>();

            ambienceSourceA.loop = true;
            ambienceSourceB.loop = true;
            weatherSource.loop = true;
            timeOfDaySource.loop = true;
            periodicSFXSource.loop = false;

            ambienceSourceA.playOnAwake = false;
            ambienceSourceB.playOnAwake = false;
            weatherSource.playOnAwake = false;
            timeOfDaySource.playOnAwake = false;
            periodicSFXSource.playOnAwake = false;

            ambienceSourceA.spatialBlend = 0f;
            ambienceSourceB.spatialBlend = 0f;
            weatherSource.spatialBlend = 0f;
            timeOfDaySource.spatialBlend = 0f;
            periodicSFXSource.spatialBlend = 0.35f; // Spatialized for acoustic immersion

            ApplyMixerGroupRouting();

            if (_activeSource == null)
            {
                _activeSource = ambienceSourceA;
            }
        }

        public void ApplyMixerGroupRouting()
        {
            if (AudioManager.Instance == null) return;

            var envGroup = AudioManager.Instance.GetMixerGroup("Environment");
            var sfxGroup = AudioManager.Instance.GetMixerGroup("SFX");

            if (envGroup != null)
            {
                if (ambienceSourceA != null) ambienceSourceA.outputAudioMixerGroup = envGroup;
                if (ambienceSourceB != null) ambienceSourceB.outputAudioMixerGroup = envGroup;
                if (weatherSource != null) weatherSource.outputAudioMixerGroup = envGroup;
                if (timeOfDaySource != null) timeOfDaySource.outputAudioMixerGroup = envGroup;
            }

            if (sfxGroup != null && periodicSFXSource != null)
            {
                periodicSFXSource.outputAudioMixerGroup = sfxGroup;
            }
        }

        public void EnsureDefaultProfiles()
        {
            if (regionalProfiles == null) regionalProfiles = new List<RegionAudioProfile>();

            AddDefaultProfileIfNotExists("chennai", "George Town Coastal City");
            AddDefaultProfileIfNotExists("pichavaram", "Mangrove Wetlands");
            AddDefaultProfileIfNotExists("thanjavur", "Cauvery Delta Agriculture");
            AddDefaultProfileIfNotExists("chettinad", "Historic Mansions & Crafts");
            AddDefaultProfileIfNotExists("mamallapuram", "Shore Temple & Ocean");
            AddDefaultProfileIfNotExists("madurai", "Madurai Flower Markets & Temple");
            AddDefaultProfileIfNotExists("nilgiris", "Highland Tea Sanctuary");
            AddDefaultProfileIfNotExists("kanyakumari", "Kanyakumari Three-Seas Coast");
            AddDefaultProfileIfNotExists("ancient_temple", "Dravidian Sacred Ruins");
        }

        private void AddDefaultProfileIfNotExists(string id, string name)
        {
            if (!regionalProfiles.Exists(p => p.regionId == id))
            {
                regionalProfiles.Add(new RegionAudioProfile
                {
                    regionId = id,
                    displayName = name,
                    baseVolume = 0.85f
                });
            }
        }

        /// <summary>
        /// Automatically loads audio clips from Resources at runtime.
        /// Keeps environmental ambience on the Environment mixer bus and cues on SFX.
        /// </summary>
        private void AutoLoadAudioClips()
        {
            int loaded = 0;

            if (rainLoopClip == null) rainLoopClip = Resources.Load<AudioClip>("Audio/Ambience/weather_rain");
            if (windLoopClip == null) windLoopClip = Resources.Load<AudioClip>("Audio/Ambience/weather_wind");
            if (nightCricketsClip == null) nightCricketsClip = Resources.Load<AudioClip>("Audio/Ambience/env_night_crickets");

            foreach (var profile in regionalProfiles)
            {
                if (profile.primaryAmbienceClip == null)
                {
                    string specificEnvPath = $"Audio/Ambience/env_{profile.regionId}";
                    string fallbackPrimary = (profile.regionId == "chennai" || profile.regionId == "ancient_temple")
                        ? "Audio/Ambience/temple_ambience"
                        : "Audio/Ambience/birds";

                    profile.primaryAmbienceClip = Resources.Load<AudioClip>(specificEnvPath)
                        ?? Resources.Load<AudioClip>(fallbackPrimary)
                        ?? Resources.Load<AudioClip>(fallbackPrimary.Replace("Audio/Ambience/", "Audio/"))
                        ?? Resources.Load<AudioClip>(fallbackPrimary.Replace("Audio/Ambience/", ""));

                    if (profile.primaryAmbienceClip != null) loaded++;
                }

                if (profile.secondaryAmbienceClip == null)
                {
                    string ambienceName = (profile.regionId == "chennai" || profile.regionId == "ancient_temple")
                        ? "birds"
                        : "temple_ambience";
                    profile.secondaryAmbienceClip = Resources.Load<AudioClip>($"Audio/Ambience/{ambienceName}")
                        ?? Resources.Load<AudioClip>($"Audio/{ambienceName}")
                        ?? Resources.Load<AudioClip>(ambienceName);

                    if (profile.secondaryAmbienceClip != null) loaded++;
                }

                if (profile.periodicSFXClip == null)
                {
                    string cuePath = (profile.regionId == "ancient_temple" || profile.regionId == "madurai" || profile.regionId == "mamallapuram")
                        ? "Audio/Ambience/temple_bell"
                        : "Audio/Ambience/birds";
                    profile.periodicSFXClip = Resources.Load<AudioClip>(cuePath);
                    if (profile.periodicSFXClip != null) loaded++;
                }
            }

            if (loaded > 0)
            {
                Debug.Log($"[SoundscapeManager] Auto-loaded {loaded} regional/environmental audio clips from Resources.");
            }
        }

        public static string NormalizeRegionId(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return string.Empty;
            string clean = regionId.Trim().ToLowerInvariant();
            return clean switch
            {
                "delta" or "cauvery_delta" or "05_cauvery_delta" or "05_thanjavur" or "thanjavur_delta" => "thanjavur",
                "agasthyamalai" or "03_nilgiris" or "nilgiri" => "nilgiris",
                "02_chennai" or "02_chennai_georgetown" or "george_town" or "georgetown" or "chennai_georgetown" => "chennai",
                "04_pichavaram" or "04_pichavaram_wetlands" => "pichavaram",
                "06_chettinad" => "chettinad",
                "07_mamallapuram" or "mahabalipuram" => "mamallapuram",
                "08_madurai" => "madurai",
                "09_kanyakumari" => "kanyakumari",
                "temple" or "temple_ruins" => "ancient_temple",
                _ => clean
            };
        }

        public RegionAudioProfile GetProfile(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return null;
            if (regionalProfiles == null || regionalProfiles.Count == 0) EnsureDefaultProfiles();

            var direct = regionalProfiles.Find(p => string.Equals(p.regionId, regionId, StringComparison.OrdinalIgnoreCase));
            if (direct != null) return direct;

            string normalized = NormalizeRegionId(regionId);
            return regionalProfiles.Find(p => string.Equals(p.regionId, normalized, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Transitions ambient soundscape to the target region with a smooth crossfade.
        /// </summary>
        public void TransitionToRegion(string regionId, float duration = -1f)
        {
            EnsureInitialized();
            ApplyMixerGroupRouting();

            RegionAudioProfile profile = GetProfile(regionId);
            if (profile == null)
            {
                Debug.LogWarning($"[SoundscapeManager] Unknown region '{regionId}', ignoring soundscape transition.");
                return;
            }

            if (_currentProfile != null && _currentProfile.regionId == profile.regionId && _activeSource != null && _activeSource.isPlaying)
            {
                return; // Already playing this region
            }

            _currentProfile = profile;
            float fadeTime = duration >= 0f ? duration : Mathf.Max(0.01f, defaultCrossfadeDuration);

            if (Application.isPlaying && isActiveAndEnabled)
            {
                if (_crossfadeRoutine != null) StopCoroutine(_crossfadeRoutine);
                _crossfadeRoutine = StartCoroutine(CrossfadeAmbience(profile, fadeTime));

                if (_periodicSFXRoutine != null) StopCoroutine(_periodicSFXRoutine);
                _periodicSFXRoutine = null;
                if (profile.periodicSFXClip != null)
                {
                    _periodicSFXRoutine = StartCoroutine(PeriodicSFXLoop(profile));
                }

                RefreshEnvironmentalLayers();
            }
            else
            {
                if (ambienceSourceA != null && profile.primaryAmbienceClip != null)
                {
                    ambienceSourceA.clip = profile.primaryAmbienceClip;
                    ambienceSourceA.volume = ComputeAmbienceTarget(profile.baseVolume);
                }
            }
        }

        public void SetEnvironmentalState(WeatherType weather, DayPhase dayPhase)
        {
            _currentWeather = weather;
            _currentDayPhase = dayPhase;
            RefreshEnvironmentalLayers();
        }

        public void RefreshEnvironmentalLayers()
        {
            EnsureInitialized();
            ApplyMixerGroupRouting();

            // 1. Weather layer (rain / heavy wind)
            if (weatherSource != null)
            {
                AudioClip targetWeatherClip = null;
                float weatherWeight = 0f;

                switch (_currentWeather)
                {
                    case WeatherType.LightRain:
                        targetWeatherClip = rainLoopClip;
                        weatherWeight = 0.45f;
                        break;
                    case WeatherType.HeavyRain:
                    case WeatherType.Thunderstorm:
                        targetWeatherClip = rainLoopClip;
                        weatherWeight = 0.78f;
                        break;
                    case WeatherType.Windy:
                    case WeatherType.Cloudy:
                        targetWeatherClip = windLoopClip;
                        weatherWeight = _currentWeather == WeatherType.Windy ? 0.62f : 0.25f;
                        break;
                    default:
                        targetWeatherClip = windLoopClip;
                        weatherWeight = 0.10f;
                        break;
                }

                float finalWeatherVol = ComputeLayerTarget(weatherWeight, weatherSource);
                if (targetWeatherClip != null && weatherWeight > 0.01f)
                {
                    if (weatherSource.clip != targetWeatherClip)
                    {
                        weatherSource.clip = targetWeatherClip;
                    }
                    weatherSource.volume = finalWeatherVol;
                    if (Application.isPlaying && !weatherSource.isPlaying)
                    {
                        weatherSource.Play();
                    }
                }
                else if (weatherSource.isPlaying)
                {
                    weatherSource.Stop();
                }
            }

            // 2. Time-of-day nocturnal insects & ambience damping
            bool isNightWindow = _currentDayPhase == DayPhase.Sunset
                || _currentDayPhase == DayPhase.Evening
                || _currentDayPhase == DayPhase.Night
                || _currentDayPhase == DayPhase.LateNight;

            if (timeOfDaySource != null)
            {
                float nightWeight = _currentDayPhase switch
                {
                    DayPhase.Night => 0.60f,
                    DayPhase.LateNight => 0.68f,
                    DayPhase.Evening => 0.42f,
                    DayPhase.Sunset => 0.25f,
                    _ => 0f
                };

                if (nightCricketsClip != null && isNightWindow && nightWeight > 0.01f)
                {
                    if (timeOfDaySource.clip != nightCricketsClip)
                    {
                        timeOfDaySource.clip = nightCricketsClip;
                    }
                    timeOfDaySource.volume = ComputeLayerTarget(nightWeight, timeOfDaySource);
                    if (Application.isPlaying && !timeOfDaySource.isPlaying)
                    {
                        timeOfDaySource.Play();
                    }
                }
                else
                {
                    timeOfDaySource.volume = 0f;
                    if (timeOfDaySource.isPlaying) timeOfDaySource.Stop();
                }
            }

            if (_activeSource != null && _currentProfile != null && _crossfadeRoutine == null)
            {
                float phaseScale = isNightWindow ? 0.72f : (_currentDayPhase == DayPhase.Dawn ? 1.0f : 0.90f);
                _activeSource.volume = ComputeAmbienceTarget(_currentProfile.baseVolume * phaseScale, _activeSource);
            }
        }

        private float ComputeAmbienceTarget(float profileBaseVolume, AudioSource targetSource = null)
        {
            AudioSource source = targetSource ?? _activeSource ?? ambienceSourceA;
            return ComputeLayerTarget(profileBaseVolume, source);
        }

        private float ComputeLayerTarget(float baseWeight, AudioSource source)
        {
            float targetVol = Mathf.Clamp01(baseWeight);
            if (AudioManager.Instance != null)
            {
                bool routedToMixer = source != null && source.outputAudioMixerGroup != null && AudioManager.Instance.MainMixer != null;
                if (routedToMixer)
                {
                    // Mixer attenuates Environment bus via exposed parameter; keep linear mute respect only if needed.
                    if (AudioManager.Instance.ambientVolume <= 0.0001f || AudioManager.Instance.masterVolume <= 0.0001f)
                    {
                        return 0f;
                    }
                    return targetVol;
                }
                targetVol *= Mathf.Clamp01(AudioManager.Instance.ambientVolume) * Mathf.Clamp01(AudioManager.Instance.masterVolume);
            }
            return Mathf.Clamp01(targetVol);
        }

        private float ComputeSfxTarget(float profileBaseVolume)
        {
            float vol = profileBaseVolume;
            if (AudioManager.Instance != null)
            {
                bool routedToMixer = periodicSFXSource != null && periodicSFXSource.outputAudioMixerGroup != null && AudioManager.Instance.MainMixer != null;
                if (routedToMixer)
                {
                    return (AudioManager.Instance.sfxVolume <= 0.0001f || AudioManager.Instance.masterVolume <= 0.0001f)
                        ? 0f
                        : Mathf.Clamp01(vol);
                }
                vol *= Mathf.Clamp01(AudioManager.Instance.sfxVolume) * Mathf.Clamp01(AudioManager.Instance.masterVolume);
            }
            return Mathf.Clamp01(vol);
        }

        private IEnumerator CrossfadeAmbience(RegionAudioProfile profile, float duration)
        {
            if (ambienceSourceA == null || ambienceSourceB == null) InitializeSources();
            ApplyMixerGroupRouting();

            AudioSource oldSource = _activeSource != null ? _activeSource : ambienceSourceA;
            AudioSource newSource = (oldSource == ambienceSourceA) ? ambienceSourceB : ambienceSourceA;

            float targetVol = ComputeAmbienceTarget(profile.baseVolume, newSource);

            if (profile.primaryAmbienceClip != null && newSource != null)
            {
                newSource.clip = profile.primaryAmbienceClip;
                newSource.loop = true;
                newSource.volume = 0f;
                if (!newSource.isPlaying) newSource.Play();
            }
            else if (newSource != null)
            {
                newSource.clip = null;
                newSource.volume = 0f;
                newSource.Stop();
            }

            float oldStartVol = (oldSource != null && oldSource.isPlaying) ? oldSource.volume : 0f;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (newSource != null && newSource.clip != null)
                    newSource.volume = t * targetVol;
                if (oldSource != null && oldSource.clip != null)
                    oldSource.volume = Mathf.Lerp(oldStartVol, 0f, t);

                yield return null;
            }

            if (newSource != null && newSource.clip != null) newSource.volume = targetVol;
            if (oldSource != null && oldSource != newSource)
            {
                oldSource.Stop();
                oldSource.volume = 0f;
            }

            _activeSource = newSource != null ? newSource : ambienceSourceA;
            _crossfadeRoutine = null;
            RefreshEnvironmentalLayers();
            Debug.Log($"[SoundscapeManager] Transitioned to region '{profile.regionId}' ({profile.displayName}).");
        }

        private IEnumerator PeriodicSFXLoop(RegionAudioProfile profile)
        {
            while (isActiveAndEnabled && profile != null && _currentProfile == profile)
            {
                float min = Mathf.Max(0.1f, profile.periodicSFXIntervalMin);
                float max = Mathf.Max(min, profile.periodicSFXIntervalMax);
                float delay = UnityEngine.Random.Range(min, max);

                float elapsed = 0f;
                while (elapsed < delay)
                {
                    if (!isActiveAndEnabled || _currentProfile != profile) yield break;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (profile.periodicSFXClip != null && periodicSFXSource != null)
                {
                    float vol = ComputeSfxTarget(profile.baseVolume * 0.65f);
                    if (vol > 0.001f)
                    {
                        periodicSFXSource.PlayOneShot(profile.periodicSFXClip, vol);
                    }
                }
            }

            _periodicSFXRoutine = null;
        }

        public void StopSoundscape()
        {
            if (_crossfadeRoutine != null) StopCoroutine(_crossfadeRoutine);
            if (_periodicSFXRoutine != null) StopCoroutine(_periodicSFXRoutine);

            if (ambienceSourceA != null) ambienceSourceA.Stop();
            if (ambienceSourceB != null) ambienceSourceB.Stop();
            if (weatherSource != null) weatherSource.Stop();
            if (timeOfDaySource != null) timeOfDaySource.Stop();
            if (periodicSFXSource != null) periodicSFXSource.Stop();

            _currentProfile = null;
        }
    }
}
