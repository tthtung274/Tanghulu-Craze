using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoosterManager : MonoBehaviour
{
    [Header("Level Text")]
    [SerializeField] private TMP_Text levelText;

    [Header("Disable Images")]
    [SerializeField] private Image disable1;
    [SerializeField] private Image disable2;
    [SerializeField] private Image disable3;
    [SerializeField] private Image disable4;

    [Header("Booster Count Text")]
    [SerializeField] private TMP_Text boosterText1;
    [SerializeField] private TMP_Text boosterText2;
    [SerializeField] private TMP_Text boosterText3;
    [SerializeField] private TMP_Text boosterText4;

    [Header("Number Parent")]
    [SerializeField] private GameObject number1;
    [SerializeField] private GameObject number2;
    [SerializeField] private GameObject number3;
    [SerializeField] private GameObject number4;

    [Header("Plus Images")]
    [SerializeField] private Image plusImage1;
    [SerializeField] private Image plusImage2;
    [SerializeField] private Image plusImage3;
    [SerializeField] private Image plusImage4;

    [Header("References")]
    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private ShipperManager shipperManager;

    [Header("Booster unlock tutorial (optional)")]
    [SerializeField] private BoosterUnlockPopup boosterUnlockPopup;
    private int lastUnlockCheckLevel = -1;

    [Header("Effects")]
    [SerializeField] private float highlightDuration = 0.45f;
    [SerializeField] private float highlightScale = 1.2f;

    private int booster1, booster2, booster3, booster4;
    private const string Booster1Key = "Booster1";
    private const string Booster2Key = "Booster2";
    private const string Booster3Key = "Booster3";
    private const string Booster4Key = "Booster4";

    private bool hasRandomTripleClear, hasShuffle, hasFoodPurge, hasFlameBooster;
    public bool IsTargeting => pendingTarget != 0;
    private bool isBusy;
    private int pendingTarget; // 0 = none, 3 = purge, 4 = flame
    private int targetCanStartOnFrame;

    private class FoodItemInfo
    {
        public TrayFoodSlot slot;
        public SpriteRenderer spriteRenderer;
        public TrayManager tray;
        public Sprite Sprite => slot != null ? slot.GetSprite() :
            spriteRenderer != null ? spriteRenderer.sprite : null;

        public void SetSprite(Sprite sprite)
        {
            if (slot != null) slot.SetSprite(sprite);
            else if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.enabled = sprite != null;
            }
        }
    }

    private void Start()
    {
        LoadBoosterData();
        CheckNewUnlocks();
        RefreshUI();
        RefreshAvailability();
    }

    private void Update()
    {
        CheckNewUnlocks();
        RefreshAvailability();
        if (pendingTarget == 0 || isBusy || Time.frameCount < targetCanStartOnFrame) return;

        // Supports the legacy Input API (mouse on PC, touch on mobile/WebGL).
        Vector2 pointer;
        if (!TryGetPointerDown(out pointer)) return;
        if (gameCamera == null) gameCamera = Camera.main;
        if (gameCamera == null) return;

        Vector3 worldPoint = gameCamera.ScreenToWorldPoint(
            new Vector3(pointer.x, pointer.y, Mathf.Abs(gameCamera.transform.position.z)));
        TrySelectTarget(worldPoint);
    }

    private bool TryGetPointerDown(out Vector2 screenPoint)
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                screenPoint = touch.position;
                return true;
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            screenPoint = Input.mousePosition;
            return true;
        }
        screenPoint = Vector2.zero;
        return false;
    }

    // No new Collider2D is required: locate food using the visible sprite bounds.
    private void TrySelectTarget(Vector3 worldPoint)
    {
        TrayFoodSlot bestSlot = null;
        float bestDistance = float.PositiveInfinity;
        foreach (TrayFoodSlot slot in FindObjectsOfType<TrayFoodSlot>())
        {
            if (slot == null || slot.IsEmpty() || IsSlotBlockedByLock(slot)) continue;
            if (slot.foodRenderer == null || !slot.foodRenderer.bounds.Contains(worldPoint)) continue;

            float distance = (slot.foodRenderer.bounds.center - worldPoint).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestSlot = slot;
            }
        }
        if (bestSlot != null) SelectBoosterTarget(bestSlot);
    }

    // Also callable directly from a food click/drag script if desired.
    public void SelectBoosterTarget(TrayFoodSlot selectedSlot)
    {
        if (pendingTarget == 0 || isBusy || selectedSlot == null || selectedSlot.IsEmpty()) return;
        if (IsSlotBlockedByLock(selectedSlot))
        {
            Debug.Log("[Booster] This tray is locked.");
            return;
        }

        int booster = pendingTarget;
        pendingTarget = 0;
        if (booster == 3) StartCoroutine(UseFoodPurge(selectedSlot.GetSprite()));
        // Booster 4 no longer uses food targeting.
    }

    public void CancelTargetSelection()
    {
        pendingTarget = 0;
        Debug.Log("[Booster] Target selection cancelled.");
    }

    private void LoadBoosterData()
    {
        booster1 = PlayerPrefs.GetInt(Booster1Key, 0);
        booster2 = PlayerPrefs.GetInt(Booster2Key, 0);
        booster3 = PlayerPrefs.GetInt(Booster3Key, 0);
        booster4 = PlayerPrefs.GetInt(Booster4Key, 0);
    }

    // Check every frame so tutorials can retry if the popup becomes available later.
    // Reward keys prevent duplicate grants.
    private int lastLoggedUnlockLevel = -1;
    private int lastLoggedBoosterUiLevel = -1;

    private void CheckNewUnlocks()
    {
        int level = GetLevelFromText();

        if (level != lastLoggedUnlockLevel)
        {
            lastLoggedUnlockLevel = level;
            Debug.Log(
                $"[BOOSTER CHECK] Level={level} | LevelLoader={(levelLoader != null ? levelLoader.currentLevel.ToString() : "NULL")} | " +
                $"Popup={(boosterUnlockPopup != null ? boosterUnlockPopup.name : "NULL")} | " +
                $"Counts=({booster1},{booster2},{booster3},{booster4}) | " +
                $"GrantFlags=({PlayerPrefs.GetInt("BoosterUnlockGrantedV2_1", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterUnlockGrantedV2_2", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterUnlockGrantedV2_3", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterUnlockGrantedV2_4", 0)}) | " +
                $"TutorialFlags=({PlayerPrefs.GetInt("BoosterTutorialShownV2_1", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterTutorialShownV2_2", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterTutorialShownV2_3", 0)}," +
                $"{PlayerPrefs.GetInt("BoosterTutorialShownV2_4", 0)})", this);
        }

        bool changed = false;
        changed |= UnlockAtLevel(1, 3, level);
        changed |= UnlockAtLevel(2, 6, level);
        changed |= UnlockAtLevel(3, 10, level);
        changed |= UnlockAtLevel(4, 16, level);

        if (changed) SaveBoosterData();
        RefreshUI();

        if ((level == 10 || level == 16) && level != lastLoggedBoosterUiLevel)
        {
            lastLoggedBoosterUiLevel = level;
            Debug.Log(
                $"[BOOSTER UI CHECK] Level={level} | Counts=({booster1},{booster2},{booster3},{booster4}) | " +
                $"Unlocked3={level >= 10} | Unlocked4={level >= 16} | " +
                $"MapHas3={hasFoodPurge} | MapHas4={hasFlameBooster} | " +
                $"Disable3={(disable3 != null && disable3.gameObject.activeSelf)} | " +
                $"Disable4={(disable4 != null && disable4.gameObject.activeSelf)} | " +
                $"Number3={(number3 != null && number3.activeSelf)} | Number4={(number4 != null && number4.activeSelf)} | " +
                $"Text3={(boosterText3 != null ? boosterText3.text : "NULL")} | Text4={(boosterText4 != null ? boosterText4.text : "NULL")}", this);
        }
    }

    private bool UnlockAtLevel(int index, int unlockLevel, int currentLevel)
    {
        if (currentLevel != unlockLevel) return false;

        // V2 keys intentionally ignore stale flags written by earlier buggy versions.
        // This prevents Booster 3/4 from being considered already granted/shown
        // when the old >= check marked them before their actual unlock levels.
        string grantKey = "BoosterUnlockGrantedV2_" + index;
        string tutorialKey = "BoosterTutorialShownV2_" + index;
        bool changed = false;

        if (PlayerPrefs.GetInt(grantKey, 0) != 1)
        {
            switch (index)
            {
                case 1: booster1 = 3; break;
                case 2: booster2 = 3; break;
                case 3: booster3 = 3; break;
                case 4: booster4 = 3; break;
            }

            PlayerPrefs.SetInt(grantKey, 1);
            PlayerPrefs.SetInt("BoosterUnlockClaimed" + index, 1);
            changed = true;
            Debug.Log($"[BOOSTER GRANT] Level={currentLevel} | Booster={index} | Grant=+3", this);
            SetBoosterCount(index, 3);
        }

        if (PlayerPrefs.GetInt(tutorialKey, 0) != 1)
        {
            if (boosterUnlockPopup == null)
                boosterUnlockPopup = FindObjectOfType<BoosterUnlockPopup>(true);

            if (boosterUnlockPopup != null && boosterUnlockPopup.TryEnqueue(index))
            {
                PlayerPrefs.SetInt(tutorialKey, 1);
                PlayerPrefs.Save();
                Debug.Log($"[BOOSTER TUTORIAL] QUEUED | Level={currentLevel} | Booster={index} | Popup={boosterUnlockPopup.name}", this);
            }
            else
            {
                Debug.LogError($"[BOOSTER TUTORIAL] FAILED | Level={currentLevel} | Booster={index} | Popup={(boosterUnlockPopup != null ? boosterUnlockPopup.name : "NULL")} | TutorialFlag={PlayerPrefs.GetInt(tutorialKey, 0)}", this);
            }
        }

        return changed;
    }

    private void SetBoosterCount(int index, int value)
    {
        switch (index)
        {
            case 1: booster1 = value; break;
            case 2: booster2 = value; break;
            case 3: booster3 = value; break;
            case 4: booster4 = value; break;
        }
        SaveBoosterData();
        RefreshUI();
    }

    private void SaveBoosterData()
    {
        PlayerPrefs.SetInt(Booster1Key, booster1);
        PlayerPrefs.SetInt(Booster2Key, booster2);
        PlayerPrefs.SetInt(Booster3Key, booster3);
        PlayerPrefs.SetInt(Booster4Key, booster4);
        PlayerPrefs.Save();
    }

    private int GetLevelFromText()
    {
        if (levelLoader == null)
            levelLoader = FindObjectOfType<LevelLoader>();

        // LevelLoader.currentLevel is authoritative and initialized in Awake,
        // so this does not depend on Unity Start execution order.
        if (levelLoader != null)
            return levelLoader.currentLevel;

        if (levelText != null && !string.IsNullOrEmpty(levelText.text))
        {
            string value = levelText.text.Replace("Lv.", "").Trim();
            if (int.TryParse(value, out int level)) return level;
        }
        return 1;
    }

    private bool CanUse(int index)
    {
        int level = GetLevelFromText();
        switch (index)
        {
            case 1: return level >= 3 && hasRandomTripleClear && booster1 > 0;
            case 2: return level >= 6 && hasShuffle && booster2 > 0;
            case 3: return level >= 10 && hasFoodPurge && booster3 > 0;
            case 4: return level >= 16 && booster4 > 0;
            default: return false;
        }
    }

    private void RefreshAvailability()
    {
        if (levelLoader == null) levelLoader = FindObjectOfType<LevelLoader>();
        if (scoreManager == null) scoreManager = FindObjectOfType<ScoreManager>();

        LevelData data = levelLoader != null ? levelLoader.GetCurrentLevelData() : null;
        hasRandomTripleClear = data != null && data.booster != null &&
            data.booster.Any(b => b.type == "RandomTripleClear");
        hasShuffle = data != null && data.booster != null &&
            data.booster.Any(b => b.type == "Shuffle");
        hasFoodPurge = data != null && data.booster != null &&
            data.booster.Any(b => b.type == "FoodPurge");
        hasFlameBooster = data != null && data.booster != null &&
            data.booster.Any(b => b.type == "FlameBooster");

        // The grey/disabled overlay represents UNLOCK PROGRESSION only.
        // Map availability is checked by CanUse() and must not hide an unlocked
        // booster count or its '+' purchase indicator.
        int currentLevel = GetLevelFromText();
        if (disable1 != null) disable1.gameObject.SetActive(currentLevel < 3);
        if (disable2 != null) disable2.gameObject.SetActive(currentLevel < 6);
        if (disable3 != null) disable3.gameObject.SetActive(currentLevel < 10);
        if (disable4 != null) disable4.gameObject.SetActive(currentLevel < 16);
    }

    private void RefreshUI()
    {
        UpdateBoosterVisual(1, booster1, number1, boosterText1, plusImage1);
        UpdateBoosterVisual(2, booster2, number2, boosterText2, plusImage2);
        UpdateBoosterVisual(3, booster3, number3, boosterText3, plusImage3);
        UpdateBoosterVisual(4, booster4, number4, boosterText4, plusImage4);
    }

    private void UpdateBoosterVisual(int index, int count, GameObject numberObject,
        TMP_Text countText, Image plusImage)
    {
        // The count label is always assigned its current value. Its parent is
        // enabled only when the booster has a positive amount.
        if (countText != null)
            countText.text = Mathf.Max(0, count).ToString();

        bool hasCount = count > 0;

        if (plusImage != null)
        {
            // BoosterPlus is the parent of Available. Keep this GameObject
            // active at all times; only toggle its Image component.
            // Explicit SetActive(true) also recovers objects left inactive
            // by an older BoosterManager version.
            if (!plusImage.gameObject.activeSelf)
                plusImage.gameObject.SetActive(true);

            plusImage.enabled = !hasCount;
        }

        if (numberObject != null)
            numberObject.SetActive(hasCount);

        if (countText == null || numberObject == null || plusImage == null)
        {
            Debug.LogWarning(
                $"[BOOSTER UI REF] Booster{index} | Count={count} | " +
                $"NumberParent={(numberObject != null ? numberObject.name : "MISSING")} | " +
                $"CountText={(countText != null ? countText.name : "MISSING")} | " +
                $"PlusImage={(plusImage != null ? plusImage.name : "MISSING")}", this);
        }

        Debug.Log(
            $"[BOOSTER UI STATE] Booster{index} | Count={count} | " +
            $"AvailableActive={(numberObject != null && numberObject.activeSelf)} | " +
            $"Text={(countText != null ? countText.text : "NULL")} | " +
            $"PlusImageEnabled={(plusImage != null && plusImage.enabled)} | " +
            $"PlusObjectActive={(plusImage != null && plusImage.gameObject.activeInHierarchy)}", this);
    }

    private bool IsPlaying()
    {
        if (scoreManager == null) scoreManager = FindObjectOfType<ScoreManager>();
        return scoreManager == null || scoreManager.IsGameActive();
    }

    private bool IsTrayLocked(TrayManager tray)
    {
        if (tray == null) return true;
        foreach (FoodLockController locked in tray.GetComponentsInChildren<FoodLockController>(true))
            if (locked != null && locked.IsLocked()) return true;

        // HardLock has no known component API; active child objects named HardLock block targeting.
        foreach (Transform child in tray.GetComponentsInChildren<Transform>(true))
            if (child.name == "HardLock" && child.gameObject.activeInHierarchy) return true;
        return false;
    }

    private bool IsSlotBlockedByLock(TrayFoodSlot slot)
    {
        return slot == null || IsTrayLocked(slot.GetTray()) || (slot.GetComponent<IceCell>() != null && slot.GetComponent<IceCell>().IsFrozen);
    }

    private List<TrayFoodSlot> GetEligibleVisibleSlots()
    {
        List<TrayFoodSlot> results = new List<TrayFoodSlot>();
        foreach (TrayFoodSlot slot in FindObjectsOfType<TrayFoodSlot>())
            if (slot != null && !slot.IsEmpty() && !IsSlotBlockedByLock(slot)) results.Add(slot);
        return results;
    }

    private void Spend(int index)
    {
        switch (index)
        {
            case 1: booster1--; break;
            case 2: booster2--; break;
            case 3: booster3--; break;
            case 4: booster4--; break;
        }
        SaveBoosterData();
        RefreshUI();
    }

    // BOOSTER 1: Automatically clear 3 identical VISIBLE foods (not under locks).
    public void OnBooster1Click()
    {
        if (isBusy || !IsPlaying() || !CanUse(1)) return;
        pendingTarget = 0;
        var groups = GetEligibleVisibleSlots().GroupBy(s => s.GetSprite())
            .Where(g => g.Key != null && g.Count() >= 3).ToList();
        if (groups.Count == 0)
        {
            Debug.Log("[Booster1] No eligible triple of visible food.");
            return;
        }
        var selected = groups[Random.Range(0, groups.Count)].Take(3).ToList();
        StartCoroutine(ClearVisibleSlots(selected, 1));
    }

    private IEnumerator ClearVisibleSlots(List<TrayFoodSlot> slots, int boosterIndex)
    {
        isBusy = true;
        // Only the sprite transform is scaled; avoid resetting drag state / positions.
        Dictionary<Transform, Vector3> originalScales = new Dictionary<Transform, Vector3>();
        foreach (TrayFoodSlot slot in slots)
        {
            if (slot == null || slot.foodRenderer == null) continue;
            Transform t = slot.foodRenderer.transform;
            if (!originalScales.ContainsKey(t)) originalScales.Add(t, t.localScale);
            t.localScale = originalScales[t] * highlightScale;
        }
        yield return new WaitForSeconds(highlightDuration);
        foreach (var kvp in originalScales)
            if (kvp.Key != null) kvp.Key.localScale = kvp.Value;

        HashSet<TrayManager> affected = new HashSet<TrayManager>();
        foreach (TrayFoodSlot slot in slots)
        {
            if (slot == null) continue;
            if (slot.GetTray() != null) affected.Add(slot.GetTray());
            slot.SetSprite(null);
        }
        Spend(boosterIndex);
        foreach (TrayManager tray in affected)
            if (tray != null) tray.CheckTrayState(false);
        isBusy = false;
        if (ScoreManager.Instance != null) ScoreManager.Instance.CheckForWin();
        Debug.Log("[Booster1] Removed 3 matching visible foods.");
    }

    // BOOSTER 2: Shuffle visible foods and hidden PlateFoods, excluding locked trays.
    public void OnBooster2Click()
    {
        if (isBusy || !IsPlaying() || !CanUse(2)) return;
        pendingTarget = 0;
        if (!PerformFullShuffle())
        {
            Debug.Log("[Booster2] Not enough eligible foods for a meaningful shuffle.");
            return;
        }
        Spend(2);
        Debug.Log("[Booster2] Shuffled visible and hidden foods.");
    }

    private bool PerformFullShuffle()
    {
        List<FoodItemInfo> items = new List<FoodItemInfo>();
        foreach (TrayFoodSlot slot in GetEligibleVisibleSlots())
            items.Add(new FoodItemInfo { slot = slot, tray = slot.GetTray() });

        // Only PlateFood under live TrayManagers: avoid DontDestroyOnLoad templates.
        foreach (TrayManager tray in FindObjectsOfType<TrayManager>())
        {
            if (IsTrayLocked(tray)) continue;
            Transform plateCol = tray.transform.Find("PlateCol");
            if (plateCol == null) continue;
            foreach (Transform container in plateCol)
            {
                if (!container.gameObject.activeInHierarchy) continue;
                foreach (Transform t in container.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "PlateFood") continue;
                    SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>(true);
                    IceCell ice = t.GetComponent<IceCell>();
                    if (sr != null && sr.enabled && sr.sprite != null && (ice == null || !ice.IsFrozen))
                        items.Add(new FoodItemInfo { spriteRenderer = sr, tray = tray });
                }
            }
        }
        if (items.Count < 2) return false;

        List<Sprite> sprites = items.Select(i => i.Sprite).ToList();
        // Fisher-Yates. Retry a few times to avoid a shuffle that leaves items unchanged.
        bool changed = false;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            for (int i = sprites.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Sprite temp = sprites[i]; sprites[i] = sprites[j]; sprites[j] = temp;
            }
            changed = false;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Sprite != sprites[i]) { changed = true; break; }
            if (changed) break;
        }
        if (!changed) return false;

        for (int i = 0; i < items.Count; i++) items[i].SetSprite(sprites[i]);
        HashSet<TrayManager> affected = new HashSet<TrayManager>();
        foreach (FoodItemInfo info in items)
            if (info.tray != null) affected.Add(info.tray);
        foreach (TrayManager tray in affected)
            tray.CheckTrayState(false);
        return true;
    }

    // BOOSTER 3: Tap booster, then tap a visible food. Remove ALL visible
    // foods of that sprite in unlocked trays. Do not touch hidden PlateFoods.
    public void OnBooster3Click()
    {
        if (isBusy || !IsPlaying() || !CanUse(3)) return;
        pendingTarget = 3;
        targetCanStartOnFrame = Time.frameCount + 1;
        Debug.Log("[Booster3] Select a visible food to purge its type.");
    }

    private IEnumerator UseFoodPurge(Sprite targetSprite)
    {
        if (targetSprite == null) yield break;
        List<TrayFoodSlot> matches = GetEligibleVisibleSlots()
            .Where(s => s.GetSprite() == targetSprite).ToList();
        if (matches.Count == 0) yield break;
        yield return StartCoroutine(ClearVisibleSlots(matches, 3));
        Debug.Log($"[Booster3] Purged all visible {targetSprite.name}: {matches.Count} items.");
    }

    // BOOSTER 4: Instantly completes the currently active Shipper order.
    public void OnBooster4Click()
    {
        Debug.Log($"[Booster4][CLICK] Button invoked | busy={isBusy} | playing={IsPlaying()} " +
                  $"| level={GetLevelFromText()} | boosterCount={booster4} | " +
                  $"hasFlameBooster={hasFlameBooster} | pendingTarget={pendingTarget}");

        if (isBusy)
        {
            Debug.LogWarning("[Booster4][BLOCKED] isBusy is TRUE.");
            return;
        }
        if (!IsPlaying())
        {
            Debug.LogWarning("[Booster4][BLOCKED] Game is not in Playing state.");
            return;
        }
        if (!CanUse(4))
        {
            Debug.LogWarning($"[Booster4][BLOCKED] CanUse(4)=false | level={GetLevelFromText()} " +
                             $"| requiresLevel=16 | hasFlameBooster={hasFlameBooster} | boosterCount={booster4}");
            return;
        }

        if (shipperManager == null)
        {
            Debug.Log("[Booster4] Inspector reference is NULL. Searching scene objects...");
            shipperManager = FindObjectOfType<ShipperManager>(true);
        }
        if (shipperManager == null)
        {
            Debug.LogError("[Booster4][FAILED] No ShipperManager component found in the loaded scene.");
            return;
        }

        Debug.Log("[Booster4] ShipperManager found. Calling CompleteCurrentOrderInstantly()...");
        bool completed = shipperManager.CompleteCurrentOrderInstantly();
        if (!completed)
        {
            Debug.LogWarning("[Booster4][FAILED] ShipperManager returned FALSE. There is no active order.");
            return;
        }

        pendingTarget = 0;
        Spend(4);
        RefreshUI();
        Debug.Log($"[Booster4][SUCCESS] Active Shipper order completed. Remaining booster count={booster4}");
    }

    public void AddBooster1(int amount) { booster1 = Mathf.Max(0, booster1 + amount); SaveBoosterData(); RefreshUI(); }
    public void AddBooster2(int amount) { booster2 = Mathf.Max(0, booster2 + amount); SaveBoosterData(); RefreshUI(); }
    public void AddBooster3(int amount) { booster3 = Mathf.Max(0, booster3 + amount); SaveBoosterData(); RefreshUI(); }
    public void AddBooster4(int amount) { booster4 = Mathf.Max(0, booster4 + amount); SaveBoosterData(); RefreshUI(); }

    [ContextMenu("Reset All Boosters to 10")]
    public void ResetAllBoosters()
    {
        booster1 = booster2 = booster3 = booster4 = 10;
        pendingTarget = 0;
        SaveBoosterData();
        RefreshUI();
        Debug.Log("[Booster] All boosters reset to 10.");
    }
}
