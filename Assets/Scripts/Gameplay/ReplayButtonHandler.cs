
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ReplayButtonHandler : MonoBehaviour
{
    private Button btn;

    private void Start()
    {
        btn = GetComponent<Button>();

        // Không xóa listener của ButtonSound
        btn.onClick.AddListener(OnReplayClick);
    }

    private void OnDestroy()
    {
        if (btn != null)
            btn.onClick.RemoveListener(OnReplayClick);
    }

    private void OnReplayClick()
    {
        Debug.Log("=== REPLAY BUTTON PRESSED ===");

        PopupManager popupManager = FindObjectOfType<PopupManager>();

        if (popupManager != null)
        {
            popupManager.OnReplayButtonClick();
        }
        else
        {
            Debug.LogError("Cannot find PopupManager!");

            GameObject pausePopup = GameObject.Find("PausePopup");
            if (pausePopup != null)
                pausePopup.SetActive(false);

            LevelLoader levelLoader = FindObjectOfType<LevelLoader>();
            if (levelLoader != null)
                levelLoader.ReloadCurrentLevel();

            if (ScoreManager.Instance != null)
                ScoreManager.Instance.ReplayGame();
        }
    }
}
