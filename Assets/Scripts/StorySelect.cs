using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Экран выбора сказки, как выбор локации в раннерах: игрок жмёт Play и видит
/// карточки. Строится в коде на канвасе, сцену не трогает.
///
/// Канвас в проекте портретный — 1080x1920, поэтому карточки идут столбцом,
/// а не в ряд: четыре по 400 в ширину дали бы 1720 при доступных 1080.
/// </summary>
public static class StorySelect
{
    private const string PanelName = "StorySelectPanel";

    private const float CardWidth = 900f;
    private const float CardHeight = 250f;
    private const float CardGap = 30f;
    private const float TopCardY = 500f;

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

    /// <summary>Перекрашивает карточки под текущий прогресс.</summary>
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

        Text hint = panel.transform.Find("Hint") != null
            ? panel.transform.Find("Hint").GetComponent<Text>()
            : null;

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
                background.color = !unlocked ? CardLocked : current ? CardCurrent : CardOpen;
            }

            Text status = Child<Text>(card, "Status");

            if (status != null)
            {
                status.text = !unlocked
                    ? "Закрыто"
                    : current ? "Выбрана" : "Выбрать";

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

        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            Debug.LogWarning("[Щелкунчик] В сцене нет EventSystem — кнопки не нажмутся.");
        }

        panel = new GameObject(PanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Stretch(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = Backdrop;

        AddText(panel.transform, "Title", "Выбери сказку", 56, Gold,
            new Vector2(0f, 820f), new Vector2(980f, 80f), TextAnchor.MiddleCenter);

        AddText(panel.transform, "Hint", "", 30, Dim,
            new Vector2(0f, 755f), new Vector2(980f, 50f), TextAnchor.MiddleCenter);

        GameObject grid = new GameObject("Grid", typeof(RectTransform));
        grid.transform.SetParent(panel.transform, false);

        RectTransform gridRect = grid.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = Vector2.zero;
        gridRect.sizeDelta = new Vector2(CardWidth, StoryLevel.Count * CardHeight + (StoryLevel.Count - 1) * CardGap);

        for (int i = 0; i < StoryLevel.Count; i++)
        {
            BuildCard(grid.transform, i);
        }

        GameObject back = AddButton(panel.transform, "Back", "Назад", 34,
            new Vector2(0f, -700f), new Vector2(360f, 84f));

        back.GetComponent<Button>().onClick.AddListener(Close);
    }

    private static void BuildCard(Transform parent, int index)
    {
        StoryLevel level = StoryLevel.At(index);
        bool unlocked = index < StoryProgress.Unlocked;
        float y = TopCardY - index * (CardHeight + CardGap);

        GameObject card = new GameObject("Card" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(parent, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(CardWidth, CardHeight);

        Image background = card.GetComponent<Image>();
        Color tint = StoryTheme.At(index).Ground;
        background.color = unlocked ? Color.Lerp(CardOpen, tint, 0.30f) : CardLocked;

        AddText(card.transform, "Name", level.Name, 40, unlocked ? Gold : Muted,
            new Vector2(-160f, 55f), new Vector2(560f, 70f), TextAnchor.MiddleLeft);

        AddText(card.transform, "Phrase", "«" + level.Phrase + "»", 28, unlocked ? Color.white : Muted,
            new Vector2(-160f, -20f), new Vector2(560f, 60f), TextAnchor.MiddleLeft);

        StoryTheme theme = StoryTheme.At(index);

        AddText(card.transform, "Stats",
            theme.Holiday
                ? "Праздничный режим · ёлка, игрушки, гирлянды"
                : "Монеты вместо игрушек · " + theme.CentralName.ToLower(),
            24, unlocked ? Dim : Muted, new Vector2(-160f, -82f), new Vector2(620f, 50f), TextAnchor.MiddleLeft);

        AddText(card.transform, "Status", unlocked ? "Выбрать" : "Закрыто",
            30, unlocked ? Gold : Muted, new Vector2(300f, 0f), new Vector2(260f, 70f), TextAnchor.MiddleCenter);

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
        // Без перезагрузки остался бы реквизит прошлой сказки. Флаг внутри
        // ReloadAndStart запускает раунд сразу, иначе игрок снова попадал в меню.
        game.ReloadAndStart();
    }

    private static GameObject AddButton(Transform parent, string name, string label, int fontSize,
        Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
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

        AddText(go.transform, "Label", label, fontSize, Gold, Vector2.zero, size, TextAnchor.MiddleCenter);

        return go;
    }

    private static Text AddText(Transform parent, string name, string value, int fontSize, Color color,
        Vector2 position, Vector2 size, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.text = value;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;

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
