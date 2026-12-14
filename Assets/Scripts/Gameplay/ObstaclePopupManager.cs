using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Displays exactly one obstacle tutorial for the configured level.
// Does not modify any RectTransform or layout properties.
public class ObstaclePopupManager : MonoBehaviour
{
    [Header("Obstacle Info Panel")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button gotItButton;
    [SerializeField] private TMP_Text gotItButtonText;
    [SerializeField] private ScoreManager scoreManager;

    private bool isOpen;
    private bool pausedByPopup;
    private int lastCloseFrame = -1;
    private int currentTutorialLevel = -1;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
        BindButton();
    }

    private void OnEnable()
    {
        LanguageManager.OnLanguageChanged += RefreshLocalizedContent;
        BindButton();
    }

    private void OnDisable()
    {
        LanguageManager.OnLanguageChanged -= RefreshLocalizedContent;
    }

    private void BindButton()
    {
        if (panel == null) return;

        if (gotItButton == null)
        {
            Transform buttonTransform = panel.transform.Find("BtnGotIt");
            if (buttonTransform != null)
                gotItButton = buttonTransform.GetComponent<Button>();
        }

        if (gotItButtonText == null && gotItButton != null)
            gotItButtonText = gotItButton.GetComponentInChildren<TMP_Text>(true);

        if (gotItButton != null)
        {
            gotItButton.onClick.RemoveListener(Close);
            gotItButton.onClick.AddListener(Close);
            gotItButton.interactable = true;
        }
        else
        {
            Debug.LogError("[ObstaclePopup] BtnGotIt Button is missing.", this);
        }
    }

    public void ShowForLevel(LevelData data)
    {
        // Always clear previous state before deciding whether this level owns a tutorial.
        isOpen = false;
        pausedByPopup = false;
        if (panel != null) panel.SetActive(false);

        if (data == null) return;

        // One level = one obstacle tutorial. Never replay tutorials from earlier levels.
        string title;
        string description;
        if (!TryGetTutorial(data.level, out title, out description))
            return;

        if (panel == null)
        {
            Debug.LogError("[ObstaclePopup] ObstacleInfoPanel is not assigned.", this);
            return;
        }

        if (scoreManager == null)
            scoreManager = FindObjectOfType<ScoreManager>();

        currentTutorialLevel = data.level;

        pausedByPopup = scoreManager != null && scoreManager.IsGameActive();
        if (pausedByPopup) scoreManager.PauseGame();

        RefreshLocalizedContent();
        if (gotItButtonText != null) gotItButtonText.text = "Đã hiểu";

        isOpen = true;
        panel.SetActive(true);
        BindButton();

        Debug.Log($"[ObstaclePopup] Showing obstacle tutorial for level {data.level}: {title}", this);
    }

    private bool TryGetTutorial(int level, out string title, out string description)
    {
        switch (level)
        {
            case 2:
                title = "Food Lock";
                description = "Match 3 candies of the same type shown on the lock to unlock it.";
                return true;
            case 5:
                title = "Hard Lock";
                description = "Hard Locks cannot be moved or unlocked. Continue by using the other trays.";
                return true;
            case 9:
                title = "Ice";
                description = "Each valid match of 3 removes one layer of ice from every frozen candy currently visible on the trays. Ice on plates is not affected.";
                return true;
            case 15:
                title = "Shipper Order";
                description = "Complete all candies in the order before the timer runs out. The level fails if the order expires.";
                return true;
            default:
                title = null;
                description = null;
                return false;
        }
    }

    private void RefreshLocalizedContent()
    {
        if (gotItButtonText != null)
            gotItButtonText.text = "Đã hiểu";

        if (currentTutorialLevel < 0) return;

        string englishTitle;
        string englishDescription;
        if (!TryGetTutorial(currentTutorialLevel, out englishTitle, out englishDescription)) return;

        string vietnameseTitle;
        string vietnameseDescription;
        switch (currentTutorialLevel)
        {
            case 2:
                vietnameseTitle = "Khóa thức ăn";
                vietnameseDescription = "Ghép 3 món cùng loại được hiển thị trên ổ khóa để mở khóa.";
                break;
            case 5:
                vietnameseTitle = "Khóa cứng";
                vietnameseDescription = "Khóa cứng không thể di chuyển hoặc mở. Hãy tiếp tục bằng cách sử dụng các khay khác.";
                break;
            case 9:
                vietnameseTitle = "Đóng băng";
                vietnameseDescription = "Mỗi lần ghép hợp lệ 3 món sẽ phá 1 lớp băng trên tất cả món đang bị đóng băng và hiển thị trên khay. Băng trên đĩa không bị ảnh hưởng.";
                break;
            case 15:
                vietnameseTitle = "Đơn hàng Shipper";
                vietnameseDescription = "Hoàn thành tất cả món trong đơn hàng trước khi hết giờ. Màn chơi sẽ thất bại nếu đơn hàng hết thời gian.";
                break;
            default:
                return;
        }

        if (titleText != null)
            titleText.text = LanguageManager.GetLocalizedText(englishTitle, vietnameseTitle);
        if (descriptionText != null)
            descriptionText.text = LanguageManager.GetLocalizedText(englishDescription, vietnameseDescription);
    }

    private void Update()
    {
        if (!isOpen || panel == null || !panel.activeInHierarchy || gotItButton == null)
            return;

        Vector2 pointerPosition;
        bool pointerDown = false;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                pointerPosition = touch.position;
                pointerDown = true;
            }
            else pointerPosition = Vector2.zero;
        }
        else
        {
            pointerPosition = Input.mousePosition;
            pointerDown = Input.GetMouseButtonDown(0);
        }

        if (!pointerDown) return;

        RectTransform buttonRect = gotItButton.transform as RectTransform;
        if (buttonRect == null) return;

        Canvas canvas = gotItButton.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        if (RectTransformUtility.RectangleContainsScreenPoint(buttonRect, pointerPosition, eventCamera))
            Close();
    }

    public void Close()
    {
        if (lastCloseFrame == Time.frameCount) return;
        lastCloseFrame = Time.frameCount;

        if (!isOpen) return;

        isOpen = false;
        if (panel != null) panel.SetActive(false);

        if (pausedByPopup && scoreManager != null && scoreManager.IsGamePaused())
            scoreManager.ResumeGame();

        pausedByPopup = false;
        Debug.Log("[ObstaclePopup] Closed.", this);
    }

    private void OnDestroy()
    {
        if (gotItButton != null)
            gotItButton.onClick.RemoveListener(Close);
    }
}
