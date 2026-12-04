
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LosePopupSound : MonoBehaviour
{
    [Header("Lose Sound")]
    [SerializeField] private AudioClip loseSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    private void OnEnable()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (PlayerPrefs.GetInt("SoundEnabled", 1) == 0)
            return;

        if (loseSound != null)
        {
            audioSource.Stop();
            audioSource.clip = loseSound;
            audioSource.volume = volume;
            audioSource.Play();
        }
    }

    private void OnDisable()
    {
        if (audioSource != null)
            audioSource.Stop();
    }
}
