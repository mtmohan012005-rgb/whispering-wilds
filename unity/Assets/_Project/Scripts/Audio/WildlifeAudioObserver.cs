using UnityEngine;
using WhisperingWilds.Ecology;

namespace WhisperingWilds.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class WildlifeAudioObserver : MonoBehaviour
    {
        [Header("Clips")]
        public AudioClip alertClip;
        public AudioClip ambientCallClip;

        [Header("Acoustic Properties")]
        [Range(0f, 1f)] public float volume = 0.85f;
        public float minDistance = 3.0f;
        public float maxDistance = 35.0f;

        private AudioSource _audioSource;
        private AnimalAIController _aiController;

        private void Awake()
        {
            InitializeAudioSource();
            _aiController = GetComponent<AnimalAIController>();
        }

        public void InitializeAudioSource()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            }

            _audioSource.spatialBlend = 1.0f; // 3D spatialized
            _audioSource.playOnAwake = false;
            _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _audioSource.minDistance = minDistance;
            _audioSource.maxDistance = maxDistance;

            if (AudioManager.Instance != null)
            {
                var sfxGroup = AudioManager.Instance.GetMixerGroup("SFX");
                if (sfxGroup != null)
                {
                    _audioSource.outputAudioMixerGroup = sfxGroup;
                }
            }

            if (ambientCallClip == null)
            {
                ambientCallClip = Resources.Load<AudioClip>("Audio/Wildlife/call_peafowl")
                    ?? Resources.Load<AudioClip>("Audio/Wildlife/call_peacock")
                    ?? Resources.Load<AudioClip>("Audio/Ambience/birds");
            }
            if (alertClip == null)
            {
                alertClip = Resources.Load<AudioClip>("Audio/Wildlife/call_macaque")
                    ?? Resources.Load<AudioClip>("Audio/Wildlife/call_elephant");
            }
        }

        public void PlayAlertCall()
        {
            InitializeAudioSource();
            if (alertClip == null) return;

            _audioSource.PlayOneShot(alertClip, ResolveVolumeScale());
        }

        public void PlayAmbientCall()
        {
            InitializeAudioSource();
            if (ambientCallClip == null) return;

            _audioSource.PlayOneShot(ambientCallClip, ResolveVolumeScale());
        }

        private float ResolveVolumeScale()
        {
            float busVol = volume;
            if (AudioManager.Instance != null)
            {
                bool routed = _audioSource != null && _audioSource.outputAudioMixerGroup != null && AudioManager.Instance.MainMixer != null;
                if (routed)
                {
                    return (AudioManager.Instance.sfxVolume <= 0.0001f || AudioManager.Instance.masterVolume <= 0.0001f)
                        ? 0f
                        : busVol;
                }
                busVol *= AudioManager.Instance.sfxVolume * AudioManager.Instance.masterVolume;
            }
            return Mathf.Clamp01(busVol);
        }
    }
}
