using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Text/content only. All positions, sizes, anchors, font sizes and scales
// are controlled by the Unity Inspector, never changed by this script.
public class BoosterUnlockPopup : MonoBehaviour
{
    [Header("Popup References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text rewardText;
    [SerializeField] private Image boosterIcon;
    [SerializeField] private Sprite[] icons = new Sprite[4];
    [SerializeField] private Button gotItButton;
    [SerializeField] private TMP_Text gotItButtonText;
    [SerializeField] private ScoreManager scoreManager;

    // Kept to preserve old scene serialization; intentionally unused.
    [HideInInspector, SerializeField] private bool autoArrangeLayout = false;

    private struct TutorialRequest
    {
        public int boosterIndex;
        public bool firstTime;
    }

    private readonly Queue<TutorialRequest> pending = new Queue<TutorialRequest>();
    private bool open;
    private int currentBoosterIndex = -1;
    private bool pausedByPopup;
    private int lastCloseFrame = -1;

    private static readonly string[] EnglishNames =
    {
        "Random Triple Clear", "Shuffle", "Food Purge", "Order Complete"
    };

    private static readonly string[] VietnameseNames =
    {
        "Xóa 3 món ngẫu nhiên", "Xáo trộn", "Xóa toàn bộ món cùng loại", "Hoàn thành đơn"
    };

    private static readonly string[] EnglishDescriptions =
    {
        "Clears 3 matching candies from unlocked trays.",
        "Shuffles candies on trays and inside plates.",
        "Choose a candy to remove all visible candies of its type.",
        "Instantly completes the active Shipper order."
    };

    private static readonly string[] VietnameseDescriptions =
    {
        "Xóa 3 món giống nhau khỏi các khay không bị khóa.",
        "Xáo trộn các món trên khay và bên trong đĩa.",
        "Chọn một món để xóa tất cả món cùng loại đang hiển thị.",
        "Hoàn thành ngay đơn Shipper đang hoạt động."
    };

    private void OnEnable()
    {
        LanguageManager.OnLanguageChanged += RefreshLocalizedContent;
        BindGotItButton();
    }

    private void OnDisable()
    {
        LanguageManager.OnLanguageChanged -= RefreshLocalizedContent;
    }

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
        BindGotItButton();
    }


    private void BindGotItButton()
    {
        // Rebind without duplicating listeners. No layout/size changes.
        if (gotItButton == null && panel != null)
        {
            Transform button = panel.transform.Find("BtnGotIt");
            if (button != null) gotItButton = button.GetComponent<Button>();
        }
        if (gotItButton == null)
        {
            Debug.LogError("[BOOSTER POPUP] BtnGotIt Button missing! Assign Got It Button in Inspector.", this);
            return;
        }
        if (gotItButtonText == null) gotItButtonText = gotItButton.GetComponentInChildren<TMP_Text>(true);
        RefreshLocalizedContent();
        gotItButton.onClick.RemoveListener(Close);
        gotItButton.onClick.AddListener(Close);
        gotItButton.interactable = true;
        Debug.Log("[BOOSTER POPUP] Got It OnClick listener bound.", this);
    }


    private void Update()
    {
        // Fallback for scenes where the EventSystem/Button click is not being
        // delivered (for example, a blocking Graphic or missing UI input module).
        if (!open || panel == null || !panel.activeInHierarchy || gotItButton == null)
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
        Camera eventCamera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera;

        if (RectTransformUtility.RectangleContainsScreenPoint(buttonRect, pointerPosition, eventCamera))
        {
            Debug.Log("[BOOSTER POPUP DEBUG] Got It pointer fallback detected.", this);
            Close();
        }
    }

    private void OnDestroy()
    {
        if (gotItButton != null) gotItButton.onClick.RemoveListener(Close);
    }

    [ContextMenu("DEBUG: Show Booster 1 Tutorial")]
    private void DebugShowBooster1() { Enqueue(1, false); }

    public void Enqueue(int boosterIndex) { TryEnqueue(boosterIndex, false); }

    public void Enqueue(int boosterIndex, bool firstTime) { TryEnqueue(boosterIndex, firstTime); }

    // Returns false when the popup cannot be displayed, so the caller does not
    // permanently mark the tutorial as shown.
    public bool TryEnqueue(int boosterIndex, bool firstTime = false)
    {
        if (boosterIndex < 1 || boosterIndex > 4)
        {
            Debug.LogError($"[BoosterPopup] Invalid booster index {boosterIndex}.", this);
            return false;
        }

        if (panel == null)
        {
            Debug.LogError("[BoosterPopup] Panel is not assigned in the Inspector.", this);
            return false;
        }

        pending.Enqueue(new TutorialRequest
        {
            boosterIndex = boosterIndex,
            firstTime = firstTime
        });
        if (!open) ShowNext();
        return true;
    }

    private void ShowNext()
    {
        if (pending.Count == 0)
        {
            open = false;
            if (panel != null) panel.SetActive(false);
            if (pausedByPopup && scoreManager != null && scoreManager.IsGamePaused())
                scoreManager.ResumeGame();
            pausedByPopup = false;
            return;
        }

        if (panel == null)
        {
            Debug.LogError("[BoosterPopup] Panel is not assigned.", this);
            pending.Clear();
            open = false;
            return;
        }

        TutorialRequest request = pending.Dequeue();
        int index = request.boosterIndex - 1;
        currentBoosterIndex = index;

        if (!open)
        {
            if (scoreManager == null) scoreManager = FindObjectOfType<ScoreManager>();
            pausedByPopup = scoreManager != null && scoreManager.IsGameActive();
            if (pausedByPopup) scoreManager.PauseGame();
        }

        open = true;

        // Only change content, not presentation or RectTransform properties.
        RefreshLocalizedContent();
        if (rewardText != null)
            rewardText.text = "+3";

        if (boosterIcon != null)
        {
            Sprite sprite = icons != null && index < icons.Length ? icons[index] : null;
            boosterIcon.sprite = sprite;
            boosterIcon.enabled = sprite != null;
        }

        panel.SetActive(true);
        BindGotItButton();
        Debug.Log($"[BOOSTER POPUP] OPEN booster={request.boosterIndex}, active={panel.activeInHierarchy}", this);
    }

    private void RefreshLocalizedContent()
    {
        if (gotItButtonText != null)
            gotItButtonText.text = LanguageManager.GetLocalizedText("Got it", "Đã hiểu");

        if (currentBoosterIndex < 0 || currentBoosterIndex >= 4) return;

        if (titleText != null)
            titleText.text = LanguageManager.GetLocalizedText(
                EnglishNames[currentBoosterIndex], VietnameseNames[currentBoosterIndex]);

        if (descriptionText != null)
            descriptionText.text = LanguageManager.GetLocalizedText(
                EnglishDescriptions[currentBoosterIndex], VietnameseDescriptions[currentBoosterIndex]);
    }

    public void Close()
    {
        // Prevent the Button OnClick and pointer fallback from closing two
        // queued tutorials from the same physical click.
        if (lastCloseFrame == Time.frameCount) return;
        lastCloseFrame = Time.frameCount;

        Debug.Log($"[BOOSTER POPUP DEBUG] Close invoked | open={open} | queued={pending.Count}", this);
        if (!open)
        {
            if (panel != null) panel.SetActive(false);
            return;
        }

        if (panel != null) panel.SetActive(false);
        ShowNext();
        Debug.Log($"[BOOSTER POPUP DEBUG] Close finished | panelActive={(panel != null && panel.activeInHierarchy)}", this);
    }
}
