using UnityEngine;
using WhisperingWilds.Audio;
using WhisperingWilds.Localization;

namespace WhisperingWilds.NPC
{
    /// <summary>
    /// Procedural/localized NPC voice cue player routed to the Dialogue mixer bus.
    /// Supports English & Tamil localized vocalizations, occupation/role selection,
    /// cooldown throttling so social chatter never overlaps harshly.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class NPCVoiceBarkPlayer : MonoBehaviour
    {
        [Header("Voice Performance Asset (Optional Override)")]
        [Tooltip("Optional character-specific override clip. When null, localized EN/TA procedural cues are loaded automatically.")]
        public AudioClip speechClip;

        [Header("Audio Settings")]
        [Range(0f, 1f)] public float baseVolume = 0.85f;
        public float minDistance = 2.0f;
        public float maxDistance = 16.0f;
        public float minBarkCooldown = 0.8f;

        private AudioSource _audioSource;
        private float _lastPlayedAt = -999f;

        private void Awake()
        {
            InitializeAudioSource();
        }

        public void InitializeAudioSource()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            }

            _audioSource.spatialBlend = 0.75f;
            _audioSource.playOnAwake = false;
            _audioSource.minDistance = minDistance;
            _audioSource.maxDistance = maxDistance;

            if (AudioManager.Instance != null)
            {
                var dialogueGroup = AudioManager.Instance.GetMixerGroup("Dialogue");
                if (dialogueGroup != null)
                {
                    _audioSource.outputAudioMixerGroup = dialogueGroup;
                }
            }
        }

        public static bool IsTamilActive()
        {
            return LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
        }

        public static AudioClip LoadLocalizedCueClip(string cueName, bool tamil)
        {
            string folder = tamil ? "TA" : "EN";
            return Resources.Load<AudioClip>($"Audio/Voice/{folder}/{cueName}")
                ?? Resources.Load<AudioClip>($"Audio/Voice/EN/{cueName}");
        }

        public void PlayGreetingBark()
        {
            var npc = GetComponent<NPCCharacter>();
            NPCOccupation occupation = npc != null ? npc.Occupation : NPCOccupation.Resident;
            PlayGreetingBark(occupation, IsTamilActive());
        }

        public void PlayGreetingBark(NPCOccupation occupation, bool tamil)
        {
            string cueName = ResolveOccupationCueKey(occupation, isGreeting: true);
            PlayCueClip(speechClip != null ? speechClip : LoadLocalizedCueClip(cueName, tamil), 1.0f);
        }

        public void PlayDialogueCue(NPCOccupation occupation, bool tamil)
        {
            string cueName = ResolveOccupationCueKey(occupation, isGreeting: false);
            PlayCueClip(speechClip != null ? speechClip : LoadLocalizedCueClip(cueName, tamil), 0.9f);
        }

        public void PlayAmbientChatter(NPCOccupation occupation, bool tamil)
        {
            AudioClip clip = LoadLocalizedCueClip("chatter_murmur", tamil)
                ?? LoadLocalizedCueClip(ResolveOccupationCueKey(occupation, false), tamil);
            PlayCueClip(clip, 0.7f);
        }

        private static string ResolveOccupationCueKey(NPCOccupation occupation, bool isGreeting)
        {
            if (isGreeting) return "greet_warm";

            return occupation switch
            {
                NPCOccupation.Elder => "dialogue_elder",
                NPCOccupation.CraftWorker
                    or NPCOccupation.Shopkeeper
                    or NPCOccupation.MarketSeller
                    or NPCOccupation.Cook => "dialogue_artisan",
                _ => "greet_warm"
            };
        }

        private void PlayCueClip(AudioClip clip, float volumeScale)
        {
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (minBarkCooldown > 0f && (now - _lastPlayedAt) < minBarkCooldown)
            {
                return;
            }
            _lastPlayedAt = now;

            InitializeAudioSource();

            float vol = baseVolume * Mathf.Clamp01(volumeScale);
            if (AudioManager.Instance != null)
            {
                bool routed = _audioSource != null && _audioSource.outputAudioMixerGroup != null && AudioManager.Instance.MainMixer != null;
                if (routed)
                {
                    if (AudioManager.Instance.voiceVolume <= 0.0001f || AudioManager.Instance.masterVolume <= 0.0001f)
                    {
                        return;
                    }
                }
                else
                {
                    vol *= AudioManager.Instance.voiceVolume * AudioManager.Instance.masterVolume;
                }
            }

            if (vol > 0.001f && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip, vol);
            }
        }
    }
}
