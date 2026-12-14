using UnityEngine;

public class IceBoardController : MonoBehaviour
{
    // Only ice on VISIBLE TrayFood breaks. Hidden plate ice is untouched.
    // Called BEFORE the current tray reveals its next PlateContainer.
    public void OnNaturalTripleEaten()
    {
        TrayFoodSlot[] slots = FindObjectsOfType<TrayFoodSlot>();
        int thawed = 0;
        foreach (TrayFoodSlot slot in slots)
        {
            if (slot == null || slot.IsEmpty()) continue;
            IceCell ice = slot.GetComponent<IceCell>();
            if (ice != null && ice.IsFrozen)
            {
                ice.BreakOneLayer();
                thawed++;
            }
        }
        Debug.Log($"[Ice] Natural match: thawed one layer on {thawed} visible foods");
    }
}
