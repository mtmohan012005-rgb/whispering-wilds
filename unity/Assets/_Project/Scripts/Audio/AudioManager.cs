using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace WhisperingWilds.Audio
{
    public enum AudioBus
    {
        Master,
        Ambience,
        Environment,
        Music,
        SFX,
        Voice,
        Dialogue,
        Cinematic,
        UI
    }

    /// <summary>
    /// Central audio bus, AudioMixer routing, snapshot, and spatial/pooled sound manager.
    /// Routes all playback through WW_AudioMixer groups: Master, Music, Environment, SFX, Dialogue, Cinematic, UI.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public const string MixerResourcePath = "Audio/WW_AudioMixerRef";
        public const string MixerEditorAssetPath = "Assets/_Project/Audio/WW_AudioMixer.mixer";

        public const string ParamMasterVolume = "WW_MasterVolume";
        public const string ParamMusicVolume = "WW_MusicVolume";
        public const string ParamEnvironmentVolume = "WW_EnvironmentVolume";
        public const string ParamSfxVolume = "WW_SFXVolume";
        public const string ParamDialogueVolume = "WW_DialogueVolume";
        public const string ParamCinematicVolume = "WW_CinematicVolume";
        public const string ParamUiVolume = "WW_UIVolume";

        private static AudioManager _instance;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
                    if (_instance != null && _instance.ambientSource == null)
                    {
                        _instance.InitializeSources();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("AudioMixer")]
        [SerializeField] private AudioMixer mainMixer;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSourceA;
        [SerializeField] private AudioSource musicSourceB;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource dialogueSource;
        [SerializeField] private AudioSource cinematicSource;
        [SerializeField] private AudioSource uiSource;

        [Header("Bus Volumes (0.0 to 1.0)")]
        [Range(0f, 1f)] public float masterVolume = 1.0f;
        [Range(0f, 1f)] public float musicVolume = 0.8f;
        [Range(0f, 1f)] public float ambientVolume = 0.75f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Range(0f, 1f)] public float voiceVolume = 1.0f;
        [Range(0f, 1f)] public float cinematicVolume = 0.9f;
        [Range(0f, 1f)] public float uiVolume = 0.85f;

        [Header("SFX Pooling")]
        [SerializeField] private int sfxPoolSize = 8;

        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private int _sfxPoolCursor;
        private readonly Dictionary<string, AudioMixerGroup> _groupCache = new Dictionary<string, AudioMixerGroup>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _occupationCooldowns = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private AudioSource activeMusicSource;
        private Coroutine musicCrossfadeRoutine;
        private Coroutine snapshotReapplyRoutine;
        private string _activeSnapshotName = "MainMenu";

        public AudioMixer MainMixer => EnsureMixerLoaded();
        public string ActiveSnapshotName => _activeSnapshotName;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                if (Application.isPlaying) Destroy(this);
                else DestroyImmediate(this);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            InitializeSources();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public AudioMixer EnsureMixerLoaded()
        {
            if (mainMixer != null) return mainMixer;

            var mixerRef = Resources.Load<WWAudioMixerRef>(MixerResourcePath);
            if (mixerRef != null && mixerRef.mixer != null)
            {
                mainMixer = mixerRef.mixer;
                return mainMixer;
            }

#if UNITY_EDITOR
            mainMixer = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerEditorAssetPath);
#endif
            return mainMixer;
        }

        public AudioMixerGroup GetMixerGroup(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName)) return null;
            if (_groupCache.TryGetValue(groupName, out var cached) && cached != null) return cached;

            var mixer = EnsureMixerLoaded();
            if (mixer == null) return null;

            var matches = mixer.FindMatchingGroups(groupName);
            if (matches != null)
            {
                for (int i = 0; i < matches.Length; i++)
                {
                    if (matches[i] != null && string.Equals(matches[i].name, groupName, StringComparison.OrdinalIgnoreCase))
                    {
                        _groupCache[groupName] = matches[i];
                        return matches[i];
                    }
                }
                if (matches.Length > 0 && matches[0] != null)
                {
                    _groupCache[groupName] = matches[0];
                    return matches[0];
                }
            }
            return null;
        }

        public void SetMixerReference(AudioMixer mixer)
        {
            mainMixer = mixer;
            _groupCache.Clear();
            BindAllSourceGroups();
            ApplyVolumes();
        }

        private void InitializeSources()
        {
            EnsureMixerLoaded();

            if (musicSourceA == null) musicSourceA = gameObject.AddComponent<AudioSource>();
            if (musicSourceB == null) musicSourceB = gameObject.AddComponent<AudioSource>();
            if (ambientSource == null) ambientSource = gameObject.AddComponent<AudioSource>();
            if (dialogueSource == null) dialogueSource = gameObject.AddComponent<AudioSource>();
            if (cinematicSource == null) cinematicSource = gameObject.AddComponent<AudioSource>();
            if (uiSource == null) uiSource = gameObject.AddComponent<AudioSource>();

            Configure2DSource(musicSourceA, loop: true);
            Configure2DSource(musicSourceB, loop: true);
            Configure2DSource(ambientSource, loop: true);
            Configure2DSource(dialogueSource, loop: false);
            Configure2DSource(cinematicSource, loop: false);
            Configure2DSource(uiSource, loop: false);

            EnsureSfxPool();
            BindAllSourceGroups();

            activeMusicSource = musicSourceA;
            ApplyVolumes();
        }

        private static void Configure2DSource(AudioSource source, bool loop)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
        }

        private void EnsureSfxPool()
        {
            int targetSize = Mathf.Clamp(sfxPoolSize, 2, 16);
            _sfxPool.RemoveAll(s => s == null);

            var sfxGroup = GetMixerGroup("SFX");
            while (_sfxPool.Count < targetSize)
            {
                var childGo = new GameObject($"SFX_Pool_{_sfxPool.Count}");
                childGo.transform.SetParent(transform, false);
                var src = childGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0.65f;
                src.minDistance = 2f;
                src.maxDistance = 30f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                if (sfxGroup != null) src.outputAudioMixerGroup = sfxGroup;
                _sfxPool.Add(src);
            }
        }

        private void BindAllSourceGroups()
        {
            var musicGroup = GetMixerGroup("Music");
            var envGroup = GetMixerGroup("Environment");
            var sfxGroup = GetMixerGroup("SFX");
            var dialogueGroup = GetMixerGroup("Dialogue");
            var cinematicGroup = GetMixerGroup("Cinematic");
            var uiGroup = GetMixerGroup("UI");

            if (musicSourceA != null && musicGroup != null) musicSourceA.outputAudioMixerGroup = musicGroup;
            if (musicSourceB != null && musicGroup != null) musicSourceB.outputAudioMixerGroup = musicGroup;
            if (ambientSource != null && envGroup != null) ambientSource.outputAudioMixerGroup = envGroup;
            if (dialogueSource != null && dialogueGroup != null) dialogueSource.outputAudioMixerGroup = dialogueGroup;
            if (cinematicSource != null && cinematicGroup != null) cinematicSource.outputAudioMixerGroup = cinematicGroup;
            if (uiSource != null && uiGroup != null) uiSource.outputAudioMixerGroup = uiGroup;

            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (_sfxPool[i] != null && sfxGroup != null)
                {
                    _sfxPool[i].outputAudioMixerGroup = sfxGroup;
                }
            }
        }

        public static float LinearToDecibels(float linear)
        {
            float clamped = Mathf.Clamp01(linear);
            return clamped <= 0.0001f ? -80f : Mathf.Clamp(Mathf.Log10(clamped) * 20f, -80f, 0f);
        }

        public bool TryGetMixerFloat(string paramName, out float db)
        {
            db = 0f;
            var mixer = EnsureMixerLoaded();
            return mixer != null && mixer.GetFloat(paramName, out db);
        }

        /// <summary>
        /// Pushes live bus volume levels onto WW_AudioMixer exposed parameters and updates
        /// playback source gains cleanly (without double-attenuating when mixer groups are attached).
        /// </summary>
        public void ApplyVolumes()
        {
            if (ambientSource == null && gameObject != null) InitializeSources();

            float master = Mathf.Clamp01(masterVolume);
            float music = Mathf.Clamp01(musicVolume);
            float env = Mathf.Clamp01(ambientVolume);
            float sfx = Mathf.Clamp01(sfxVolume);
            float dialogue = Mathf.Clamp01(voiceVolume);
            float cinematic = Mathf.Clamp01(cinematicVolume);
            float ui = Mathf.Clamp01(uiVolume);

            var mixer = EnsureMixerLoaded();
            if (mixer != null)
            {
                mixer.SetFloat(ParamMasterVolume, LinearToDecibels(master));
                mixer.SetFloat(ParamMusicVolume, LinearToDecibels(music));
                mixer.SetFloat(ParamEnvironmentVolume, LinearToDecibels(env));
                mixer.SetFloat(ParamSfxVolume, LinearToDecibels(sfx));
                mixer.SetFloat(ParamDialogueVolume, LinearToDecibels(dialogue));
                mixer.SetFloat(ParamCinematicVolume, LinearToDecibels(cinematic));
                mixer.SetFloat(ParamUiVolume, LinearToDecibels(ui));
            }

            bool envRouted = ambientSource != null && ambientSource.outputAudioMixerGroup != null && mixer != null;
            if (ambientSource != null)
            {
                ambientSource.volume = envRouted ? (env * master <= 0.0001f ? 0f : 1f) : (env * master);
            }

            bool uiRouted = uiSource != null && uiSource.outputAudioMixerGroup != null && mixer != null;
            if (uiSource != null)
            {
                uiSource.volume = uiRouted ? (ui * master <= 0.0001f ? 0f : 1f) : (ui * master);
            }

            bool dialRouted = dialogueSource != null && dialogueSource.outputAudioMixerGroup != null && mixer != null;
            if (dialogueSource != null)
            {
                dialogueSource.volume = dialRouted ? (dialogue * master <= 0.0001f ? 0f : 1f) : (dialogue * master);
            }

            bool cinRouted = cinematicSource != null && cinematicSource.outputAudioMixerGroup != null && mixer != null;
            if (cinematicSource != null)
            {
                cinematicSource.volume = cinRouted ? (cinematic * master <= 0.0001f ? 0f : 1f) : (cinematic * master);
            }

            if (activeMusicSource != null && activeMusicSource.isPlaying && musicCrossfadeRoutine == null)
            {
                bool musicRouted = activeMusicSource.outputAudioMixerGroup != null && mixer != null;
                activeMusicSource.volume = musicRouted ? (music * master <= 0.0001f ? 0f : 1f) : (music * master);
            }
        }

        public bool TransitionToSnapshot(string snapshotName, float transitionTime = 0.5f)
        {
            if (string.IsNullOrWhiteSpace(snapshotName)) return false;
            var mixer = EnsureMixerLoaded();
            if (mixer == null) return false;

            var snap = mixer.FindSnapshot(snapshotName);
            if (snap == null) return false;

            _activeSnapshotName = snapshotName;
            float duration = Application.isPlaying ? Mathf.Max(0f, transitionTime) : 0f;
            mixer.TransitionToSnapshots(new[] { snap }, new[] { 1f }, duration);

            ApplyVolumes();
            if (Application.isPlaying && isActiveAndEnabled && duration > 0.01f)
            {
                if (snapshotReapplyRoutine != null) StopCoroutine(snapshotReapplyRoutine);
                snapshotReapplyRoutine = StartCoroutine(ReapplyVolumesAfterSnapshot(duration));
            }
            return true;
        }

        private IEnumerator ReapplyVolumesAfterSnapshot(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyVolumes();
                yield return null;
            }
            ApplyVolumes();
            snapshotReapplyRoutine = null;
        }

        /// <summary>Plays an ambient loop through the Environment bus.</summary>
        public void PlayAmbient(AudioClip clip)
        {
            if (clip == null) return;
            if (ambientSource == null) InitializeSources();
            if (ambientSource == null) return;

            bool envRouted = ambientSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            ambientSource.clip = clip;
            ambientSource.loop = true;
            ambientSource.volume = envRouted ? (ambientVolume * masterVolume <= 0.0001f ? 0f : 1f) : Mathf.Clamp01(ambientVolume) * Mathf.Clamp01(masterVolume);
            if (!ambientSource.isPlaying) ambientSource.Play();
        }

        public void StopAmbient()
        {
            if (ambientSource != null && ambientSource.isPlaying) ambientSource.Stop();
        }

        public void PlayCinematic(AudioClip clip, bool loop = false, float volumeScale = 1f)
        {
            if (clip == null) return;
            if (cinematicSource == null) InitializeSources();
            if (cinematicSource == null) return;

            bool routed = cinematicSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            float gain = routed ? Mathf.Clamp01(volumeScale) : Mathf.Clamp01(volumeScale) * Mathf.Clamp01(cinematicVolume) * Mathf.Clamp01(masterVolume);
            if (gain <= 0.0001f) return;

            if (loop)
            {
                cinematicSource.clip = clip;
                cinematicSource.loop = true;
                cinematicSource.volume = gain;
                cinematicSource.Play();
            }
            else
            {
                cinematicSource.PlayOneShot(clip, gain);
            }
        }

        public void StopCinematic()
        {
            if (cinematicSource != null && cinematicSource.isPlaying)
            {
                cinematicSource.Stop();
            }
        }

        public void PlayMusic(AudioClip clip, float fadeDuration = 1.5f)
        {
            if (clip == null) return;
            if (musicSourceA == null || musicSourceB == null || activeMusicSource == null) InitializeSources();
            if (activeMusicSource != null && activeMusicSource.clip == clip && activeMusicSource.isPlaying) return;

            if (!isActiveAndEnabled) return;

            if (musicCrossfadeRoutine != null) StopCoroutine(musicCrossfadeRoutine);
            musicCrossfadeRoutine = StartCoroutine(CrossfadeMusicRoutine(clip, Mathf.Max(0.01f, fadeDuration)));
        }

        public void StopMusic(float fadeDuration = 0.5f)
        {
            if (!isActiveAndEnabled) return;
            if (musicCrossfadeRoutine != null) StopCoroutine(musicCrossfadeRoutine);
            musicCrossfadeRoutine = StartCoroutine(FadeOutMusicRoutine(Mathf.Max(0.01f, fadeDuration)));
        }

        private IEnumerator FadeOutMusicRoutine(float duration)
        {
            AudioSource a = musicSourceA;
            AudioSource b = musicSourceB;
            float startA = a != null ? a.volume : 0f;
            float startB = b != null ? b.volume : 0f;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (a != null) a.volume = Mathf.Lerp(startA, 0f, t);
                if (b != null) b.volume = Mathf.Lerp(startB, 0f, t);
                yield return null;
            }
            if (a != null) { a.Stop(); a.clip = null; }
            if (b != null) { b.Stop(); b.clip = null; }
            activeMusicSource = musicSourceA;
            musicCrossfadeRoutine = null;
        }

        private IEnumerator CrossfadeMusicRoutine(AudioClip newClip, float duration)
        {
            AudioSource oldSource = activeMusicSource != null ? activeMusicSource : musicSourceA;
            AudioSource newSource = (oldSource == musicSourceA) ? musicSourceB : musicSourceA;

            newSource.clip = newClip;
            newSource.loop = true;
            newSource.volume = 0f;
            if (!newSource.isPlaying) newSource.Play();

            bool routed = newSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            float oldStart = (oldSource != null && oldSource.isPlaying) ? oldSource.volume : 0f;
            float target = routed ? (musicVolume * masterVolume <= 0.0001f ? 0f : 1f) : Mathf.Clamp01(musicVolume) * Mathf.Clamp01(masterVolume);
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime; // menu-safe (Time.timeScale may be 0)
                float t = Mathf.Clamp01(elapsed / duration);
                routed = newSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
                target = routed ? (musicVolume * masterVolume <= 0.0001f ? 0f : 1f) : Mathf.Clamp01(musicVolume) * Mathf.Clamp01(masterVolume);
                newSource.volume = t * target;
                if (oldSource != null && oldSource.isPlaying) oldSource.volume = Mathf.Lerp(oldStart, 0f, t);
                yield return null;
            }

            newSource.volume = target;
            if (oldSource != null && oldSource != newSource)
            {
                oldSource.Stop();
                oldSource.clip = null;
            }
            activeMusicSource = newSource;
            musicCrossfadeRoutine = null;
        }

        public void PlaySFX(AudioClip clip, Vector3 position, float volumeMultiplier = 1f)
        {
            if (clip == null) return;
            EnsureSfxPool();
            if (_sfxPool.Count == 0)
            {
                AudioSource.PlayClipAtPoint(clip, position, sfxVolume * masterVolume * volumeMultiplier);
                return;
            }

            AudioSource pooled = _sfxPool[_sfxPoolCursor % _sfxPool.Count];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Count;
            if (pooled == null) return;

            var sfxGroup = GetMixerGroup("SFX");
            if (sfxGroup != null) pooled.outputAudioMixerGroup = sfxGroup;

            pooled.transform.position = position;
            pooled.spatialBlend = position == Vector3.zero ? 0f : 0.65f;
            bool routed = pooled.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            float gain = routed ? Mathf.Clamp01(volumeMultiplier) : Mathf.Clamp01(sfxVolume * masterVolume * volumeMultiplier);
            if (gain <= 0.0001f) return;

            pooled.PlayOneShot(clip, gain);
        }

        public bool PlayOccupationSFX(string clipKey, Vector3 position, float cooldownSeconds = 0.14f, float volumeScale = 0.9f)
        {
            if (string.IsNullOrWhiteSpace(clipKey)) return false;

            float now = Time.unscaledTime;
            if (cooldownSeconds > 0f && _occupationCooldowns.TryGetValue(clipKey, out float nextAllowed) && now < nextAllowed)
            {
                return false;
            }

            AudioClip clip = LoadCachedClip("Audio/SFX/Occupations/" + clipKey);
            if (clip == null) clip = LoadCachedClip("Audio/Interactions/" + clipKey);
            if (clip == null) return false;

            if (cooldownSeconds > 0f)
            {
                _occupationCooldowns[clipKey] = now + cooldownSeconds;
            }

            PlaySFX(clip, position, volumeScale);
            return true;
        }

        public AudioClip LoadCachedClip(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath)) return null;
            if (_clipCache.TryGetValue(resourcePath, out var cached) && cached != null) return cached;

            var loaded = Resources.Load<AudioClip>(resourcePath);
            if (loaded != null)
            {
                _clipCache[resourcePath] = loaded;
            }
            return loaded;
        }

        public void PlayDialogue(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null) return;
            if (dialogueSource == null) InitializeSources();
            if (dialogueSource == null) return;

            bool routed = dialogueSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            float gain = routed ? Mathf.Clamp01(volumeScale) : Mathf.Clamp01(volumeScale * voiceVolume * masterVolume);
            if (gain <= 0.0001f) return;

            dialogueSource.PlayOneShot(clip, gain);
        }

        public void PlayUISound(AudioClip clip) => PlayUISound(clip, 1f);

        public void PlayUISound(AudioClip clip, float volumeScale)
        {
            if (clip == null) return;
            if (uiSource == null) InitializeSources();
            if (uiSource == null) return;

            bool routed = uiSource.outputAudioMixerGroup != null && EnsureMixerLoaded() != null;
            float gain = routed ? Mathf.Clamp01(volumeScale) : Mathf.Clamp01(volumeScale * uiVolume * masterVolume);
            if (gain <= 0.0001f) return;

            uiSource.PlayOneShot(clip, gain);
        }

        public void SetMasterVolume(float vol) { masterVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetMusicVolume(float vol) { musicVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetAmbientVolume(float vol) { ambientVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetSFXVolume(float vol) { sfxVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetVoiceVolume(float vol) { voiceVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetCinematicVolume(float vol) { cinematicVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
        public void SetUiVolume(float vol) { uiVolume = Mathf.Clamp01(vol); ApplyVolumes(); }
    }
}
