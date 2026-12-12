using UnityEngine;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.Audio
{
    /// <summary>
    /// Plays synthesized futuristic UI/gameplay SFX and seamless ambient Noosphere music.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Clips")]
        public AudioClip ambientClip;
        public AudioClip uiHoverClip;
        public AudioClip uiClickClip;
        public AudioClip uiBackClip;
        public AudioClip correctClip;
        public AudioClip wrongClip;
        public AudioClip nodeActivateClip;
        public AudioClip finaleClip;
        public AudioClip footstepClip;

        private SaveManager _saveManager;

        public void Initialize(SaveManager saveManager)
        {
            _saveManager = saveManager;
            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            ApplyVolumes();

            if (ambientClip != null && !ambientSource.isPlaying)
            {
                ambientSource.clip = ambientClip;
                ambientSource.Play();
            }
        }

        public void ApplyVolumes()
        {
            float master = _saveManager != null ? _saveManager.MasterVolume : 0.85f;
            float sfx = _saveManager != null ? _saveManager.SfxVolume : 0.90f;
            float music = _saveManager != null ? _saveManager.MusicVolume : 0.55f;

            AudioListener.volume = master;
            if (sfxSource != null) sfxSource.volume = sfx;
            if (ambientSource != null) ambientSource.volume = music;
        }

        public void PlayHover() => PlayOneShot(uiHoverClip, 0.45f);
        public void PlayClick() => PlayOneShot(uiClickClip, 0.75f);
        public void PlayBack() => PlayOneShot(uiBackClip, 0.70f);
        public void PlayCorrect() => PlayOneShot(correctClip, 0.90f);
        public void PlayWrong() => PlayOneShot(wrongClip, 0.75f);
        public void PlayNodeActivate() => PlayOneShot(nodeActivateClip, 0.95f);
        public void PlayFinale() => PlayOneShot(finaleClip, 1.0f);
        public void PlayFootstep() => PlayOneShot(footstepClip, 0.25f);

        private void PlayOneShot(AudioClip clip, float scale)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, scale);
        }
    }
}
