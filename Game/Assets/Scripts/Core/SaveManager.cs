using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Persists non-personal exhibition settings (graphics preset and audio levels).
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private const string KeyQuality = "Noosphere_QualityPreset";
        private const string KeyMasterVol = "Noosphere_MasterVol";
        private const string KeySfxVol = "Noosphere_SfxVol";
        private const string KeyMusicVol = "Noosphere_MusicVol";

        public int QualityPreset { get; private set; } = 2;
        public float MasterVolume { get; private set; } = 0.85f;
        public float SfxVolume { get; private set; } = 0.90f;
        public float MusicVolume { get; private set; } = 0.55f;

        public void LoadSettings(int defaultQuality = 2)
        {
            QualityPreset = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, defaultQuality), 0, 2);
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, 0.85f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.90f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, 0.55f));
            ApplyQuality(QualityPreset);
        }

        public void SetQualityPreset(int presetIndex)
        {
            QualityPreset = Mathf.Clamp(presetIndex, 0, 2);
            PlayerPrefs.SetInt(KeyQuality, QualityPreset);
            PlayerPrefs.Save();
            ApplyQuality(QualityPreset);
        }

        public void SetVolumes(float master, float sfx, float music)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            MusicVolume = Mathf.Clamp01(music);
            PlayerPrefs.SetFloat(KeyMasterVol, MasterVolume);
            PlayerPrefs.SetFloat(KeySfxVol, SfxVolume);
            PlayerPrefs.SetFloat(KeyMusicVol, MusicVolume);
            PlayerPrefs.Save();
        }

        private static void ApplyQuality(int presetIndex)
        {
            int maxLevels = QualitySettings.names.Length;
            if (maxLevels <= 0) return;
            // Map 0=Low, 1=Medium, 2=High safely across available Unity quality levels
            int mapped = presetIndex == 0 ? 0 : (presetIndex == 1 ? Mathf.Min(1, maxLevels - 1) : maxLevels - 1);
            QualitySettings.SetQualityLevel(mapped, true);
        }
    }
}
