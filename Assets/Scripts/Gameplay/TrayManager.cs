
using System.Collections.Generic;
using UnityEngine;

public class TrayManager : MonoBehaviour
{
    public List<TrayFoodSlot> traySlots = new();

    public void CheckTrayState()
    {
        if (traySlots.Count < 3)
            return;

        bool allEmpty = IsAllEmpty();
        bool allSame = IsAllSame();

        if (!allEmpty && !allSame)
            return;

        string eatenFoodId = null;

        if (!allEmpty && allSame)
        {
            Sprite sprite = traySlots[0].GetSprite();

            if (sprite != null)
                eatenFoodId = GetFoodIdFromSprite(sprite);
        }

        ClearTray();
        PullTopPlateContainer();

        if (!allEmpty && allSame)
        {
            if (ScoreManager.Instance != null)
                ScoreManager.Instance.AddStep();

            if (!string.IsNullOrEmpty(eatenFoodId))
            {
                LevelLoader loader = FindObjectOfType<LevelLoader>();

                if (loader != null)
                    loader.OnFoodEaten(eatenFoodId);
            }
        }
    }

    bool IsAllEmpty()
    {
        foreach (var slot in traySlots)
        {
            if (!slot.IsEmpty())
                return false;
        }

        return true;
    }

    bool IsAllSame()
    {
        Sprite firstSprite = traySlots[0].GetSprite();

        if (firstSprite == null)
            return false;

        for (int i = 1; i < traySlots.Count; i++)
        {
            if (traySlots[i].GetSprite() != firstSprite)
                return false;
        }

        return true;
    }

    void ClearTray()
    {
        foreach (var slot in traySlots)
            slot.SetSprite(null);
    }

    void PullTopPlateContainer()
    {
        Transform plateCol = transform.Find("PlateCol");

        if (plateCol == null || plateCol.childCount == 0)
            return;

        Transform topContainer = null;
        int highestOrder = int.MinValue;

        // Find the visually topmost PlateContainer.
        foreach (Transform container in plateCol)
        {
            if (!container.gameObject.activeInHierarchy)
                continue;

            SpriteRenderer[] renderers =
                container.GetComponentsInChildren<SpriteRenderer>(true);

            int containerOrder = int.MinValue;

            foreach (SpriteRenderer sr in renderers)
            {
                if (sr == null || !sr.enabled)
                    continue;

                if (sr.sortingOrder > containerOrder)
                    containerOrder = sr.sortingOrder;
            }

            if (containerOrder > highestOrder)
            {
                highestOrder = containerOrder;
                topContainer = container;
            }
        }

        if (topContainer == null)
            return;

        List<Transform> plateFoods = new();

        foreach (Transform child in
                 topContainer.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "PlateFood")
                plateFoods.Add(child);
        }

        plateFoods.Sort(
            (a, b) => a.localPosition.y.CompareTo(b.localPosition.y)
        );

        for (int i = 0; i < traySlots.Count; i++)
        {
            Sprite sprite = null;

            if (i < plateFoods.Count && plateFoods[i].childCount > 0)
            {
                SpriteRenderer sr =
                    plateFoods[i].GetChild(0).GetComponent<SpriteRenderer>();

                if (sr != null && sr.enabled)
                    sprite = sr.sprite;
            }

            traySlots[i].SetSprite(sprite);
        }

        Debug.Log(
            $"[TrayManager] Pulled Plate: {topContainer.name}, " +
            $"SortingOrder={highestOrder}, " +
            $"Remaining={plateCol.childCount - 1}"
        );

        // Disable immediately to prevent duplicate selection
        // before Destroy is processed at the end of the frame.
        topContainer.gameObject.SetActive(false);
        Destroy(topContainer.gameObject);
    }

    private string GetFoodIdFromSprite(Sprite sprite)
    {
        LevelLoader loader = FindObjectOfType<LevelLoader>();

        if (loader == null || loader.foodSprites == null)
            return null;

        for (int i = 0; i < loader.foodSprites.Length; i++)
        {
            if (loader.foodSprites[i] == sprite)
                return (i + 1).ToString();
        }

        return null;
    }
}
