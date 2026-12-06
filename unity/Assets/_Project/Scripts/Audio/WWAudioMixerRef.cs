using UnityEngine;
using UnityEngine.Audio;

namespace WhisperingWilds.Audio
{
    /// <summary>
    /// Runtime Resources bridge referencing the authoritative WW_AudioMixer asset
    /// stored at Assets/_Project/Audio/WW_AudioMixer.mixer.
    /// </summary>
    public sealed class WWAudioMixerRef : ScriptableObject
    {
        public AudioMixer mixer;
    }
}
