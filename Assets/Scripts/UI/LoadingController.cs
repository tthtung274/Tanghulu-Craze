
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingController : MonoBehaviour
{
    [Header("UI")]
    public Slider loadingSlider;
    public TMP_Text percentText;

    [Header("Animation")]
    public float fakeLoadingTime = 1f;

    private void Start()
    {
        loadingSlider.minValue = 0f;
        loadingSlider.maxValue = 1f;
        loadingSlider.value = 0f;
        loadingSlider.interactable = false;

        percentText.text = "0%";

        StartCoroutine(LoadSceneRoutine());
    }

    private IEnumerator LoadSceneRoutine()
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(
            LoadingManager.targetSceneName
        );

        operation.allowSceneActivation = false;

        float timer = 0f;

        while (timer < fakeLoadingTime)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(
                timer / Mathf.Max(0.01f, fakeLoadingTime)
            );

            loadingSlider.value = progress;
            percentText.text = Mathf.RoundToInt(progress * 100f) + "%";

            yield return null;
        }

        loadingSlider.value = 1f;
        percentText.text = "100%";

        while (operation.progress < 0.9f)
        {
            yield return null;
        }

        yield return new WaitForSeconds(0.3f);

        operation.allowSceneActivation = true;
    }
}
