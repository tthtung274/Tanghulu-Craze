using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class LevelLoader : MonoBehaviour
{
    [Header("Level")]
    public int currentLevel = 1;

    [Header("Tray Rows")]
    public List<Transform> trayRows;

    [Header("UI")]
    public TMP_Text levelText;
    public TMP_Text timeText;
    public TMP_Text stepText;

    [Header("Food Sprites (ID 1..30)")]
    public Sprite[] foodSprites;

    [Header("Plate Container Template")]
    public GameObject plateContainerTemplate;

    [Header("Score Manager")]
    public ScoreManager scoreManager;

    [Header("FoodLock")]
    public GameObject foodLockPrefab;

    [Header("HardLock")]
    public GameObject hardLockPrefab;

    [Header("Ice & Shipper")]
    public IceBoardController iceBoardController;
    public ShipperManager shipperManager;

    [Header("Obstacle Tutorial")]
    public ObstaclePopupManager obstaclePopupManager;

    private Dictionary<int, Sprite> foodMap;
    private LevelData currentLevelData;
    private bool isReloading = false;
    private GameObject templateInstance;
    private bool hasAutoReloaded = false;

    private Dictionary<int, GameObject> activeFoodLocks = new Dictionary<int, GameObject>();
    private Dictionary<int, GameObject> activeHardLocks = new Dictionary<int, GameObject>();

    void Awake()
    {
        if (plateContainerTemplate == null)
        {
            Debug.LogError("Chưa kéo PlateContainer vào! Hãy kéo object từ Hierarchy vào.");
            return;
        }

        templateInstance = Instantiate(plateContainerTemplate);
        templateInstance.name = "PlateContainer_TEMPLATE";
        templateInstance.SetActive(false);
        DontDestroyOnLoad(templateInstance);

        if (PlayerPrefs.HasKey("LevelToLoad"))
            currentLevel = PlayerPrefs.GetInt("LevelToLoad", 1);
    }

    void Start()
    {
        if (templateInstance == null)
        {
            Debug.LogError("Template null, không thể chạy game!");
            return;
        }

        foodMap = new Dictionary<int, Sprite>();
        for (int i = 0; i < foodSprites.Length; i++)
        {
            if (foodSprites[i] != null)
                foodMap[i + 1] = foodSprites[i];
        }

        if (iceBoardController == null)
            iceBoardController = GetComponent<IceBoardController>();
        if (iceBoardController == null)
            iceBoardController = gameObject.AddComponent<IceBoardController>();

        LoadLevel(currentLevel);
        hasAutoReloaded = true;

        if (scoreManager != null)
            scoreManager.ReplayGame();

        ShowObstacleTutorials();
    }

    void LoadLevel(int level)
    {
        TextAsset jsonFile = Resources.Load<TextAsset>($"Levels/level_{level}");
        if (jsonFile == null)
        {
            Debug.LogError($"Không tìm thấy level_{level}");
            return;
        }

        currentLevelData = JsonUtility.FromJson<LevelData>(jsonFile.text);
        if (currentLevelData == null)
        {
            Debug.LogError("Parse JSON failed");
            return;
        }

        SetupTopbar(currentLevelData);
        SetupBoard(currentLevelData);
        SetupObstacles(currentLevelData);

        if (shipperManager == null)
            shipperManager = FindObjectOfType<ShipperManager>(true);

        if (shipperManager != null)
            shipperManager.Configure(currentLevelData, foodSprites);
    }

    private void ShowObstacleTutorials()
    {
        if (obstaclePopupManager == null)
            obstaclePopupManager = FindObjectOfType<ObstaclePopupManager>(true);

        if (obstaclePopupManager != null)
            obstaclePopupManager.ShowForLevel(currentLevelData);
    }

    void SetupTopbar(LevelData data)
    {
        if (levelText != null)
            levelText.text = $"Lv. {data.level}";
        if (timeText != null)
            timeText.text = FormatTime(data.time);
        if (stepText != null)
            stepText.text = $"0/{data.step}";

        if (scoreManager != null)
        {
            scoreManager.SetTotalSteps(data.step);
            if (!hasAutoReloaded)
            {
                scoreManager.RefreshFromUI();
                scoreManager.ResetGame();
            }
        }
    }

    string FormatTime(int totalSeconds)
    {
        int minute = totalSeconds / 60;
        int second = totalSeconds % 60;
        return $"{minute:00}:{second:00}";
    }

    void SetupBoard(LevelData data)
    {
        if (data.layout == null)
            return;

        for (int row = 0; row < data.layout.Length; row++)
        {
            if (data.layout[row] == null || data.layout[row].row == null)
                continue;

            for (int col = 0; col < data.layout[row].row.Length; col++)
            {
                int trayId = data.layout[row].row[col];
                TrayData trayData = GetTrayData(data.trays, trayId);
                if (trayData == null)
                    continue;

                if (row < trayRows.Count && col < trayRows[row].childCount)
                {
                    Transform tray = trayRows[row].GetChild(col);
                    SetupTray(tray, trayData);
                }
                else
                {
                    Debug.LogWarning($"Row {row} or Col {col} out of range!");
                }
            }
        }
    }

    // ---------------------------------------------------------------
    // OBSTACLE SETUP
    // ---------------------------------------------------------------

    void SetupObstacles(LevelData data)
    {
        foreach (GameObject go in activeFoodLocks.Values)
        {
            if (go != null)
                Destroy(go);
        }
        activeFoodLocks.Clear();

        foreach (GameObject go in activeHardLocks.Values)
        {
            if (go != null)
                Destroy(go);
        }
        activeHardLocks.Clear();

        if (data.obstacle == null || data.obstacle.Count == 0)
            return;

        foreach (ObstacleData obs in data.obstacle)
        {
            if (obs == null)
                continue;

            if (obs.type == "FoodLock")
                SetupFoodLock(obs, data);
            else if (obs.type == "HardLock")
                SetupHardLock(obs, data);
            else if (obs.type == "Ice")
                SetupIce(obs, data);
        }
    }

    void SetupFoodLock(ObstacleData obs, LevelData data)
    {
        if (foodLockPrefab == null)
        {
            Debug.LogWarning("FoodLock Prefab chưa được gán vào LevelLoader!");
            return;
        }

        Transform trayTransform = GetTrayTransformByLayoutPosition(obs.layout, data);
        if (trayTransform == null)
        {
            Debug.LogWarning($"Không tìm thấy tray tại layout position {obs.layout}");
            return;
        }

        GameObject lockGO = Instantiate(foodLockPrefab, trayTransform);
        lockGO.name = "FoodLock";
        lockGO.SetActive(true);

        Sprite foodSprite = null;

        if (!string.IsNullOrEmpty(obs.FoodLockImg) &&
            int.TryParse(obs.FoodLockImg, out int foodId) &&
            foodMap.TryGetValue(foodId, out Sprite foundSprite))
        {
            foodSprite = foundSprite;
        }
        else
        {
            Debug.LogWarning($"FoodLock: Không tìm thấy sprite cho FoodID={obs.FoodLockImg}");
        }

        FoodLockController controller = lockGO.GetComponent<FoodLockController>();
        if (controller != null)
        {
            controller.Init(obs.FoodLockImg, foodSprite);

            Debug.Log(
                $"[FoodLock] Layout={obs.layout}, " +
                $"FoodID={obs.FoodLockImg}, " +
                $"Sprite={(foodSprite != null ? foodSprite.name : "NULL")}, " +
                $"Renderer={(controller.foodImageRenderer != null ? controller.foodImageRenderer.name : "NULL")}"
            );
        }
        else
        {
            Debug.LogError($"FoodLockController không tồn tại tại layout={obs.layout}");
        }

        activeFoodLocks[obs.layout] = lockGO;
    }

    private void SetupIce(ObstacleData obs, LevelData data)
    {
        if (obs.slot < 1 || obs.slot > 3)
        {
            Debug.LogWarning("[Ice] slot must be 1..3");
            return;
        }

        Transform tray = GetTrayTransformByLayoutPosition(obs.layout, data);
        if (tray == null)
            return;

        Transform foodContainer = null;

        if (obs.plate == -1)
        {
            int index = 0;
            foreach (Transform child in tray)
            {
                if (child.name != "TrayFood")
                    continue;

                if (++index == obs.slot)
                {
                    foodContainer = child;
                    break;
                }
            }
        }
        else
        {
            int layoutId = 0;

            for (int r = 0; r < data.layout.Length; r++)
            {
                for (int c = 0; c < data.layout[r].row.Length; c++)
                {
                    if (r < trayRows.Count &&
                        c < trayRows[r].childCount &&
                        tray == trayRows[r].GetChild(c))
                    {
                        layoutId = data.layout[r].row[c];
                    }
                }
            }

            TrayData trayData = GetTrayData(data.trays, layoutId);

            if (trayData == null ||
                trayData.hidden == null ||
                obs.plate < 0 ||
                obs.plate >= trayData.hidden.Count)
            {
                return;
            }

            Transform col = tray.Find("PlateCol");
            int containerIndex = trayData.hidden.Count - 1 - obs.plate;
            Transform container = col != null
                ? col.Find("PlateContainer_" + containerIndex)
                : null;

            if (container == null)
            {
                Debug.LogWarning("[Ice] missing plate at layout=" + obs.layout);
                return;
            }

            List<Transform> plateFoods = new List<Transform>();

            foreach (Transform t in container.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PlateFood")
                    plateFoods.Add(t);
            }

            plateFoods.Sort((a, b) => a.localPosition.y.CompareTo(b.localPosition.y));

            if (plateFoods.Count >= obs.slot)
                foodContainer = plateFoods[obs.slot - 1];
        }

        if (foodContainer == null)
            return;

        SpriteRenderer sr = foodContainer.childCount > 0
            ? foodContainer.GetChild(0).GetComponent<SpriteRenderer>()
            : null;

        if (sr == null || !sr.enabled || sr.sprite == null)
        {
            Debug.LogWarning(
                $"[Ice] target is empty: layout={obs.layout}, plate={obs.plate}, slot={obs.slot}"
            );
            return;
        }

        IceCell.Ensure(foodContainer).SetLayers(2);
    }

    void SetupHardLock(ObstacleData obs, LevelData data)
    {
        if (hardLockPrefab == null)
        {
            Debug.LogWarning("HardLock Prefab chưa được gán vào LevelLoader!");
            return;
        }

        Transform trayTransform = GetTrayTransformByLayoutPosition(obs.layout, data);
        if (trayTransform == null)
        {
            Debug.LogWarning($"Không tìm thấy tray tại layout position {obs.layout} cho HardLock");
            return;
        }

        GameObject hardLockGO = Instantiate(hardLockPrefab, trayTransform);
        hardLockGO.name = "HardLock";
        hardLockGO.SetActive(true);

        activeHardLocks[obs.layout] = hardLockGO;
        Debug.Log($"HardLock spawned at layout position {obs.layout}");
    }

    Transform GetTrayTransformByLayoutPosition(int layoutPosition, LevelData data)
    {
        if (data.layout == null)
            return null;

        int counter = 0;

        for (int row = 0; row < data.layout.Length; row++)
        {
            if (data.layout[row] == null || data.layout[row].row == null)
                continue;

            for (int col = 0; col < data.layout[row].row.Length; col++)
            {
                counter++;

                if (counter == layoutPosition)
                {
                    if (row < trayRows.Count && col < trayRows[row].childCount)
                        return trayRows[row].GetChild(col);

                    return null;
                }
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    // PUBLIC: Called by TrayManager when 3 matching foods are eaten
    // ---------------------------------------------------------------

    public void OnFoodEaten(string foodTypeId)
    {
        if (currentLevelData == null || currentLevelData.obstacle == null)
            return;

        foreach (ObstacleData obs in currentLevelData.obstacle)
        {
            if (obs == null || obs.type != "FoodLock")
                continue;

            if (obs.FoodLockImg != foodTypeId)
                continue;

            if (activeFoodLocks.TryGetValue(obs.layout, out GameObject lockGO) &&
                lockGO != null)
            {
                lockGO.SetActive(false);
                Debug.Log(
                    $"FoodLock tại layout {obs.layout} đã được mở khóa bởi food {foodTypeId}"
                );
            }
        }
    }

    // Giữ lại hàm tương thích với script cũ. HardLock không thể mở khóa.
    public void UnlockHardLock(int layoutPosition)
    {
        Debug.Log($"HardLock tại layout {layoutPosition} là chướng ngại vật cố định.");
    }

    // ---------------------------------------------------------------
    // EXISTING HELPERS
    // ---------------------------------------------------------------

    TrayData GetTrayData(TrayCollection trays, int key)
    {
        if (trays == null || trays.items == null)
            return null;

        foreach (TrayItem item in trays.items)
        {
            if (item.key == key)
                return item.value;
        }

        return null;
    }

    void SetupTray(Transform tray, TrayData trayData)
    {
        if (templateInstance == null)
        {
            Debug.LogError($"Template null ở tray {tray.name}");
            return;
        }

        List<Transform> trayFoods = new List<Transform>();

        foreach (Transform child in tray)
        {
            if (child.name == "TrayFood")
                trayFoods.Add(child);
        }

        if (trayFoods.Count >= 3 && trayData.visible != null)
        {
            SetTrayFood(trayFoods[0], trayData.visible._1);
            SetTrayFood(trayFoods[1], trayData.visible._2);
            SetTrayFood(trayFoods[2], trayData.visible._3);

            foreach (Transform t in trayFoods)
                IceCell.Ensure(t).SetLayers(0);
        }

        Transform plateCol = tray.Find("PlateCol");

        if (plateCol == null)
        {
            Debug.LogError($"Không tìm thấy PlateCol trong {tray.name}");
            return;
        }

        for (int i = plateCol.childCount - 1; i >= 0; i--)
            DestroyImmediate(plateCol.GetChild(i).gameObject);

        int containerIndex = 0;

        if (trayData.hidden == null)
            return;

        for (int i = trayData.hidden.Count - 1; i >= 0; i--)
        {
            GameObject newContainer = Instantiate(templateInstance, plateCol);
            newContainer.SetActive(true);
            newContainer.name = "PlateContainer_" + containerIndex;

            SetupPlate(newContainer.transform, trayData.hidden[i], containerIndex);
            containerIndex++;
        }
    }

    void SetTrayFood(Transform trayFood, string foodTypeId)
    {
        if (trayFood == null || trayFood.childCount == 0)
            return;

        SpriteRenderer sr = trayFood.GetChild(0).GetComponent<SpriteRenderer>();
        SetFoodSprite(sr, foodTypeId);
    }

    void SetupPlate(Transform plateContainer, VisibleFood hidden, int containerIndex)
    {
        if (hidden == null)
            return;

        int diaOrder = 10 + (containerIndex * 2);
        float posY = containerIndex * 0.1f;

        Vector3 containerPos = plateContainer.localPosition;
        containerPos.y = posY;
        plateContainer.localPosition = containerPos;

        SpriteRenderer[] allRenderers =
            plateContainer.GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer sr in allRenderers)
        {
            if (sr == null)
                continue;

            if (sr.name.Contains("Dia") || sr.name.Contains("Plate"))
                sr.sortingOrder = diaOrder;
            else
                sr.sortingOrder = diaOrder + 2;
        }

        List<Transform> plateFoods = new List<Transform>();

        foreach (Transform child in plateContainer.GetComponentsInChildren<Transform>(true))
        {
            if (child != null && child.name == "PlateFood")
                plateFoods.Add(child);
        }

        plateFoods.Sort((a, b) => a.localPosition.y.CompareTo(b.localPosition.y));

        string[] foods = { hidden._1, hidden._2, hidden._3 };

        for (int i = 0; i < plateFoods.Count && i < foods.Length; i++)
        {
            Transform foodSlot = plateFoods[i];

            if (foodSlot == null || foodSlot.childCount == 0)
                continue;

            SpriteRenderer sr = foodSlot.GetChild(0).GetComponent<SpriteRenderer>();

            if (sr != null)
            {
                SetFoodSprite(sr, foods[i]);
                sr.sortingOrder = diaOrder + 2;
            }

            IceCell.Ensure(foodSlot).SetLayers(0);

            Transform iceTop = foodSlot.Find("Tanghulu_Ice_top");
            Transform iceBottom = foodSlot.Find("Tanghulu_Ice_bottom");

            if (iceBottom != null &&
                iceBottom.TryGetComponent(out SpriteRenderer bottomRenderer))
            {
                bottomRenderer.sortingOrder = diaOrder + 3;
            }

            if (iceTop != null &&
                iceTop.TryGetComponent(out SpriteRenderer topRenderer))
            {
                topRenderer.sortingOrder = diaOrder + 4;
            }
        }

        UnityEngine.Rendering.SortingGroup group =
            plateContainer.GetComponent<UnityEngine.Rendering.SortingGroup>();

        if (group != null)
            group.sortingOrder = diaOrder;
    }

    void SetFoodSprite(SpriteRenderer sr, string foodTypeId)
    {
        if (sr == null)
            return;

        if (string.IsNullOrEmpty(foodTypeId))
        {
            sr.enabled = false;
            sr.sprite = null;
            return;
        }

        if (int.TryParse(foodTypeId, out int id) && foodMap.ContainsKey(id))
        {
            sr.enabled = true;
            sr.sprite = foodMap[id];
        }
        else
        {
            sr.enabled = false;
            sr.sprite = null;
        }
    }

    public void ReloadCurrentLevel()
    {
        if (isReloading)
            return;

        isReloading = true;

        if (templateInstance == null)
        {
            Debug.LogError("Template null! Không thể reload.");
            isReloading = false;
            return;
        }

        ClearAllPlateContainers();
        LoadLevel(currentLevel);

        if (scoreManager != null)
        {
            scoreManager.RefreshFromUI();
            scoreManager.ReplayGame();
        }

        ShowObstacleTutorials();
        isReloading = false;
    }

    private void ClearAllPlateContainers()
    {
        foreach (Transform trayRow in trayRows)
        {
            for (int i = 0; i < trayRow.childCount; i++)
            {
                Transform tray = trayRow.GetChild(i);
                Transform plateCol = tray.Find("PlateCol");

                if (plateCol != null)
                {
                    for (int j = plateCol.childCount - 1; j >= 0; j--)
                        DestroyImmediate(plateCol.GetChild(j).gameObject);
                }
            }
        }
    }

    public void LoadNextLevel()
    {
        currentLevel++;
        hasAutoReloaded = false;

        LoadLevel(currentLevel);

        hasAutoReloaded = true;

        if (scoreManager != null)
        {
            scoreManager.RefreshFromUI();
            scoreManager.ResetGame();
        }

        ShowObstacleTutorials();
    }

    public LevelData GetCurrentLevelData()
    {
        return currentLevelData;
    }
}
