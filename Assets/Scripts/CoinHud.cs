using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Счётчик собранных за раунд монет в правом верхнем углу. Строит свой Canvas,
/// поэтому от разметки сцены не зависит. При сборе значение подпрыгивает и
/// вспыхивает золотым, при краже мышью — краснеет.
/// </summary>
public class CoinHud : MonoBehaviour
{
    private static CoinHud instance;

    private Text label;
    private RectTransform pill;
    private Image background;
    private int collected;
    private float pulseUntil;
    private float flashUntil;
    private bool visible;
    private GameState previousState;

    private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    private static readonly Color Alarm = new Color(1f, 0.45f, 0.35f);

    public static void Add(int amount)
    {
        CoinHud hud = Ensure();

        if (hud == null)
        {
            return;
        }

        hud.collected = Mathf.Max(0, hud.collected + amount);
        hud.pulseUntil = Time.unscaledTime + 0.28f;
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
        hud.flashUntil = Time.unscaledTime + 0.5f;
        hud.Refresh();

        Debug.Log("[Щелкунчик] Мышь утащила монету. Осталось: " + hud.collected);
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
        GameObject canvasObject = new GameObject("CoinHudCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject pillObject = new GameObject("Pill",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        pillObject.transform.SetParent(canvasObject.transform, false);

        pill = pillObject.GetComponent<RectTransform>();
        pill.anchorMin = new Vector2(1f, 1f);
        pill.anchorMax = new Vector2(1f, 1f);
        pill.pivot = new Vector2(1f, 1f);
        pill.anchoredPosition = new Vector2(-24f, -24f);
        pill.sizeDelta = new Vector2(320f, 96f);

        background = pillObject.GetComponent<Image>();
        background.color = new Color(0.06f, 0.09f, 0.15f, 0.72f);

        GameObject textObject = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        textObject.transform.SetParent(pillObject.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        label = textObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 40;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Gold;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;

        Refresh();
        SetVisible(false);
    }

    private void Refresh()
    {
        if (label != null)
        {
            label.text = "Монеты: " + collected;
        }
    }

    private void SetVisible(bool value)
    {
        visible = value;

        if (pill != null)
        {
            pill.gameObject.SetActive(value);
        }
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null)
        {
            SetVisible(false);
            return;
        }

        GameState state = manager.State;

        // Новый раунд начинается с отсчёта: счётчик обнуляется на переходе.
        if (state == GameState.Countdown && previousState != GameState.Countdown)
        {
            collected = 0;
            Refresh();
        }

        previousState = state;

        SetVisible(state == GameState.Running || state == GameState.Countdown || state == GameState.Defeat);

        if (!visible || pill == null)
        {
            return;
        }

        float scale = 1f;

        if (Time.unscaledTime < pulseUntil)
        {
            scale = 1.12f;
        }

        if (background != null)
        {
            background.color = Time.unscaledTime < flashUntil
                ? new Color(0.45f, 0.10f, 0.10f, 0.85f)
                : new Color(0.06f, 0.09f, 0.15f, 0.72f);
        }

        if (label != null)
        {
            label.color = Time.unscaledTime < flashUntil ? Alarm : Gold;
        }

        pill.localScale = Vector3.one * scale;
    }
}
