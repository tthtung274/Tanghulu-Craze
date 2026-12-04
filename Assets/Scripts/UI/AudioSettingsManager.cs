
using UnityEngine;

public class AudioSettingsManager : MonoBehaviour
{
    [Header("Audio Toggles")]
    [SerializeField] private ToggleSwitch musicToggle;
    [SerializeField] private ToggleSwitch soundToggle;

    private const string MusicKey = "MusicEnabled";
    private const string SoundKey = "SoundEnabled";

    private void Awake()
    {
        SyncToggleStates();
    }

    private void OnEnable()
    {
        SyncToggleStates();

        if (musicToggle != null)
            musicToggle.OnValueChanged.AddListener(OnMusicChanged);

        if (soundToggle != null)
            soundToggle.OnValueChanged.AddListener(OnSoundChanged);
    }

    private void OnDisable()
    {
        if (musicToggle != null)
            musicToggle.OnValueChanged.RemoveListener(OnMusicChanged);

        if (soundToggle != null)
            soundToggle.OnValueChanged.RemoveListener(OnSoundChanged);
    }

    private void SyncToggleStates()
    {
        bool musicEnabled =
            PlayerPrefs.GetInt(MusicKey, 1) == 1;

        bool soundEnabled =
            PlayerPrefs.GetInt(SoundKey, 1) == 1;

        // Không chạy animation khi khôi phục trạng thái
        if (musicToggle != null)
            musicToggle.SetIsOn(musicEnabled, false, false);

        if (soundToggle != null)
            soundToggle.SetIsOn(soundEnabled, false, false);
    }

    private void OnMusicChanged(bool enabled)
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetMusic(enabled);
        }
        else
        {
            PlayerPrefs.SetInt(MusicKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private void OnSoundChanged(bool enabled)
    {
        PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
