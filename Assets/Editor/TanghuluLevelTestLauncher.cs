#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mở bằng Tools > Tanghulu Craze > Level Test Launcher.
/// Ghi đúng PlayerPrefs key mà LevelLoader.Awake() đang đọc: LevelToLoad.
/// Tự khôi phục giá trị cũ sau khi thoát Play Mode.
/// </summary>
public class TanghuluLevelTestLauncher : EditorWindow
{
    private const string LevelPrefsKey = "LevelToLoad";
    private const string SessionHadKey = "TanghuluLevelTest_HadLevelToLoad";
    private const string SessionOldValue = "TanghuluLevelTest_OldLevelToLoad";
    private const string SessionPending = "TanghuluLevelTest_PendingRestore";

    private int targetLevel = 1;

    [MenuItem("Tools/Tanghulu Craze/Level Test Launcher")]
    private static void OpenWindow()
    {
        GetWindow<TanghuluLevelTestLauncher>("Level Test");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Tanghulu Craze - Level Test", EditorStyles.boldLabel);
        EditorGUILayout.Space(8);

        targetLevel = Mathf.Max(1,
            EditorGUILayout.IntField("Level muốn test", targetLevel));

        EditorGUILayout.HelpBox(
            "Công cụ ghi PlayerPrefs key 'LevelToLoad' trước khi vào Play Mode. " +
            "Đây là key LevelLoader.Awake() đang sử dụng.",
            MessageType.Info);

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button($"BẮT ĐẦU TEST LEVEL {targetLevel}", GUILayout.Height(32)))
            {
                StartLevelTest();
            }
        }

        if (EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "Đang chạy Play Mode. Nhấn Stop để kết thúc test và khôi phục LevelToLoad cũ.",
                MessageType.Warning);
        }
    }

    private void StartLevelTest()
    {
        if (targetLevel < 1)
        {
            EditorUtility.DisplayDialog("Level không hợp lệ", "Level phải lớn hơn hoặc bằng 1.", "OK");
            return;
        }

        // Lưu trạng thái cũ để khôi phục sau Play Mode.
        bool hadOldValue = PlayerPrefs.HasKey(LevelPrefsKey);
        SessionState.SetBool(SessionHadKey, hadOldValue);

        if (hadOldValue)
            SessionState.SetInt(SessionOldValue, PlayerPrefs.GetInt(LevelPrefsKey));

        SessionState.SetBool(SessionPending, true);

        // LevelLoader.Awake() đọc chính xác key này.
        PlayerPrefs.SetInt(LevelPrefsKey, targetLevel);
        PlayerPrefs.Save();

        Debug.Log($"[LEVEL TEST] Đã đặt {LevelPrefsKey}={targetLevel}. Chuẩn bị vào Play Mode.");
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void RegisterPlayModeCallback()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        if (!SessionState.GetBool(SessionPending, false))
            return;

        bool hadOldValue = SessionState.GetBool(SessionHadKey, false);

        if (hadOldValue)
        {
            PlayerPrefs.SetInt(LevelPrefsKey, SessionState.GetInt(SessionOldValue, 1));
            Debug.Log(
                $"[LEVEL TEST] Đã khôi phục {LevelPrefsKey}={SessionState.GetInt(SessionOldValue, 1)}.");
        }
        else
        {
            PlayerPrefs.DeleteKey(LevelPrefsKey);
            Debug.Log($"[LEVEL TEST] Đã xóa key {LevelPrefsKey} vì trước khi test key này chưa tồn tại.");
        }

        PlayerPrefs.Save();

        SessionState.SetBool(SessionPending, false);
        SessionState.EraseInt(SessionOldValue);
        SessionState.EraseBool(SessionHadKey);
    }
}
#endif
