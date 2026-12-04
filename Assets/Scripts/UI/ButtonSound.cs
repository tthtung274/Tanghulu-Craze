
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour
{
    [Header("Button Sound")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private Button button;
    private static AudioSource audioSource;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (audioSource == null)
        {
            GameObject soundObject = new GameObject("ButtonSoundAudio");
            DontDestroyOnLoad(soundObject);

            audioSource = soundObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        button.onClick.AddListener(PlaySound);
    }

    private void PlaySound()
    {
        if (PlayerPrefs.GetInt("SoundEnabled", 1) == 0)
            return;

        if (clickSound != null && audioSource != null)
            audioSource.PlayOneShot(clickSound, volume);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(PlaySound);
    }
}
