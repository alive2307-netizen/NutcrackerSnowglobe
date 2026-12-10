using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Экран выбора сказки, как выбор локации в раннерах: игрок жмёт Play и попадает
/// на карточки. Строится в коде, сцену не трогает. Закрытые сказки видны, но
/// не открываются — так понятно, что впереди ещё три.
/// </summary>
public static class StorySelect
{
    private const string PanelName = "StorySelectPanel";
    private const float CardWidth = 400f;
    private const float CardHeight = 430f;
    private const float CardGap = 40f;

    private static readonly Color Backdrop = new Color(0.04f, 0.06f, 0.11f, 0.98f);
    private static readonly Color CardOpen = new Color(0.16f, 0.23f, 0.35f, 1f);
    private static readonly Color CardCurrent = new Color(0.24f, 0.34f, 0.52f, 1f);
    private static readonly Color CardLocked = new Color(0.11f, 0.12f, 0.15f, 1f);
    private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    private static readonly Color Dim = new Color(0.72f, 0.76f, 0.84f);
    private static readonly Color Locked = new Color(0.45f, 0.47f, 0.52f);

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

            Text name = card.Find("Name") != null ? card.Find("Name").GetComponent<Text>() : null;
            Text status = card.Find("Status") != null ? card.Find("Status").GetComponent<Text>() : null;

            if (name != null)
            {
                name.color = unlocked ? Gold : Locked;
            }

            if (status != null)
            {
                status.text = !unlocked ? "Закрыто" : current ? "Выбрана" : "Выбрать";
                status.color = unlocked ? Gold : Locked;
            }
        }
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

        AddText(panel.transform, "Title", "Выбери сказку", 64, Gold,
            new Vector2(0f, 340f), new Vector2(1200f, 90f));

        AddText(panel.transform, "Hint", "Открыто " + StoryProgress.Unlocked + " из " + StoryLevel.Count, 32, Dim,
            new Vector2(0f, 275f), new Vector2(900f, 50f));

        GameObject grid = new GameObject("Grid", typeof(RectTransform));
        grid.transform.SetParent(panel.transform, false);

        RectTransform gridRect = grid.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0f, 20f);
        gridRect.sizeDelta = new Vector2(StoryLevel.Count * CardWidth + (StoryLevel.Count - 1) * CardGap, CardHeight);

        for (int i = 0; i < StoryLevel.Count; i++)
        {
            BuildCard(grid.transform, i);
        }

        GameObject back = AddButton(panel.transform, "Back", "Назад", 36, new Vector2(0f, -330f), new Vector2(300f, 80f));
        back.GetComponent<Button>().onClick.AddListener(Close);
    }

    private static void BuildCard(Transform parent, int index)
    {
        StoryLevel level = StoryLevel.At(index);
        bool unlocked = index < StoryProgress.Unlocked;

        float offset = index - (StoryLevel.Count - 1) * 0.5f;
        Vector2 position = new Vector2(offset * (CardWidth + CardGap), 0f);

        GameObject card = new GameObject("Card" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(parent, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(CardWidth, CardHeight);

        Image background = card.GetComponent<Image>();
        background.color = unlocked ? CardOpen : CardLocked;

        AddText(card.transform, "Name", level.Name, 40, unlocked ? Gold : Locked,
            new Vector2(0f, 140f), new Vector2(CardWidth - 40f, 110f));

        AddText(card.transform, "Phrase", "«" + level.Phrase + "»", 30, unlocked ? Color.white : Locked,
            new Vector2(0f, 45f), new Vector2(CardWidth - 40f, 70f));

        AddText(card.transform, "Stats",
            "Мышь " + level.ChaseSpeed.ToString("0") + " · кража "
            + level.StealAmount.ToString("0") + " · ёлка " + level.MaxHealth.ToString("0"),
            26, unlocked ? Dim : Locked, new Vector2(0f, -25f), new Vector2(CardWidth - 40f, 60f));

        Text status = AddText(card.transform, "Status", unlocked ? "Выбрать" : "Закрыто",
            32, unlocked ? Gold : Locked, new Vector2(0f, -140f), new Vector2(CardWidth - 40f, 60f));

        if (!unlocked)
        {
            return;
        }

        Button button = card.AddComponent<Button>();
        button.targetGraphic = background;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;

        int chosen = index;
        button.onClick.AddListener(delegate { Choose(chosen); });
        status.raycastTarget = false;
    }

    private static void Choose(int index)
    {
        if (!StoryProgress.Select(index) || game == null)
        {
            return;
        }

        StoryBanner.Show();
        Close();
        game.StartRound();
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

        Text text = AddText(go.transform, "Label", label, fontSize, Gold, Vector2.zero, size);
        text.raycastTarget = false;

        return go;
    }

    private static Text AddText(Transform parent, string name, string value, int fontSize, Color color,
        Vector2 position, Vector2 size)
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
        text.alignment = TextAnchor.MiddleCenter;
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
