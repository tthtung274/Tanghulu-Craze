using UnityEngine;
using UnityEngine.UI;

public class LanguagePopupManager : MonoBehaviour
{
    [Header("Main UI")]
    [SerializeField] private GameObject musicImage;
    [SerializeField] private GameObject soundImage;
    [SerializeField] private Button languageButton;

    [Header("Language Buttons")]
    [SerializeField] private Button vietnameseButton;
    [SerializeField] private Button englishButton;

    private void Awake()
    {
        Debug.Log($"LanguagePopupManager: {gameObject.name}", this);

        if (musicImage == null)
            Debug.LogError("Music Image is NULL!", this);

        if (soundImage == null)
            Debug.LogError("Sound Image is NULL!", this);

        if (languageButton == null)
            Debug.LogError("Language Button is NULL!", this);

        if (vietnameseButton == null)
            Debug.LogError("Vietnamese Button is NULL!", this);

        if (englishButton == null)
            Debug.LogError("English Button is NULL!", this);

        if (musicImage == null ||
            soundImage == null ||
            languageButton == null ||
            vietnameseButton == null ||
            englishButton == null)
        {
            enabled = false;
            return;
        }

        languageButton.onClick.AddListener(ShowLanguages);
        vietnameseButton.onClick.AddListener(SelectVietnamese);
        englishButton.onClick.AddListener(SelectEnglish);
    }

    private void OnEnable()
    {
        HideLanguages();
    }

    private void ShowLanguages()
    {
        musicImage.SetActive(false);
        soundImage.SetActive(false);
        languageButton.gameObject.SetActive(false);

        vietnameseButton.gameObject.SetActive(true);
        englishButton.gameObject.SetActive(true);
    }

    private void SelectVietnamese()
    {
        LanguageManager.SetLanguage(
            LanguageManager.Language.Vietnamese
        );

        HideLanguages();
    }

    private void SelectEnglish()
    {
        LanguageManager.SetLanguage(
            LanguageManager.Language.English
        );

        HideLanguages();
    }

    private void HideLanguages()
    {
        musicImage.SetActive(true);
        soundImage.SetActive(true);
        languageButton.gameObject.SetActive(true);

        vietnameseButton.gameObject.SetActive(false);
        englishButton.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (languageButton != null)
            languageButton.onClick.RemoveListener(ShowLanguages);

        if (vietnameseButton != null)
            vietnameseButton.onClick.RemoveListener(SelectVietnamese);

        if (englishButton != null)
            englishButton.onClick.RemoveListener(SelectEnglish);
    }
}