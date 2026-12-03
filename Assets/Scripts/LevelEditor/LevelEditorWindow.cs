using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class LevelEditorWindow : EditorWindow
{
    private LevelData levelData;
    private Vector2 scroll;
    private bool showFoodSelector;
    private int selectedFoodIndex = 0;
    private int fillQuantity = 0;
    private bool showFillPanel = false;

    // Dictionary để lưu số lượng tối đa cho mỗi food type
    private Dictionary<string, int> foodTypeLimits = new Dictionary<string, int>();

    private readonly string[] allFoodOptions =
    {
        "1","2","3","4","5",
        "6","7","8","9","10",
        "11","12","13","14","15",
        "16","17","18","19","20",
        "21","22","23","24","25",
        "26","27","28","29","30"
    };

    private readonly string[] boosterOptions = new string[]
    {
        "RandomTripleClear",
        "Shuffle",
        "FoodPurge",
        "FlameBooster"
    };

    private readonly string[] obstacleOptions = new string[]
    {
        "FoodLock",
        "HardLock",
        "FrozenFood",
        "NPCOrder"
    };

    [MenuItem("Tools/Foodie Level Editor")]
    public static void ShowWindow()
    {
        GetWindow<LevelEditorWindow>("Foodie Level Editor");
    }

    private void OnEnable()
    {
        CreateNewLevel();
    }

    private void CreateNewLevel()
    {
        levelData = new LevelData();

        levelData.level = 1;
        levelData.time = 300;
        levelData.step = 15;
        levelData.perfect = 0;

        levelData.booster = new List<BoosterData>();
        levelData.obstacle = new List<ObstacleData>();

        levelData.foodTypes = new List<string>();
        foodTypeLimits.Clear();

        levelData.layout = new LayoutRow[]
        {
            new LayoutRow { row = new int[] { 1, 2, 3 } },
            new LayoutRow { row = new int[] { 4, 5, 6 } },
            new LayoutRow { row = new int[] { 7, 8, 9 } },
            new LayoutRow { row = new int[] { 10, 11, 12 } }
        };

        levelData.trays = new TrayCollection();
        levelData.trays.items = new List<TrayItem>();

        for (int i = 1; i <= 12; i++)
        {
            TrayItem tray = new TrayItem();
            tray.key = i;
            tray.value = new TrayData();
            tray.value.visible = new VisibleFood();
            tray.value.hidden = new List<VisibleFood>();
            levelData.trays.items.Add(tray);
        }
    }

    private void OnGUI()
    {
        if (levelData == null)
        {
            CreateNewLevel();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);

        DrawLevelInfo();
        GUILayout.Space(10);

        DrawFoodTypes();
        GUILayout.Space(10);

        DrawFillPanel();
        GUILayout.Space(10);

        DrawBoosters();
        GUILayout.Space(10);

        DrawObstacles();
        GUILayout.Space(10);

        DrawGrid();
        GUILayout.Space(20);

        DrawButtons();

        EditorGUILayout.EndScrollView();
    }

    private void DrawLevelInfo()
    {
        GUILayout.Label("Level Info", EditorStyles.boldLabel);

        levelData.level = EditorGUILayout.IntField("Level", levelData.level);
        levelData.time = EditorGUILayout.IntField("Time", levelData.time);

        int oldStep = levelData.step;
        levelData.step = EditorGUILayout.IntField("Step", levelData.step);

        if (oldStep != levelData.step)
        {
            fillQuantity = 0;
            showFillPanel = false;
        }

        levelData.perfect = EditorGUILayout.IntField("Perfect", levelData.perfect);

        int totalSlots = levelData.step * 3;
        EditorGUILayout.LabelField("Total Slots Needed:", totalSlots.ToString());
    }

    private void DrawFillPanel()
    {
        if (levelData.foodTypes.Count == 0) return;

        GUILayout.Label("Quick Fill Tool", EditorStyles.boldLabel);

        showFillPanel = EditorGUILayout.Foldout(showFillPanel, "Show Fill Panel");

        if (!showFillPanel) return;

        EditorGUILayout.BeginVertical("box");

        // Hiển thị tổng quan
        int totalSlots = levelData.step * 3;
        int currentFilled = CalculateCurrentFilled();
        int totalQuantitySet = foodTypeLimits.Values.Sum();
        int remainingSlots = totalSlots - currentFilled;

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label($"Current Filled: {currentFilled}", GUILayout.Width(150));
        GUILayout.Label($"Total Quantity Set: {totalQuantitySet}", GUILayout.Width(150));
        GUILayout.Label($"Remaining Slots: {remainingSlots}", GUILayout.Width(150));
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(10);

        // Chọn food type và set số lượng tối đa
        List<string> foodList = new List<string>(levelData.foodTypes);
        if (selectedFoodIndex >= foodList.Count) selectedFoodIndex = 0;

        selectedFoodIndex = EditorGUILayout.Popup("Food Type", selectedFoodIndex, foodList.ToArray());
        string selectedFood = foodList[selectedFoodIndex];

        // Hiển thị và set limit cho food type
        if (!foodTypeLimits.ContainsKey(selectedFood))
        {
            foodTypeLimits[selectedFood] = 0;
        }

        int currentLimit = foodTypeLimits[selectedFood];
        int newLimit = EditorGUILayout.IntField($"Max quantity for {selectedFood}", currentLimit);

        if (newLimit != currentLimit && newLimit >= 0)
        {
            foodTypeLimits[selectedFood] = newLimit;
            totalQuantitySet = foodTypeLimits.Values.Sum();
        }

        // Hiển thị tất cả limits
        EditorGUILayout.LabelField("Current Limits:", EditorStyles.boldLabel);
        foreach (var limit in foodTypeLimits)
        {
            int currentCount = GetCurrentFoodCount(limit.Key);
            EditorGUILayout.LabelField($"  {limit.Key}: {currentCount}/{limit.Value}");
        }

        // Số lượng cần fill
        fillQuantity = EditorGUILayout.IntField("Quantity to Fill", fillQuantity);

        int maxCanFill = Mathf.Min(remainingSlots, foodTypeLimits[selectedFood] - GetCurrentFoodCount(selectedFood));

        if (fillQuantity > maxCanFill)
        {
            EditorGUILayout.HelpBox($"Cannot fill more than {maxCanFill} slots for {selectedFood} (Limit: {foodTypeLimits[selectedFood]}, Current: {GetCurrentFoodCount(selectedFood)})", MessageType.Warning);
        }

        if (GUILayout.Button("Apply Fill") && fillQuantity > 0 && fillQuantity <= maxCanFill)
        {
            ApplyFill(selectedFood, fillQuantity);
        }

        if (GUILayout.Button("Validate All Slots"))
        {
            ValidateAllSlots();
        }

        EditorGUILayout.EndVertical();
    }

    private int GetCurrentFoodCount(string foodType)
    {
        int count = 0;

        foreach (TrayItem tray in levelData.trays.items)
        {
            if (IsHardLocked(tray.key)) continue;

            if (tray.value.visible._1 == foodType) count++;
            if (tray.value.visible._2 == foodType) count++;
            if (tray.value.visible._3 == foodType) count++;

            foreach (var hidden in tray.value.hidden)
            {
                if (hidden._1 == foodType) count++;
                if (hidden._2 == foodType) count++;
                if (hidden._3 == foodType) count++;
            }
        }

        return count;
    }

    private int CalculateCurrentFilled()
    {
        int filled = 0;

        foreach (TrayItem tray in levelData.trays.items)
        {
            if (IsHardLocked(tray.key)) continue;

            if (!string.IsNullOrEmpty(tray.value.visible._1)) filled++;
            if (!string.IsNullOrEmpty(tray.value.visible._2)) filled++;
            if (!string.IsNullOrEmpty(tray.value.visible._3)) filled++;

            foreach (var hidden in tray.value.hidden)
            {
                if (!string.IsNullOrEmpty(hidden._1)) filled++;
                if (!string.IsNullOrEmpty(hidden._2)) filled++;
                if (!string.IsNullOrEmpty(hidden._3)) filled++;
            }
        }

        return filled;
    }

    private bool IsHardLocked(int trayId)
    {
        foreach (var obstacle in levelData.obstacle)
        {
            if (obstacle.type == "HardLock" && obstacle.layout == trayId)
            {
                return true;
            }
        }
        return false;
    }

    private void ApplyFill(string foodType, int quantity)
    {
        int filled = 0;
        int maxQuantity = quantity;

        foreach (TrayItem tray in levelData.trays.items)
        {
            if (IsHardLocked(tray.key)) continue;

            if (string.IsNullOrEmpty(tray.value.visible._1))
            {
                tray.value.visible._1 = foodType;
                filled++;
                if (filled >= maxQuantity) break;
            }
            if (string.IsNullOrEmpty(tray.value.visible._2))
            {
                tray.value.visible._2 = foodType;
                filled++;
                if (filled >= maxQuantity) break;
            }
            if (string.IsNullOrEmpty(tray.value.visible._3))
            {
                tray.value.visible._3 = foodType;
                filled++;
                if (filled >= maxQuantity) break;
            }

            if (tray.value.hidden.Count == 0)
            {
                tray.value.hidden.Add(new VisibleFood());
            }

            for (int i = 0; i < tray.value.hidden.Count; i++)
            {
                if (string.IsNullOrEmpty(tray.value.hidden[i]._1))
                {
                    tray.value.hidden[i]._1 = foodType;
                    filled++;
                    if (filled >= maxQuantity) break;
                }
                if (string.IsNullOrEmpty(tray.value.hidden[i]._2))
                {
                    tray.value.hidden[i]._2 = foodType;
                    filled++;
                    if (filled >= maxQuantity) break;
                }
                if (string.IsNullOrEmpty(tray.value.hidden[i]._3))
                {
                    tray.value.hidden[i]._3 = foodType;
                    filled++;
                    if (filled >= maxQuantity) break;
                }

                if (i == tray.value.hidden.Count - 1 && filled < maxQuantity)
                {
                    tray.value.hidden.Add(new VisibleFood());
                }
            }

            if (filled >= maxQuantity) break;
        }

        Debug.Log($"Filled {filled} slots with food type {foodType}");
        Repaint();
    }

    private void ValidateAllSlots()
    {
        int totalSlots = levelData.step * 3;
        int currentFilled = CalculateCurrentFilled();
        int totalQuantitySet = foodTypeLimits.Values.Sum();

        if (currentFilled < totalSlots)
        {
            EditorUtility.DisplayDialog("Validation Failed",
                $"Total slots needed: {totalSlots}\nCurrent filled: {currentFilled}\nMissing: {totalSlots - currentFilled} slots\nTotal Quantity Set: {totalQuantitySet}",
                "OK");
        }
        else if (currentFilled > totalSlots)
        {
            EditorUtility.DisplayDialog("Validation Failed",
                $"Total slots needed: {totalSlots}\nCurrent filled: {currentFilled}\nExcess: {currentFilled - totalSlots} slots\nTotal Quantity Set: {totalQuantitySet}",
                "OK");
        }
        else
        {
            // Kiểm tra limits
            bool limitExceeded = false;
            string limitMessage = "";

            foreach (var limit in foodTypeLimits)
            {
                int currentCount = GetCurrentFoodCount(limit.Key);
                if (currentCount > limit.Value)
                {
                    limitExceeded = true;
                    limitMessage += $"{limit.Key}: {currentCount}/{limit.Value} (exceeded by {currentCount - limit.Value})\n";
                }
            }

            if (limitExceeded)
            {
                EditorUtility.DisplayDialog("Validation Failed",
                    $"Food type limits exceeded:\n{limitMessage}",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Validation Passed",
                    $"Perfect! All {totalSlots} slots are correctly filled.\nTotal Quantity Set: {totalQuantitySet}\nAll food type limits are respected.",
                    "OK");
            }
        }

        // Kiểm tra các tray không bị HardLock có bị null cả 3 slot không
        List<int> invalidTrays = new List<int>();
        foreach (TrayItem tray in levelData.trays.items)
        {
            if (IsHardLocked(tray.key)) continue;

            bool allVisibleNull = string.IsNullOrEmpty(tray.value.visible._1) &&
                                  string.IsNullOrEmpty(tray.value.visible._2) &&
                                  string.IsNullOrEmpty(tray.value.visible._3);

            if (allVisibleNull)
            {
                invalidTrays.Add(tray.key);
            }
        }

        if (invalidTrays.Count > 0)
        {
            EditorUtility.DisplayDialog("Validation Warning",
                $"These trays have all null visible slots (not allowed except HardLock):\n{string.Join(", ", invalidTrays)}",
                "OK");
        }
    }

    private void DrawBoosters()
    {
        GUILayout.Label("Boosters", EditorStyles.boldLabel);

        List<BoosterData> boostersToRemove = new List<BoosterData>();

        for (int i = 0; i < levelData.booster.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            int selectedIndex = System.Array.IndexOf(boosterOptions, levelData.booster[i].type);
            if (selectedIndex < 0) selectedIndex = 0;

            int newIndex = EditorGUILayout.Popup("Booster " + (i + 1), selectedIndex, boosterOptions);
            levelData.booster[i].type = boosterOptions[newIndex];

            if (GUILayout.Button("Remove", GUILayout.Width(60)))
            {
                boostersToRemove.Add(levelData.booster[i]);
            }

            EditorGUILayout.EndHorizontal();
        }

        foreach (var booster in boostersToRemove)
        {
            levelData.booster.Remove(booster);
        }

        if (GUILayout.Button("Add Booster"))
        {
            levelData.booster.Add(new BoosterData { type = "RandomTripleClear" });
        }
    }

    private void DrawObstacles()
    {
        GUILayout.Label("Obstacles", EditorStyles.boldLabel);

        List<ObstacleData> obstaclesToRemove = new List<ObstacleData>();

        for (int i = 0; i < levelData.obstacle.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();

            int selectedIndex = System.Array.IndexOf(obstacleOptions, levelData.obstacle[i].type);
            if (selectedIndex < 0) selectedIndex = 0;

            int newIndex = EditorGUILayout.Popup("Type", selectedIndex, obstacleOptions);
            levelData.obstacle[i].type = obstacleOptions[newIndex];

            levelData.obstacle[i].layout = EditorGUILayout.IntField("Layout", levelData.obstacle[i].layout);

            if (levelData.obstacle[i].type == "FoodLock")
            {
                List<string> foodOptions = new List<string>();
                foodOptions.Add("null");
                foodOptions.AddRange(levelData.foodTypes);

                int foodLockIndex = 0;
                for (int j = 0; j < foodOptions.Count; j++)
                {
                    if (foodOptions[j] == levelData.obstacle[i].FoodLockImg)
                    {
                        foodLockIndex = j;
                        break;
                    }
                }

                int newFoodLockIndex = EditorGUILayout.Popup("FoodLock Image", foodLockIndex, foodOptions.ToArray());
                levelData.obstacle[i].FoodLockImg = newFoodLockIndex == 0 ? null : foodOptions[newFoodLockIndex];
            }

            EditorGUILayout.EndVertical();

            if (GUILayout.Button("Remove", GUILayout.Width(60), GUILayout.Height(40)))
            {
                obstaclesToRemove.Add(levelData.obstacle[i]);
            }

            EditorGUILayout.EndHorizontal();
        }

        foreach (var obstacle in obstaclesToRemove)
        {
            levelData.obstacle.Remove(obstacle);
        }

        if (GUILayout.Button("Add Obstacle"))
        {
            levelData.obstacle.Add(new ObstacleData { type = "FoodLock", layout = 0, FoodLockImg = "" });
        }
    }

    private void DrawFoodTypes()
    {
        GUILayout.Label("Food Types", EditorStyles.boldLabel);

        if (GUILayout.Button("Select Food Types"))
        {
            showFoodSelector = !showFoodSelector;
        }

        GUILayout.Label("Selected: " + (levelData.foodTypes.Count > 0 ? string.Join(", ", levelData.foodTypes) : "None"));

        if (!showFoodSelector) return;

        EditorGUILayout.BeginVertical("box");

        for (int row = 0; row < 10; row++)
        {
            EditorGUILayout.BeginHorizontal();

            for (int col = 0; col < 3; col++)
            {
                int index = row + (col * 10);
                if (index >= allFoodOptions.Length) continue;

                string food = allFoodOptions[index];
                bool hasFood = levelData.foodTypes.Contains(food);
                bool newValue = EditorGUILayout.ToggleLeft(food, hasFood, GUILayout.Width(70));

                if (newValue != hasFood)
                {
                    if (newValue)
                    {
                        levelData.foodTypes.Add(food);
                        if (!foodTypeLimits.ContainsKey(food))
                        {
                            foodTypeLimits[food] = 0;
                        }
                    }
                    else
                    {
                        levelData.foodTypes.Remove(food);
                        foodTypeLimits.Remove(food);
                    }

                    levelData.foodTypes = levelData.foodTypes.Distinct().OrderBy(x => int.Parse(x)).ToList();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawGrid()
    {
        GUILayout.Label("Tray Editor", EditorStyles.boldLabel);

        foreach (LayoutRow row in levelData.layout)
        {
            EditorGUILayout.BeginHorizontal();

            foreach (int trayId in row.row)
            {
                DrawTray(trayId);
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawTray(int trayId)
    {
        TrayItem tray = levelData.trays.items.Find(x => x.key == trayId);
        if (tray == null) return;

        bool isHardLocked = IsHardLocked(trayId);

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        if (isHardLocked)
        {
            boxStyle.normal.textColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            GUI.enabled = false;
        }

        EditorGUILayout.BeginVertical(boxStyle, GUILayout.Width(220));

        GUILayout.Label("Tray " + trayId + (isHardLocked ? " [HARD LOCKED]" : ""));

        if (isHardLocked)
        {
            GUILayout.Label("This tray is HARD LOCKED!", EditorStyles.miniLabel);
        }

        GUILayout.Label("Visible");
        tray.value.visible._1 = FoodField("_1", tray.value.visible._1, isHardLocked);
        tray.value.visible._2 = FoodField("_2", tray.value.visible._2, isHardLocked);
        tray.value.visible._3 = FoodField("_3", tray.value.visible._3, isHardLocked);

        GUILayout.Space(5);
        GUILayout.Label("Hidden");

        for (int i = 0; i < tray.value.hidden.Count; i++)
        {
            EditorGUILayout.BeginVertical("box");

            tray.value.hidden[i]._1 = FoodField("_1", tray.value.hidden[i]._1, isHardLocked);
            tray.value.hidden[i]._2 = FoodField("_2", tray.value.hidden[i]._2, isHardLocked);
            tray.value.hidden[i]._3 = FoodField("_3", tray.value.hidden[i]._3, isHardLocked);

            if (!isHardLocked && GUILayout.Button("Remove Layer"))
            {
                tray.value.hidden.RemoveAt(i);
                break;
            }

            EditorGUILayout.EndVertical();
        }

        if (!isHardLocked && GUILayout.Button("Add Hidden"))
        {
            tray.value.hidden.Add(new VisibleFood());
        }

        EditorGUILayout.EndVertical();

        if (isHardLocked)
        {
            GUI.enabled = true;
        }
    }

    private string FoodField(string label, string current, bool disabled)
    {
        List<string> options = new List<string>();
        options.Add("null");

        // Chỉ hiển thị các food type chưa đạt giới hạn
        List<string> availableFoods = new List<string>();
        foreach (string food in levelData.foodTypes)
        {
            int currentCount = GetCurrentFoodCount(food);
            int limit = foodTypeLimits.ContainsKey(food) ? foodTypeLimits[food] : 0;

            // Nếu đang là giá trị current, vẫn cho phép chọn (để có thể thay đổi)
            if (current == food || currentCount < limit || limit == 0)
            {
                availableFoods.Add(food);
            }
        }

        options.AddRange(availableFoods);

        if (options.Count == 1)
        {
            EditorGUILayout.LabelField(label, "No food types selected");
            return null;
        }

        int index = 0;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i] == current)
            {
                index = i;
                break;
            }
        }

        int newIndex;
        if (disabled)
        {
            EditorGUILayout.LabelField(label, options[index]);
            newIndex = index;
        }
        else
        {
            newIndex = EditorGUILayout.Popup(label, index, options.ToArray());
        }

        string newValue = options[newIndex] == "null" ? null : options[newIndex];

        // Nếu giá trị thay đổi, cập nhật
        if (newValue != current && !disabled)
        {
            Repaint();
        }

        return newValue;
    }

    private void DrawButtons()
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("New"))
        {
            CreateNewLevel();
        }

        if (GUILayout.Button("Save JSON"))
        {
            SaveJson();
        }

        if (GUILayout.Button("Load JSON"))
        {
            LoadJson();
        }

        EditorGUILayout.EndHorizontal();
    }

    private void SaveJson()
    {
        string path = EditorUtility.SaveFilePanel("Save Level", "", "Level_" + levelData.level, "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = JsonUtility.ToJson(levelData, true);
        File.WriteAllText(path, json);
        AssetDatabase.Refresh();
    }

    private void LoadJson()
    {
        string path = EditorUtility.OpenFilePanel("Load Level", "", "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = File.ReadAllText(path);
        levelData = JsonUtility.FromJson<LevelData>(json);

        // Khởi tạo lại limits cho food types
        foodTypeLimits.Clear();
        foreach (string food in levelData.foodTypes)
        {
            foodTypeLimits[food] = 0;
        }

        Repaint();
    }
}