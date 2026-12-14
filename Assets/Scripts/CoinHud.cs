using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Счётчик собранного за раунд в левом верхнем углу.
///
/// Без рамки: только значок, число и множитель. Плашка убрана, потому что она
/// налезала на фразу, которую собирает игрок, и вообще перекрывала обзор.
///
/// Что считать — зависит от сказки: в праздничном дворе собирают игрушки, в
/// остальных монеты.
/// </summary>
public class CoinHud : MonoBehaviour
{
    private const float Width = 200f;
    private const float Height = 70f;

    private static CoinHud instance;

    private int collected;
    private float flashUntil;
    private Text countLabel;
    private Text multiplierLabel;
    private CanvasGroup group;

    private bool holiday;
    private bool tracked;
    private ToyPickup[] toys;
    private int toysAtStart;

    private static readonly Color Gold = new Color(1f, 0.84f, 0.34f);
    private static readonly Color Alarm = new Color(1f, 0.42f, 0.32f);

    public static int Collected => instance != null ? instance.collected : 0;

    public static void Add(int amount)
    {
        CoinHud hud = Ensure();

        if (hud == null)
        {
            return;
        }

        hud.collected = Mathf.Max(0, hud.collected + amount);
        hud.flashUntil = Time.unscaledTime + 0.25f;
        hud.Refresh();
    }

    public static void Steal(int amount)
    {
        CoinHud hud = Ensure();

        if (hud == null)
        {
            return;
        }

        hud.collected = Mathf.Max(0, hud.collected - amount);
        hud.flashUntil = Time.unscaledTime + 0.45f;
        hud.Refresh();
    }

    public static void ResetCount()
    {
        CoinHud hud = Ensure();

        if (hud != null)
        {
            hud.collected = 0;
            hud.Refresh();
        }
    }

    private static CoinHud Ensure()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject go = new GameObject("CoinHud");
        instance = go.AddComponent<CoinHud>();
        instance.Build();
        return instance;
    }

    private void Build()
    {
        holiday = StoryTheme.At(StoryProgress.Current).Holiday;

        GameObject canvasObject = new GameObject("CoinHudCanvas",
            typeof(Canvas), typeof(CanvasScaler));

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // Контейнер без фона: только раскладка в строку.
        GameObject rowObject = new GameObject("Row",
            typeof(RectTransform), typeof(HorizontalLayoutGroup));

        rowObject.transform.SetParent(canvasObject.transform, false);

        RectTransform row = rowObject.GetComponent<RectTransform>();
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(0f, 1f);
        row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(30f, -26f);
        row.sizeDelta = new Vector2(Width, Height);

        HorizontalLayoutGroup layout = rowObject.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = 8f;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        Badge(row.transform);
        countLabel = Label(row.transform, "0", 42, Gold);
        multiplierLabel = Label(row.transform, "x1", 24, new Color(1f, 0.92f, 0.68f));

        Refresh();
    }

    /// <summary>Значок: золотой кружок у монеты, красный скруглённый у игрушки.</summary>
    private void Badge(Transform parent)
    {
        GameObject go = new GameObject("Badge",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(34f, 34f);

        Image image = go.GetComponent<Image>();
        image.sprite = holiday ? UiSkin.Rounded : UiSkin.Circle;
        image.color = holiday ? new Color(0.88f, 0.22f, 0.30f) : Gold;
        image.raycastTarget = false;

        if (holiday)
        {
            image.type = Image.Type.Sliced;
        }
    }

    private Text Label(Transform parent, string value, int size, Color color)
    {
        GameObject go = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        go.transform.SetParent(parent, false);

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(size > 30 ? 62f : 48f, Height);

        return text;
    }

    /// <summary>Множитель растёт ступенями: x1 до десяти, дальше x2 и так до x5.</summary>
    private static int Multiplier(int count)
    {
        return Mathf.Clamp(1 + count / 10, 1, 5);
    }

    private void Refresh()
    {
        if (countLabel != null)
        {
            countLabel.text = collected.ToString();
        }

        if (multiplierLabel != null)
        {
            multiplierLabel.text = "x" + Multiplier(collected);
        }
    }

    /// <summary>
    /// В праздничном дворе собирают игрушки, и они не зовут CoinHud.Add: считаем
    /// по исчезнувшим объектам.
    /// </summary>
    private void TrackToys()
    {
        if (tracked || !holiday)
        {
            return;
        }

        tracked = true;
        toys = Object.FindObjectsByType<ToyPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        toysAtStart = 0;

        foreach (ToyPickup toy in toys)
        {
            if (toy != null && toy.gameObject.activeSelf)
            {
                toysAtStart++;
            }
        }
    }

    private void PollToys()
    {
        if (!holiday || toys == null)
        {
            return;
        }

        int alive = 0;

        foreach (ToyPickup toy in toys)
        {
            if (toy != null && toy.gameObject.activeSelf)
            {
                alive++;
            }
        }

        int taken = toysAtStart - alive;

        if (taken > 0 && taken != collected)
        {
            collected = taken;
            Refresh();
        }
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || group == null)
        {
            return;
        }

        GameState state = manager.State;
        bool visible = state == GameState.Running
            || state == GameState.Countdown
            || state == GameState.Defeat;

        group.alpha = visible ? 1f : 0f;

        if (!visible)
        {
            return;
        }

        TrackToys();
        PollToys();

        if (countLabel != null)
        {
            countLabel.color = Time.unscaledTime < flashUntil ? Alarm : Gold;
        }
    }
}
