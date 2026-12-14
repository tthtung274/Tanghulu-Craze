using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class ShipperManager : MonoBehaviour
{
    [Header("UI: shipper root has Shiper image + 3 Tanghulu images + timer")]
    [SerializeField] private GameObject shipperRoot;
    [Header("Food images: use UI Image if inside Canvas, SpriteRenderer if world sprite")]
    [SerializeField] private Image[] uiFoodImages = new Image[3];
    [SerializeField] private SpriteRenderer[] foodImages = new SpriteRenderer[3];
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private LevelLoader levelLoader;

    private List<ShipperOrderData> orders = new List<ShipperOrderData>();
    private Sprite[] sprites;
    private int orderIndex;
    private bool active;
    private float secondsLeft;
    private readonly List<string> remaining = new List<string>();
    public bool IsComplete => !active && orderIndex >= orders.Count;

    public void Configure(LevelData level, Sprite[] foodSprites)
    {
        Debug.Log($"[Shipper][CONFIGURE] Called | level={(level != null ? level.level : -1)} " +
                  $"| shipperOrders={(level != null && level.shipperOrders != null ? level.shipperOrders.Count : -1)} " +
                  $"| shipperRoot={(shipperRoot != null ? shipperRoot.name : "NULL")}", this);
        orders = level != null && level.shipperOrders != null
            ? new List<ShipperOrderData>(level.shipperOrders)
            : new List<ShipperOrderData>();
        orders.Sort((a, b) => a.startStep.CompareTo(b.startStep));
        sprites = foodSprites;
        orderIndex = 0;
        active = false;
        remaining.Clear();
        secondsLeft = 0;
        Show(false);
    }

    private void Update()
    {
        if (scoreManager == null) scoreManager = ScoreManager.Instance;
        if (scoreManager == null || !scoreManager.IsGameActive()) return;
        if (!active)
        {
            if (orderIndex < orders.Count && scoreManager.GetCurrentSteps() >= orders[orderIndex].startStep)
                StartOrder(orders[orderIndex]);
            return;
        }
        secondsLeft -= Time.deltaTime;
        if (countdownText != null) countdownText.text = Mathf.CeilToInt(Mathf.Max(0, secondsLeft)).ToString("00");
        if (secondsLeft <= 0)
        {
            Debug.LogWarning("[Shipper] Delivery deadline missed -> defeat");
            active = false;
            Show(false);
            scoreManager.FailGame();
        }
    }

    private void StartOrder(ShipperOrderData order)
    {
        remaining.Clear();
        // Prefer configured demand if there are enough remaining Food items.
        List<string> eligible = GetRemainingFoodTypesWithThree();
        if (order.foods != null)
            foreach (string id in order.foods)
                if (eligible.Contains(id) && HasThreeVisible(id) && !remaining.Contains(id) && remaining.Count < 3)
                    remaining.Add(id);
        int want = Mathf.Clamp(order.foods != null ? order.foods.Count : 1, 1, 3);
        foreach (string id in eligible)
            if (remaining.Count < want && HasThreeVisible(id) && !remaining.Contains(id)) remaining.Add(id);
        // If there are fewer than requested visible triples, allow hidden triples.
        foreach (string id in eligible)
            if (remaining.Count < want && !remaining.Contains(id)) remaining.Add(id);
        if (remaining.Count == 0)
        {
            Debug.LogWarning("[Shipper] No remaining eligible triple. Skipping order.");
            orderIndex++;
            if (scoreManager != null) scoreManager.CheckForWin();
            return;
        }
        active = true;
        secondsLeft = Mathf.Max(1, order.duration);
        Show(true);
        RefreshFoodImages();
        Debug.Log($"[Shipper] Order {orderIndex + 1}: {string.Join(",", remaining)} for {secondsLeft}s");
    }

    private bool HasThreeVisible(string id)
    {
        if (!int.TryParse(id, out int foodId) || sprites == null || foodId < 1 || foodId > sprites.Length) return false;
        int count = 0;
        foreach (TrayFoodSlot slot in FindObjectsOfType<TrayFoodSlot>())
            if (slot != null && slot.GetSprite() == sprites[foodId - 1]) count++;
        return count >= 3;
    }

    private List<string> GetRemainingFoodTypesWithThree()
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        Dictionary<string, int> visibleCounts = new Dictionary<string, int>();
        if (levelLoader == null) levelLoader = FindObjectOfType<LevelLoader>();
        if (levelLoader == null || sprites == null) return new List<string>();
        // Scan ONLY in-scene live trays and their plate stacks; excludes disabled template.
        TrayManager[] trays = FindObjectsOfType<TrayManager>();
        foreach (TrayManager tray in trays)
        {
            if (tray == null) continue;
            foreach (TrayFoodSlot slot in tray.traySlots)
                if (slot != null)
                {
                    CountSprite(slot.GetSprite(), counts);
                    CountSprite(slot.GetSprite(), visibleCounts);
                }
            Transform col = tray.transform.Find("PlateCol");
            if (col == null) continue;
            foreach (Transform plate in col)
            {
                if (!plate.gameObject.activeInHierarchy) continue;
                foreach (Transform t in plate.GetComponentsInChildren<Transform>(true))
                    if (t.name == "PlateFood")
                    {
                        SpriteRenderer sr = t.childCount > 0 ? t.GetChild(0).GetComponent<SpriteRenderer>() : null;
                        if (sr != null && sr.enabled) CountSprite(sr.sprite, counts);
                    }
            }
        }
        List<string> result = new List<string>();
        foreach (var pair in counts) if (pair.Value >= 3) result.Add(pair.Key);
        result.Sort((a, b) =>
        {
            bool av = visibleCounts.ContainsKey(a) && visibleCounts[a] >= 3;
            bool bv = visibleCounts.ContainsKey(b) && visibleCounts[b] >= 3;
            if (av != bv) return av ? -1 : 1;
            return StringComparer.Ordinal.Compare(a, b);
        });
        return result;
    }

    private void CountSprite(Sprite sprite, Dictionary<string, int> counts)
    {
        if (sprite == null || sprites == null) return;
        for (int i = 0; i < sprites.Length; i++)
            if (sprite == sprites[i])
            {
                string id = (i + 1).ToString();
                counts[id] = (counts.ContainsKey(id) ? counts[id] : 0) + 1;
                return;
            }
    }

    // Called once for every NATURAL triple, not for booster deletions.
    public void OnNaturalTripleEaten(string id)
    {
        if (!active || string.IsNullOrEmpty(id)) return;
        if (!remaining.Remove(id)) return;
        Debug.Log($"[Shipper] Delivered food {id}; left={remaining.Count}");
        if (remaining.Count == 0)
        {
            active = false;
            orderIndex++;
            Show(false);
            Debug.Log($"[Shipper] Completed {orderIndex}/{orders.Count} orders");
        }
        else RefreshFoodImages();
    }


    // Booster 4: complete the active Shipper order without delivering its foods.
    // Returns false when no order is currently active, so the booster is not consumed.
    public bool CompleteCurrentOrderInstantly()
    {
        Debug.Log($"[Shipper][BOOSTER4] Completion requested | active={active} | orderIndex={orderIndex} " +
                  $"| totalOrders={orders.Count} | remainingFoods={remaining.Count} " +
                  $"| shipperRoot={(shipperRoot != null ? shipperRoot.name : "NULL")} " +
                  $"| rootActive={(shipperRoot != null && shipperRoot.activeSelf)}");

        if (!active)
        {
            Debug.LogWarning("[Shipper][BOOSTER4] REJECTED: active=false. No Shipper order is currently running.");
            return false;
        }

        remaining.Clear();
        active = false;
        secondsLeft = 0;
        orderIndex++;
        Show(false);
        RefreshFoodImages();

        bool rootHidden = shipperRoot != null && !shipperRoot.activeSelf;
        Debug.Log($"[Shipper][BOOSTER4] Order completed | order={orderIndex}/{orders.Count} | rootHidden={rootHidden}");
        if (shipperRoot == null)
            Debug.LogError("[Shipper][BOOSTER4] shipperRoot is NULL. Assign Shipper Root in the scene Inspector.");

        if (scoreManager == null) scoreManager = ScoreManager.Instance;
        if (scoreManager != null) scoreManager.CheckForWin();
        else Debug.LogWarning("[Shipper][BOOSTER4] ScoreManager is NULL; win condition was not checked.");
        return true;
    }

    private void RefreshFoodImages()
    {
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer sr = foodImages != null && i < foodImages.Length ? foodImages[i] : null;
            Image ui = uiFoodImages != null && i < uiFoodImages.Length ? uiFoodImages[i] : null;
            // 1 item -> middle (index 1). 2 -> left+middle. 3 -> all.
            int index = remaining.Count == 1 ? (i == 1 ? 0 : -1) : (i < remaining.Count ? i : -1);
            Sprite foodSprite = null;
            if (index >= 0 && index < remaining.Count && int.TryParse(remaining[index], out int id)
                && sprites != null && id >= 1 && id <= sprites.Length)
                foodSprite = sprites[id - 1];
            if (sr != null) { sr.sprite = foodSprite; sr.enabled = foodSprite != null; }
            if (ui != null) { ui.sprite = foodSprite; ui.enabled = foodSprite != null; }
        }
    }
    private void Show(bool state)
    {
        if (shipperRoot == null)
        {
            Debug.LogError($"[Shipper][UI] Cannot set visibility to {state}: shipperRoot is NULL. Assign Shipper Root in Inspector.", this);
            return;
        }
        shipperRoot.SetActive(state);
        Debug.Log($"[Shipper][UI] Set shipperRoot active={state} | object={shipperRoot.name} | activeSelf={shipperRoot.activeSelf}", this);
    }
}
