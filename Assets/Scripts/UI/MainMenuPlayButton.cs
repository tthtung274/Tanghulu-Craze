using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MainMenuPlayButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text buttonText;

    [Header("English")]
    [SerializeField] private string englishLevelPrefix = "Level ";
    [SerializeField] private string englishDefaultText = "Play";

    [Header("Vietnamese")]
    [SerializeField] private string vietnameseLevelPrefix = "Cấp độ ";
    [SerializeField] private string vietnameseDefaultText = "Chơi";

    private void Awake()
    {
        if (playButton == null)
            playButton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        LanguageManager.OnLanguageChanged += UpdateButtonText;
        UpdateButtonText();
    }

    private void Start()
    {
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayButtonClicked);
    }

    private void OnDisable()
    {
        LanguageManager.OnLanguageChanged -= UpdateButtonText;
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(OnPlayButtonClicked);
    }

    private void UpdateButtonText()
    {
        if (buttonText == null)
            return;

        int currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);

        bool isVietnamese =
            LanguageManager.CurrentLanguage ==
            LanguageManager.Language.Vietnamese;

        string levelPrefix = isVietnamese
            ? vietnameseLevelPrefix
            : englishLevelPrefix;

        string defaultText = isVietnamese
            ? vietnameseDefaultText
            : englishDefaultText;

        if (currentLevel >= 1)
        {
            buttonText.text = levelPrefix + currentLevel;
        }
        else
        {
            buttonText.text = defaultText;
        }

        Debug.Log("Play Button Text: " + buttonText.text);
    }

    private void OnPlayButtonClicked()
    {
        int levelToPlay = PlayerPrefs.GetInt("CurrentLevel", 1);

        PlayerPrefs.SetInt("LevelToLoad", levelToPlay);
        PlayerPrefs.Save();

        Debug.Log("Loading Level: " + levelToPlay);

        LoadingManager.LoadScene("Gameplay");
    }
}