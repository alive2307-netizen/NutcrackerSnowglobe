using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Магазин скинов: карусель.
///
/// В центре нарисованный Щелкунчик в выбранном цвете, по бокам стрелки, ниже
/// название, цена и кнопка покупки или надевания. Скины листаются по кругу.
/// Открывается кнопкой «Магазин» в главном меню через ShopMenu.
/// </summary>
public class SkinShop : MonoBehaviour
{
    private static SkinShop instance;

    private CanvasGroup group;
    private SkinPreview preview;
    private Text walletLabel;
    private Text nameLabel;
    private Text priceLabel;
    private Text actionLabel;
    private Button actionButton;

    private int index;

    private static readonly Color Backdrop = new Color(0.04f, 0.06f, 0.10f, 0.94f);
    private static readonly Color Card = new Color(0.10f, 0.13f, 0.20f, 1f);
    private static readonly Color Stage = new Color(0.06f, 0.09f, 0.15f, 1f);
    private static readonly Color Accent = new Color(1f, 0.78f, 0.30f);
    private static readonly Color Slate = new Color(0.20f, 0.26f, 0.36f);
    private static readonly Color Body = new Color(0.90f, 0.93f, 1f);
    private static readonly Color Gold = new Color(1f, 0.92f, 0.70f);

    public static void Open()
    {
        SkinShop shop = Ensure();

        if (shop == null)
        {
            return;
        }

        shop.index = NutcrackerSkins.Equipped;
        shop.Refresh();

        shop.group.alpha = 1f;
        shop.group.gameObject.SetActive(true);
    }

    public static void Close()
    {
        if (instance != null && instance.group != null)
        {
            instance.group.gameObject.SetActive(false);
        }
    }

    private static SkinShop Ensure()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject host = new GameObject("SkinShop");
        instance = host.AddComponent<SkinShop>();
        instance.Build();

        return instance;
    }

    private void Build()
    {
        GameObject canvasObject = new GameObject("ShopCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.AddComponent<CanvasGroup>();

        GameObject backdrop = Panel(canvasObject.transform, "Backdrop",
            new Vector2(2400f, 2400f), Vector2.zero, Backdrop);

        GameObject window = Panel(backdrop.transform, "Window",
            new Vector2(900f, 780f), Vector2.zero, Card);

        Label(window.transform, "МАГАЗИН СКИНОВ", 50, Accent,
            new Vector2(0f, 322f), new Vector2(860f, 64f));

        walletLabel = Label(window.transform, "", 30, Gold,
            new Vector2(0f, 268f), new Vector2(860f, 44f));

        GameObject stage = Panel(window.transform, "Stage",
            new Vector2(320f, 400f), new Vector2(0f, 40f), Stage);

        preview = SkinPreview.Create(stage.transform, new Vector2(320f, 400f));

        Button leftArrow = Arrow(window.transform, "LeftArrow", -378f, "‹");
        Button rightArrow = Arrow(window.transform, "RightArrow", 378f, "›");

        leftArrow.onClick.AddListener(() => Step(-1));
        rightArrow.onClick.AddListener(() => Step(1));

        nameLabel = Label(window.transform, "", 44, Body,
            new Vector2(0f, -172f), new Vector2(800f, 56f));

        priceLabel = Label(window.transform, "", 30, Gold,
            new Vector2(0f, -216f), new Vector2(800f, 44f));

        actionButton = Action(window.transform, "ActionButton",
            new Vector2(0f, -278f), new Vector2(420f, 88f), Accent);

        actionLabel = actionButton.GetComponentInChildren<Text>();
        actionButton.onClick.AddListener(Choose);

        Button back = Action(window.transform, "BackButton",
            new Vector2(0f, -352f), new Vector2(420f, 72f), Slate);

        Text backLabel = back.GetComponentInChildren<Text>();

        if (backLabel != null)
        {
            backLabel.text = "В ГЛАВНОЕ МЕНЮ";
            backLabel.color = Body;
        }

        back.onClick.AddListener(Close);

        canvasObject.SetActive(false);
    }

    private void Step(int direction)
    {
        index += direction;

        if (index < 0)
        {
            index = NutcrackerSkins.Count - 1;
        }
        else if (index >= NutcrackerSkins.Count)
        {
            index = 0;
        }

        Refresh();
    }

    private void Choose()
    {
        if (!NutcrackerSkins.IsOwned(index))
        {
            if (!NutcrackerSkins.Buy(index))
            {
                priceLabel.text = "Не хватает монет";
                priceLabel.color = new Color(1f, 0.45f, 0.35f);
                return;
            }

            NutcrackerSkins.Equip(index);
        }
        else
        {
            NutcrackerSkins.Equip(index);
        }

        Refresh();
    }

    private void Refresh()
    {
        if (preview != null)
        {
            preview.SetSkin(NutcrackerSkins.Tint(index));
        }

        if (walletLabel != null)
        {
            walletLabel.text = "Кошелёк: " + CoinWallet.Coins;
        }

        nameLabel.text = NutcrackerSkins.Name(index);

        bool owned = NutcrackerSkins.IsOwned(index);
        bool equipped = NutcrackerSkins.Equipped == index;

        if (equipped)
        {
            priceLabel.text = "Этот скин надет";
            priceLabel.color = new Color(0.50f, 1f, 0.60f);
            actionLabel.text = "ВЫБРАНО";
            actionButton.interactable = false;
        }
        else if (owned)
        {
            priceLabel.text = "Уже куплен";
            priceLabel.color = new Color(0.72f, 0.80f, 0.92f);
            actionLabel.text = "НАДЕТЬ";
            actionButton.interactable = true;
        }
        else
        {
            priceLabel.text = NutcrackerSkins.Price(index) + " монет";
            priceLabel.color = Gold;
            actionLabel.text = "КУПИТЬ";
            actionButton.interactable = CoinWallet.Coins >= NutcrackerSkins.Price(index);
        }
    }

    private static GameObject Panel(Transform parent, string name, Vector2 size,
        Vector2 position, Color color)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = UiSkin.Rounded;
        image.type = Image.Type.Sliced;
        image.color = color;

        return go;
    }

    private static Text Label(Transform parent, string value, int size, Color color,
        Vector2 position, Vector2 box)
    {
        GameObject go = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;

        return text;
    }

    private static Button Arrow(Transform parent, string name, float x, string glyph)
    {
        GameObject go = Panel(parent, name, new Vector2(96f, 96f), new Vector2(x, 40f),
            new Color(0.18f, 0.23f, 0.32f, 1f));

        go.GetComponent<Image>().sprite = UiSkin.Circle;

        Label(go.transform, glyph, 72, Accent, Vector2.zero, new Vector2(96f, 96f));

        Button button = go.AddComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = go.GetComponent<Image>();

        return button;
    }

    private static Button Action(Transform parent, string name, Vector2 position,
        Vector2 size, Color color)
    {
        GameObject go = Panel(parent, name, size, position, color);

        Label(go.transform, "КУПИТЬ", 34, new Color(0.10f, 0.08f, 0.04f),
            Vector2.zero, size);

        Button button = go.AddComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = go.GetComponent<Image>();

        return button;
    }
}
