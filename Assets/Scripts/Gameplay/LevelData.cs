using System;
using System.Collections.Generic;

[Serializable]
public class LevelData
{
    public int level;
    public int time;
    public List<BoosterData> booster;
    public List<ObstacleData> obstacle;
    public List<ShipperOrderData> shipperOrders;
    public List<string> foodTypes;
    public int perfect;
    public int step;
    public LayoutRow[] layout;
    public TrayCollection trays;
}
[Serializable] public class BoosterData { public string type; }
[Serializable]
public class ObstacleData
{
    public string type;
    public int layout;
    public string FoodLockImg;
    // Ice only: -1 = visible TrayFood; 0 = hidden[0] (next plate); 1.. = deeper plates.
    public int plate = -1;
    // Ice only: 1,2,3 = slot on target tray/plate.
    public int slot;
}
[Serializable]
public class ShipperOrderData
{
    public int startStep;
    public int duration;
    public List<string> foods;
}
[Serializable] public class LayoutRow { public int[] row; }
[Serializable] public class TrayCollection { public List<TrayItem> items; }
[Serializable] public class TrayItem { public int key; public TrayData value; }
[Serializable] public class TrayData { public VisibleFood visible; public List<VisibleFood> hidden; }
[Serializable] public class VisibleFood { public string _1; public string _2; public string _3; }
