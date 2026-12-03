
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BottomNavController : MonoBehaviour
{
    [System.Serializable]
    public class NavItem
    {
        public Button button;
        public Image background;
        public RectTransform icon;
        public TMP_Text label;
        public GameObject page;
        public LayoutElement layoutElement;
    }

    [Header("Navigation")]
    public NavItem[] navItems;
    public int defaultTab = 2;

    [Header("Animation")]
    public float animationDuration = 0.15f;
    [Range(0f, 1f)]
    public float passingEffect = 0.35f;

    [Header("Button")]
    public float normalButton = 160f;
    public float selectedButton = 280f;

    [Header("Background")]
    public Sprite normalBackground;
    public Sprite selectedBackground;

    [Header("Icon")]
    public float normalIcon = 1f;
    public float selectedIcon = 1.9f;

    [Header("Icon Position")]
    public float normalPos = 0f;
    public float selectedPos = 40f;

    private int currentIndex = -1;
    private float visualPosition;
    private Coroutine navigationAnimation;
    private RectTransform navLayout;

    private float[] startWidths;
    private Vector3[] startScales;
    private Vector2[] startPositions;

    private void Start()
    {
        navLayout = transform as RectTransform;

        if (navItems == null || navItems.Length == 0)
            return;

        for (int i = 0; i < navItems.Length; i++)
        {
            int index = i;
            NavItem item = navItems[i];

            item.button.onClick.AddListener(
                () => SelectTab(index)
            );

            SetButtonState(item, false);
            item.page.SetActive(false);
        }

        defaultTab = Mathf.Clamp(
            defaultTab, 0, navItems.Length - 1
        );

        currentIndex = defaultTab;
        visualPosition = defaultTab;

        SetButtonState(navItems[defaultTab], true);
        navItems[defaultTab].page.SetActive(true);

        RebuildLayout();
    }

    public void SelectTab(int index)
    {
        if (index < 0 || index >= navItems.Length)
            return;

        if (index == currentIndex)
            return;

        currentIndex = index;

        // Mo Page ngay lap tuc
        for (int i = 0; i < navItems.Length; i++)
        {
            navItems[i].page.SetActive(i == index);
        }

        // Ngat animation cu, giu trang thai hien tai
        if (navigationAnimation != null)
        {
            StopCoroutine(navigationAnimation);
            navigationAnimation = null;
        }

        navigationAnimation = StartCoroutine(
            AnimateNavigation(index)
        );
    }

    private IEnumerator AnimateNavigation(int targetIndex)
    {
        int count = navItems.Length;

        startWidths = new float[count];
        startScales = new Vector3[count];
        startPositions = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            NavItem item = navItems[i];

            startWidths[i] = item.layoutElement.preferredWidth;
            startScales[i] = item.icon.localScale;
            startPositions[i] = item.icon.anchoredPosition;
        }

        float startVisualPosition = visualPosition;
        float elapsed = 0f;
        float duration = Mathf.Max(0.001f, animationDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Chuyen dong nhanh, muot
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            visualPosition = Mathf.Lerp(
                startVisualPosition,
                targetIndex,
                easedT
            );

            for (int i = 0; i < count; i++)
            {
                NavItem item = navItems[i];

                // Do gan cua vung chon voi tung Tab
                float distance = Mathf.Abs(i - visualPosition);

                float influence = Mathf.Clamp01(1f - distance);

                // Tab trung gian chi phong to nhe
                if (i != targetIndex)
                {
                    influence *= passingEffect;
                }

                // Tab dich duoc phong to hoan toan
                if (i == targetIndex)
                {
                    influence = Mathf.Max(influence, easedT);
                }

                float width = Mathf.Lerp(
                    normalButton,
                    selectedButton,
                    influence
                );

                float scale = Mathf.Lerp(
                    normalIcon,
                    selectedIcon,
                    influence
                );

                float posY = Mathf.Lerp(
                    normalPos,
                    selectedPos,
                    influence
                );

                // Giu Tab cu thu nho muot
                if (i == Mathf.RoundToInt(startVisualPosition))
                {
                    width = Mathf.Lerp(
                        startWidths[i],
                        width,
                        easedT
                    );

                    scale = Mathf.Lerp(
                        startScales[i].x,
                        scale,
                        easedT
                    );

                    posY = Mathf.Lerp(
                        startPositions[i].y,
                        posY,
                        easedT
                    );
                }

                item.layoutElement.preferredWidth = width;
                item.icon.localScale = Vector3.one * scale;

                Vector2 position = item.icon.anchoredPosition;
                position.y = posY;
                item.icon.anchoredPosition = position;

                // Background thay doi theo vung chon
                UpdateBackground(
                    item,
                    i == targetIndex && influence > 0.5f
                );

                // Chi hien label cua Tab dich
                item.label.gameObject.SetActive(
                    i == targetIndex
                );
            }

            RebuildLayout();

            yield return null;
        }

        visualPosition = targetIndex;

        for (int i = 0; i < count; i++)
        {
            SetButtonState(
                navItems[i],
                i == targetIndex
            );
        }

        RebuildLayout();

        navigationAnimation = null;
    }

    private void SetButtonState(NavItem item, bool selected)
    {
        item.layoutElement.preferredWidth = selected
            ? selectedButton
            : normalButton;

        item.icon.localScale = Vector3.one * (
            selected ? selectedIcon : normalIcon
        );

        Vector2 position = item.icon.anchoredPosition;

        position.y = selected
            ? selectedPos
            : normalPos;

        item.icon.anchoredPosition = position;

        item.label.gameObject.SetActive(selected);

        UpdateBackground(item, selected);
    }

    private void UpdateBackground(NavItem item, bool selected)
    {
        if (item.background == null)
            return;

        Sprite sprite = selected
            ? selectedBackground
            : normalBackground;

        if (sprite != null)
        {
            item.background.sprite = sprite;
        }
    }

    private void RebuildLayout()
    {
        if (navLayout != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                navLayout
            );
        }
    }
}
