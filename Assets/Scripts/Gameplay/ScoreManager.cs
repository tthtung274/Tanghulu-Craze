using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text timeText;
    public TMP_Text stepText;
    [Header("Popup Panels")]
    public GameObject winPanel;
    public GameObject defeatPanel;
    [Header("Win Panel Button")]
    public Button nextLevelButton;

    private int currentSteps;
    private int currentTime;
    private int totalTime;
    private int totalSteps;
    private bool isGameActive;
    private bool isGameFinished;
    private bool isGamePaused;
    private Coroutine timerCoroutine;
    private DragDropManager dragDropManager;
    public Action<int> OnStepUpdated;
    public Action OnGameWin;
    public Action OnGameDefeat;
    public static ScoreManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        dragDropManager = FindObjectOfType<DragDropManager>();
    }
    private void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevelButtonClicked);
        LoadDataFromUI();
    }
    private void OnNextLevelButtonClicked()
    {
        LevelLoader loader = FindObjectOfType<LevelLoader>();
        if (loader == null) return;
        PlayerPrefs.SetInt("CurrentLevel", loader.currentLevel + 1);
        PlayerPrefs.Save();
        LoadingManager.LoadScene("MainMenu");
    }
    private void LoadDataFromUI()
    {
        if (stepText != null)
        {
            string[] parts = stepText.text.Split('/');
            if (parts.Length == 2)
            {
                int.TryParse(parts[0], out currentSteps);
                int.TryParse(parts[1], out totalSteps);
            }
        }
        if (timeText != null)
        {
            string[] parts = timeText.text.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out int m) && int.TryParse(parts[1], out int s))
                currentTime = totalTime = m * 60 + s;
        }
        isGameActive = false;
        isGameFinished = false;
        isGamePaused = false;
    }
    public void RefreshFromUI()
    {
        LoadDataFromUI();
        StopTimer();
    }
    private void Update()
    {
        if (!isGameActive && !isGameFinished && !isGamePaused && dragDropManager != null && Input.GetMouseButtonDown(0))
            StartGame();
    }
    public void StartGame()
    {
        if (isGameFinished || isGameActive || isGamePaused) return;
        LoadDataFromUI();
        isGameActive = true;
        StopTimer();
        timerCoroutine = StartCoroutine(CountdownTimer());
    }
    public void PauseGame()
    {
        if (!isGameActive || isGameFinished) return;
        isGamePaused = true;
        isGameActive = false;
        StopTimer();
    }
    public void ResumeGame()
    {
        if (isGameFinished || !isGamePaused) return;
        isGamePaused = false;
        isGameActive = true;
        StopTimer();
        timerCoroutine = StartCoroutine(CountdownTimer());
    }
    public void ReplayGame()
    {
        StopTimer();
        isGameActive = false;
        isGameFinished = false;
        isGamePaused = false;
        currentSteps = 0;
        currentTime = totalTime;
        UpdateStepDisplay();
        UpdateTimeDisplay();
        if (winPanel != null) winPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
    }
    private void StopTimer()
    {
        if (timerCoroutine != null) { StopCoroutine(timerCoroutine); timerCoroutine = null; }
    }
    private IEnumerator CountdownTimer()
    {
        while (currentTime > 0 && !isGameFinished && !isGamePaused)
        {
            yield return new WaitForSeconds(1);
            if (isGameActive && !isGameFinished && !isGamePaused)
            {
                currentTime--;
                UpdateTimeDisplay();
            }
        }
        if (currentTime <= 0 && isGameActive && !isGameFinished) Defeat();
    }
    public void AddStep()
    {
        if (!IsGameActive()) return;
        currentSteps++;
        UpdateStepDisplay();
        OnStepUpdated?.Invoke(currentSteps);
        CheckForWin();
    }
    // With boosters, number of matches can be smaller than perfect.
    // Do not require currentSteps == totalSteps: win when food actually cleared.
    public void CheckForWin()
    {
        if (!IsGameActive()) return;
        foreach (TrayFoodSlot slot in FindObjectsOfType<TrayFoodSlot>())
            if (slot != null && !slot.IsEmpty()) return;
        foreach (TrayManager tray in FindObjectsOfType<TrayManager>())
        {
            Transform col = tray.transform.Find("PlateCol");
            if (col == null) continue;
            foreach (Transform plate in col)
            {
                if (!plate.gameObject.activeInHierarchy) continue;
                foreach (Transform t in plate.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "PlateFood" || t.childCount == 0) continue;
                    SpriteRenderer sr = t.GetChild(0).GetComponent<SpriteRenderer>();
                    if (sr != null && sr.enabled && sr.sprite != null) return;
                }
            }
        }
        ShipperManager shipper = FindObjectOfType<ShipperManager>(true);
        if (shipper != null && !shipper.IsComplete) return;
        Win();
    }
    private void Win()
    {
        if (isGameFinished) return;
        isGameActive = false; isGameFinished = true; isGamePaused = false;
        StopTimer();
        if (winPanel != null) winPanel.SetActive(true);
        OnGameWin?.Invoke();
        Debug.Log("You win!");
    }
    public void FailGame() => Defeat();
    private void Defeat()
    {
        if (isGameFinished) return;
        isGameActive = false; isGameFinished = true; isGamePaused = false;
        StopTimer();
        if (defeatPanel != null) defeatPanel.SetActive(true);
        OnGameDefeat?.Invoke();
        Debug.Log("You lose!");
    }
    private void UpdateStepDisplay() { if (stepText != null) stepText.text = $"{currentSteps}/{totalSteps}"; }
    private void UpdateTimeDisplay() { if (timeText != null) timeText.text = $"{currentTime / 60:00}:{currentTime % 60:00}"; }
    public void ResetGame()
    {
        RefreshFromUI();
        if (winPanel != null) winPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
    }
    public bool IsGameActive() => isGameActive && !isGameFinished && !isGamePaused;
    public bool IsGamePaused() => isGamePaused;
    public int GetCurrentSteps() => currentSteps;
    public int GetTotalSteps() => totalSteps;
    public void SetTotalSteps(int steps) { totalSteps = steps; UpdateStepDisplay(); }
}
