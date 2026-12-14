#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only command: Tools > Tanghulu Craze > Reset Progress.
/// Put this script in Assets/Editor/ (never attach it to a GameObject).
/// </summary>
public static class TanghuluProgressResetEditor
{
    [MenuItem("Tools/Tanghulu Craze/Reset Progress", false, 200)]
    private static void ResetProgress()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Tanghulu Craze",
                "Please stop Play Mode before resetting progress.",
                "OK");
            return;
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "Reset Tanghulu Craze Progress",
            "Reset level to 1 and set all four Booster counts to 0?\n\n" +
            "Booster unlock rewards will be available again (+3 each on first unlock).\n" +
            "Music, Sound and Language settings will be kept.",
            "Reset Progress",
            "Cancel");

        if (!confirmed) return;

        PlayerPrefs.SetInt("CurrentLevel", 1);
        PlayerPrefs.SetInt("LevelToLoad", 1);

        for (int i = 1; i <= 4; i++)
        {
            PlayerPrefs.SetInt("Booster" + i, 0);
            PlayerPrefs.DeleteKey("BoosterUnlockClaimed" + i);

            // Current BoosterManager V2 state.
            PlayerPrefs.DeleteKey("BoosterUnlockGrantedV2_" + i);
            PlayerPrefs.DeleteKey("BoosterTutorialShownV2_" + i);

            // Legacy tutorial state from earlier versions.
            PlayerPrefs.DeleteKey("BoosterTutorialShown" + i);
        }

        PlayerPrefs.Save();
        Debug.Log("[Tanghulu Craze] Progress reset: Level=1, Booster1..4=0, V2/legacy reward and tutorial flags cleared. Music/Sound/Language unchanged.");
        EditorUtility.DisplayDialog("Tanghulu Craze", "Progress reset successfully.", "OK");
    }
}
#endif
