using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Экран выбора сказки: карточки в ряд горизонтальной каруселью.
/// Канвас портретный (1080x1920), поэтому карточка узкая — 250 точек, четыре
/// штуки занимают 1054 из 1080. Тексты подгоняются через resizeTextForBestFit,
/// поэтому за границы карточки не выходят. Описания уровня нет: достаточно
/// названия и фразы.
/// </summary>
public static class StorySelect
{
    private const string PanelName = "StorySelectPanel";

    private const float CardWidth = 250f;
    private const float CardHeight = 400f;
    private const float CardGap = 18f;

    private static readonly Color Backdrop = new Color(0.04f, 0.06f, 0.11f, 0.98f);
    private static readonly Color CardOpen = new Color(0.16f, 0.23f, 0.35f, 1f);
    private static readonly Color CardCurrent = new Color(0.24f, 0.34f, 0.52f, 1f);
    private static readonly Color CardLocked = new Color(0.11f, 0.12f, 0.15f, 1f);
    private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    private static readonly Color Dim = new Color(0.72f, 0.76f, 0.84f);
    private static readonly Color Muted = new Color(0.45f, 0.47f, 0.52f);

    private static GameObject panel;
    private static GameManager game;

    public static bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
    }

    public static void Open(GameManager manager)
    {
        game = manager;

        if (panel == null)
        {
            Build();
        }

        if (panel == null)
        {
            return;
        }

        Refresh();
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
    }

    public static void Close()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    public static void Refresh()
    {
        if (panel == null)
        {
            return;
        }

        Transform grid = panel.transform.Find("Grid");

        if (grid == null)
        {
            return;
        }

        Text hint = Child<Text>(panel.transform, "Hint");

        if (hint != null)
        {
            hint.text = "Открыто " + StoryProgress.Unlocked + " из " + StoryLevel.Count;
        }

        for (int i = 0; i < grid.childCount && i < StoryLevel.Count; i++)
        {
            Transform card = grid.GetChild(i);
            bool unlocked = i < StoryProgress.Unlocked;
            bool current = i == StoryProgress.Current;

            Image background = card.GetComponent<Image>();

            if (background != null)
            {
                if (!unlocked)
                {
                    background.color = CardLocked;
                }
                else if (current)
                {
                    background.color = CardCurrent;
                }
                else
                {
                    background.color = Color.Lerp(CardOpen, StoryTheme.At(i).Ground, 0.30f);
                }
            }

            Text status = Child<Text>(card, "Status");

            if (status != null)
            {
                status.text = !unlocked ? "Закрыто" : current ? "Выбрана" : "Выбрать";
                status.color = unlocked ? Gold : Muted;
            }
        }
    }

    private static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform found = parent.Find(name);
        return found != null ? found.GetComponent<T>() : null;
    }

    private static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            Debug.LogWarning("[Щелкунчик] Нет Canvas — экран выбора сказки не построить.");
            return;
        }

        panel = new GameObject(PanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Stretch(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = Backdrop;

        AddText(panel.transform, "Title", "Выбери сказку", 54, Gold,
            new Vector2(0f, 690f), new Vector2(980f, 84f), TextAnchor.MiddleCenter);

        AddText(panel.transform, "Hint", "", 28, Dim,
            new Vector2(0f, 630f), new Vector2(980f, 46f), TextAnchor.MiddleCenter);

        GameObject grid = new GameObject("Grid", typeof(RectTransform));
        grid.transform.SetParent(panel.transform, false);

        RectTransform gridRect = grid.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0f, 40f);
        gridRect.sizeDelta = new Vector2(
            StoryLevel.Count * CardWidth + (StoryLevel.Count - 1) * CardGap, CardHeight);

        for (int i = 0; i < StoryLevel.Count; i++)
        {
            BuildCard(grid.transform, i);
        }

        GameObject back = AddButton(panel.transform, "Back", "Назад", 34,
            new Vector2(0f, -660f), new Vector2(360f, 88f));

        back.GetComponent<Button>().onClick.AddListener(Close);

        Debug.Log("[Щелкунчик] Экран выбора собран | StorySelect v3");
    }

    private static void BuildCard(Transform parent, int index)
    {
        StoryLevel level = StoryLevel.At(index);
        bool unlocked = index < StoryProgress.Unlocked;

        float x = (index - (StoryLevel.Count - 1) * 0.5f) * (CardWidth + CardGap);

        GameObject card = new GameObject("Card" + index,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        card.transform.SetParent(parent, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(CardWidth, CardHeight);

        Image background = card.GetComponent<Image>();
        background.color = unlocked
            ? Color.Lerp(CardOpen, StoryTheme.At(index).Ground, 0.30f)
            : CardLocked;

        AddText(card.transform, "Name", level.Name, 34, unlocked ? Gold : Muted,
            new Vector2(0f, 118f), new Vector2(222f, 130f), TextAnchor.MiddleCenter);

        AddText(card.transform, "Phrase", "«" + level.Phrase + "»", 28,
            unlocked ? Color.white : Muted,
            new Vector2(0f, 10f), new Vector2(222f, 130f), TextAnchor.MiddleCenter);

        AddText(card.transform, "Status", unlocked ? "Выбрать" : "Закрыто", 28,
            unlocked ? Gold : Muted,
            new Vector2(0f, -140f), new Vector2(222f, 62f), TextAnchor.MiddleCenter);

        if (!unlocked)
        {
            return;
        }

        Button button = card.AddComponent<Button>();
        button.targetGraphic = background;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        button.colors = colors;

        int chosen = index;
        button.onClick.AddListener(delegate { Choose(chosen); });
    }

    private static void Choose(int index)
    {
        if (!StoryProgress.Select(index) || game == null)
        {
            return;
        }

        // Мир строится в GameManager.Awake, то есть один раз при загрузке сцены.
        game.ReloadAndStart();
    }

    private static GameObject AddButton(Transform parent, string name, string label,
        int fontSize, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.2f, 0.26f, 0.38f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        AddText(go.transform, "Label", label, fontSize, Gold, Vector2.zero, size,
            TextAnchor.MiddleCenter);

        return go;
    }

    private static Text AddText(Transform parent, string name, string value, int maxSize,
        Color color, Vector2 position, Vector2 size, TextAnchor alignment)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;

        // Подгонка под рамку: текст уменьшается, но за карточку не выходит.
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = maxSize;

        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
