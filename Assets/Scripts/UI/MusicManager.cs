
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Background Music")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

    private AudioSource audioSource;

    private const string MusicKey = "MusicEnabled";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.clip = backgroundMusic;
        audioSource.volume = volume;

        // Đọc trạng thái đã lưu ngay từ đầu
        bool musicEnabled = PlayerPrefs.GetInt(MusicKey, 1) == 1;

        if (musicEnabled)
            audioSource.Play();
        else
            audioSource.Stop();

        Debug.Log(
            "[MusicManager] Awake - Music: " +
            (musicEnabled ? "ON" : "OFF")
        );
    }

    public void SetMusic(bool enabled)
    {
        PlayerPrefs.SetInt(MusicKey, enabled ? 1 : 0);
        PlayerPrefs.Save();

        if (audioSource == null)
            return;

        if (enabled)
        {
            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        else
        {
            audioSource.Stop();
        }

        Debug.Log(
            "[MusicManager] SetMusic: " +
            (enabled ? "ON" : "OFF")
        );
    }
}
