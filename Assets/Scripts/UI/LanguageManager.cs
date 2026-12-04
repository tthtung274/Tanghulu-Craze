using UnityEngine;
using TMPro;
using System;

public class LanguageManager : MonoBehaviour
{
    public enum Language
    {
        English,
        Vietnamese
    }

    private const string LANGUAGE_KEY = "GameLanguage";

    private static Language currentLanguage;
    private static bool initialized;

    public static Language CurrentLanguage
    {
        get
        {
            Initialize();
            return currentLanguage;
        }
    }

    public static event Action OnLanguageChanged;

    [Serializable]
    public class LocalizedText
    {
        public TMP_Text text;

        [TextArea]
        public string english;

        [TextArea]
        public string vietnamese;
    }

    [Header("Localized Texts")]
    [SerializeField] private LocalizedText[] localizedTexts;

    private static void Initialize()
    {
        if (initialized)
            return;

        currentLanguage = (Language)PlayerPrefs.GetInt(
            LANGUAGE_KEY,
            (int)Language.English
        );

        initialized = true;
    }

    public static void SetLanguage(Language language)
    {
        Initialize();

        if (currentLanguage == language)
            return;

        currentLanguage = language;

        PlayerPrefs.SetInt(LANGUAGE_KEY, (int)language);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke();

        Debug.Log("Language: " + currentLanguage);
    }

    private void OnEnable()
    {
        OnLanguageChanged += UpdateTexts;
        UpdateTexts();
    }

    private void OnDisable()
    {
        OnLanguageChanged -= UpdateTexts;
    }

    public void UpdateTexts()
    {
        if (localizedTexts == null)
            return;

        foreach (LocalizedText item in localizedTexts)
        {
            if (item.text == null)
                continue;

            item.text.text = CurrentLanguage == Language.Vietnamese
                ? item.vietnamese
                : item.english;
        }
    }
}