using System.Collections.Generic;
using UnityEngine;

public class TrayManager : MonoBehaviour
{
    public List<TrayFoodSlot> traySlots = new List<TrayFoodSlot>();

    // Called by normal gameplay. Matches award one step and can unlock FoodLock.
    public void CheckTrayState()
    {
        CheckTrayState(true);
    }

    // Used by boosters: do not award a step or unlock FoodLock for booster-created matches.
    public void CheckTrayState(bool rewardMatch)
    {
        if (traySlots == null || traySlots.Count < 3) return;

        bool allEmpty = IsAllEmpty();
        bool allSame = IsAllSame();
        if (!allEmpty && !allSame) return;
        if (allSame)
        {
            foreach (TrayFoodSlot slot in traySlots)
            {
                if (slot == null) return;
                IceCell ice = slot.GetComponent<IceCell>();
                if (ice != null && ice.IsFrozen) return;
            }
        }

        string eatenFoodId = null;
        if (!allEmpty && allSame && rewardMatch)
        {
            Sprite sprite = traySlots[0].GetSprite();
            if (sprite != null) eatenFoodId = GetFoodIdFromSprite(sprite);
        }

        if (allSame && rewardMatch)
        {
            IceBoardController iceBoard = FindObjectOfType<IceBoardController>();
            if (iceBoard != null) iceBoard.OnNaturalTripleEaten();
            ShipperManager shipper = FindObjectOfType<ShipperManager>(true);
            if (shipper != null) shipper.OnNaturalTripleEaten(eatenFoodId);
        }
        ClearTray();
        PullTopPlateContainer();

        if (!allEmpty && allSame && rewardMatch)
        {
            if (ScoreManager.Instance != null)
                ScoreManager.Instance.AddStep();

            if (!string.IsNullOrEmpty(eatenFoodId))
            {
                LevelLoader loader = FindObjectOfType<LevelLoader>();
                if (loader != null) loader.OnFoodEaten(eatenFoodId);
            }
        }
        if (ScoreManager.Instance != null) ScoreManager.Instance.CheckForWin();
    }

    private bool IsAllEmpty()
    {
        foreach (TrayFoodSlot slot in traySlots)
            if (slot != null && !slot.IsEmpty()) return false;
        return true;
    }

    private bool IsAllSame()
    {
        if (traySlots.Count == 0 || traySlots[0] == null) return false;
        Sprite first = traySlots[0].GetSprite();
        if (first == null) return false;
        foreach (TrayFoodSlot slot in traySlots)
            if (slot == null || slot.GetSprite() != first) return false;
        return true;
    }

    private void ClearTray()
    {
        foreach (TrayFoodSlot slot in traySlots)
            if (slot != null) slot.SetSprite(null);
    }

    private void PullTopPlateContainer()
    {
        Transform plateCol = transform.Find("PlateCol");
        if (plateCol == null) return;

        Transform top = null;
        int highestOrder = int.MinValue;
        // PlateLoader sets larger sortingOrder for visually higher plates.
        foreach (Transform candidate in plateCol)
        {
            if (!candidate.gameObject.activeInHierarchy) continue;
            // Compare plate SortingGroup, not child renderers (ice overlays use higher orders).
            UnityEngine.Rendering.SortingGroup sortingGroup = candidate.GetComponent<UnityEngine.Rendering.SortingGroup>();
            int candidateOrder = sortingGroup != null ? sortingGroup.sortingOrder : int.MinValue;
            if (sortingGroup == null)
            {
                foreach (SpriteRenderer renderer in candidate.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                        candidateOrder = Mathf.Max(candidateOrder, renderer.sortingOrder);
            }
            if (candidateOrder > highestOrder)
            {
                highestOrder = candidateOrder;
                top = candidate;
            }
        }
        if (top == null) return;

        List<Transform> plateFoods = new List<Transform>();
        foreach (Transform child in top.GetComponentsInChildren<Transform>(true))
            if (child.name == "PlateFood") plateFoods.Add(child);
        plateFoods.Sort((a, b) => a.localPosition.y.CompareTo(b.localPosition.y));

        for (int i = 0; i < traySlots.Count; i++)
        {
            Sprite sprite = null;
            if (i < plateFoods.Count && plateFoods[i].childCount > 0)
            {
                SpriteRenderer renderer = plateFoods[i].GetChild(0).GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.enabled) sprite = renderer.sprite;
            }
            if (traySlots[i] != null)
            {
                traySlots[i].SetSprite(sprite);
                IceCell destination = IceCell.Ensure(traySlots[i].transform);
                IceCell source = i < plateFoods.Count ? plateFoods[i].GetComponent<IceCell>() : null;
                destination.SetLayers(sprite != null && source != null ? source.Layers : 0);
            }
        }

        // Deactivate now: Destroy() only removes it at the end of the frame.
        top.gameObject.SetActive(false);
        Destroy(top.gameObject);
    }

    private string GetFoodIdFromSprite(Sprite sprite)
    {
        LevelLoader loader = FindObjectOfType<LevelLoader>();
        if (loader == null || loader.foodSprites == null) return null;
        for (int i = 0; i < loader.foodSprites.Length; i++)
            if (loader.foodSprites[i] == sprite) return (i + 1).ToString();
        return null;
    }
}
