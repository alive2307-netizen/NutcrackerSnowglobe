using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Оформление всех экранов в одной палитре: главное меню, «Об игре», пауза,
/// воскрешение, реклама и итог раунда.
///
/// Панели ищутся вместе с выключенными: в момент загрузки сцены ResultPanel,
/// RevivePanel и OptionsPanel неактивны, а GameObject.Find такие не находит —
/// из-за этого воскрешение и опции оставались в старом виде с овальными кнопками.
///
/// Новых кнопок в меню не создаётся: в сцене уже есть ShopButton, AboutButton
/// и CalibrateButton. Их только перекрашиваем, иначе магазин дублируется.
/// </summary>
public static class MenuOverhaul
{
    private static readonly Color Accent = new Color(1f, 0.78f, 0.30f);
    private static readonly Color Slate = new Color(0.20f, 0.26f, 0.36f);
    private static readonly Color Quiet = new Color(0.20f, 0.25f, 0.34f);
    private static readonly Color DeepTop = new Color(0.07f, 0.10f, 0.18f);
    private static readonly Color DeepBottom = new Color(0.13f, 0.16f, 0.26f);
    private static readonly Color Body = new Color(0.88f, 0.92f, 1f);
    private static readonly Color Heading = new Color(1f, 0.86f, 0.50f);
    private static readonly Color Card = new Color(0.09f, 0.12f, 0.20f, 0.99f);
    private static readonly Color Shade = new Color(0.03f, 0.05f, 0.09f, 0.94f);

    private static readonly string[] CardPanels =
    {
        "ResultPanel", "RevivePanel", "AdPanel", "OptionsPanel"
    };

    /// <summary>Панелям, которые открываются поверх игры, нужен плотный занавес.</summary>
    private static readonly string[] BlockerPanels =
    {
        "OptionsPanel", "RevivePanel", "ResultPanel", "AdPanel"
    };

    private static readonly string Description =
        "Мыши утащили слово из новогодней сказки, и оно рассыпалось на буквы "
        + "по всему шару. Собирай их, пока враг не растащил монеты, и составь фразу "
        + "целиком — тогда сказка начнётся заново.\n\n"
        + "УПРАВЛЕНИЕ\n"
        + "Джойстик слева — идти. Кнопка справа — бросок. Снежки и орехи сбивают мышей, "
        + "монеты пополняют кошелёк, буквы складываются во фразу вверху экрана.\n\n"
        + "ЧЕТЫРЕ СКАЗКИ\n"
        + "Двор Щелкунчика — ёлка, игрушки и снегопад.\n"
        + "Ледяное озеро — гладкий лёд, разгон и ледяные иглы.\n"
        + "Мышиный подвал — грибы, кроты и темнота.\n"
        + "Конфетное королевство — карамель, пряничный домик и гномы.\n\n"
        + "ПЕРВЫЕ СЕКУНДЫ\n"
        + "Двадцать секунд мыши сидят в норах: время осмотреться и собрать заряды. "
        + "Дальше они выходят на охоту и воруют монеты при касании.\n\n"
        + "МАГАЗИН\n"
        + "За монеты покупаются скины Щелкунчика: алый, лазурный, изумрудный и золотой.";

    private static Sprite gradient;
    private static bool booted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!booted)
        {
            booted = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        PaintInstant();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PaintInstant();
    }

    private static void PaintInstant()
    {
        GameObject panel = FindMenu();

        if (panel == null)
        {
            Apply();
            return;
        }

        CanvasGroup guard = panel.GetComponent<CanvasGroup>();

        if (guard == null)
        {
            guard = panel.AddComponent<CanvasGroup>();
        }

        guard.alpha = 0f;
        Apply();
        guard.alpha = 1f;
    }

    public static void Apply()
    {
        StyleScreens();
        AddBackdrops();

        GameObject panel = FindMenu();

        if (panel != null)
        {
            Paint(panel);
            AddTitle(panel.transform);
            StyleButtons(panel.transform);
        }

        StyleCalibration();
        StyleAbout();
    }

    // --------------------------------------------------------------- панели игры

    private static void StyleScreens()
    {
        foreach (string panelName in CardPanels)
        {
            GameObject panel = FindByName(panelName);

            if (panel == null)
            {
                continue;
            }

            Image image = panel.GetComponent<Image>();

            if (image == null)
            {
                image = panel.AddComponent<Image>();
            }

            image.sprite = UiSkin.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.4f;
            image.color = Card;

            StyleScreenContent(panel.transform);
        }
    }

    /// <summary>
    /// Кнопки панели: скруглённые прямоугольники, как в главном меню.
    /// Акцент получает одна главная кнопка — воскресить или посмотреть рекламу.
    /// </summary>
    private static void StyleScreenContent(Transform root)
    {
        foreach (Text caption in root.GetComponentsInChildren<Text>(true))
        {
            if (caption == null)
            {
                continue;
            }

            if (caption.fontSize >= 46)
            {
                caption.color = Heading;
                caption.fontStyle = FontStyle.Bold;
                continue;
            }

            caption.color = Body;
            caption.fontStyle = FontStyle.Normal;
        }

        bool highlighted = false;

        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button == null)
            {
                continue;
            }

            string label = ButtonLabel(button);

            bool primary = !highlighted
                && (label.Contains("воскрес") || label.Contains("реклам")
                    || label.Contains("заново") || label.Contains("ещё")
                    || label.Contains("продолж") || label.Contains("играть"));

            Image target = button.targetGraphic as Image;

            if (target == null)
            {
                target = button.GetComponent<Image>();
            }

            if (target != null)
            {
                // Прямоугольник со скруглёнными углами вместо овала.
                target.sprite = UiSkin.Rounded;
                target.type = Image.Type.Sliced;
                target.pixelsPerUnitMultiplier = 1f;
                target.preserveAspect = false;
                target.color = primary ? Accent : Slate;
            }

            foreach (Text text in button.GetComponentsInChildren<Text>(true))
            {
                if (text != null)
                {
                    text.color = primary ? new Color(0.12f, 0.09f, 0.04f) : Body;
                    text.fontStyle = FontStyle.Bold;
                }
            }

            if (primary)
            {
                highlighted = true;
            }
        }
    }

    /// <summary>Плотная заливка позади панелей, открытых поверх игры.</summary>
    private static void AddBackdrops()
    {
        foreach (string panelName in BlockerPanels)
        {
            GameObject panel = FindByName(panelName);

            if (panel == null)
            {
                continue;
            }

            PanelBlocker blocker = panel.GetComponent<PanelBlocker>();

            if (blocker == null)
            {
                blocker = panel.AddComponent<PanelBlocker>();
                blocker.blocker = PanelBlocker.CreateBackdrop(panel, Shade);
            }
            else if (blocker.blocker == null)
            {
                blocker.blocker = PanelBlocker.CreateBackdrop(panel, Shade);
            }

            // Занавес нужен всем, а заморозка — только меню: на экранах
            // поражения, воскрешения и итога движением распоряжается GameManager.
            blocker.pausePlayer = panelName == "OptionsPanel";

            if (blocker.blocker != null)
            {
                Image shade = blocker.blocker.GetComponent<Image>();

                if (shade != null)
                {
                    shade.color = Shade;
                    shade.raycastTarget = true;
                }
            }
        }
    }

    private static string ButtonLabel(Button button)
    {
        string caption = "";

        foreach (Text text in button.GetComponentsInChildren<Text>(true))
        {
            if (text != null && text.text != null)
            {
                caption += " " + text.text.ToLowerInvariant();
            }
        }

        return caption;
    }

    // ------------------------------------------------------------------- меню

    /// <summary>Ищет объект по имени, включая выключенные: панели раунда скрыты.</summary>
    private static GameObject FindByName(string name)
    {
        GameObject direct = GameObject.Find(name);

        if (direct != null)
        {
            return direct;
        }

        foreach (Transform found in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (found != null && found.name == name)
            {
                return found.gameObject;
            }
        }

        return null;
    }

    private static GameObject FindMenu()
    {
        GameObject found = FindByName("MenuPanel");

        if (found != null)
        {
            return found;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            return null;
        }

        foreach (Transform child in canvas.transform)
        {
            if (child.name.Contains("Menu"))
            {
                return child.gameObject;
            }
        }

        return null;
    }

    private static void Paint(GameObject panel)
    {
        Image image = panel.GetComponent<Image>();

        if (image == null)
        {
            return;
        }

        image.sprite = GradientSprite();
        image.type = Image.Type.Simple;
        image.color = Color.white;
    }

    private static void AddTitle(Transform panel)
    {
        if (panel.Find("MenuTitle") != null)
        {
            return;
        }

        GameObject go = new GameObject("MenuTitle",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));

        go.transform.SetParent(panel, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -84f);
        rect.sizeDelta = new Vector2(900f, 130f);

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "ЩЕЛКУНЧИК";
        text.fontSize = 84;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.90f, 0.62f);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        Shadow shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        shadow.effectDistance = new Vector2(0f, -6f);
    }

    private static void StyleButtons(Transform root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button == null || IsService(button.name))
            {
                continue;
            }

            Image target = button.targetGraphic as Image;

            if (target == null)
            {
                target = button.GetComponent<Image>();
            }

            if (target != null)
            {
                target.sprite = UiSkin.Rounded;
                target.type = Image.Type.Sliced;
                target.pixelsPerUnitMultiplier = 1f;
                target.preserveAspect = false;
                target.color = IsPlay(button.name) ? Accent : Slate;
            }

            foreach (Text text in button.GetComponentsInChildren<Text>(true))
            {
                if (text == null)
                {
                    continue;
                }

                text.color = IsPlay(button.name) ? new Color(0.12f, 0.09f, 0.04f) : Body;
                text.fontStyle = FontStyle.Bold;
            }
        }
    }

    private static bool IsPlay(string name)
    {
        return name.ToLowerInvariant().Contains("play");
    }

    private static bool IsService(string name)
    {
        string lower = name.ToLowerInvariant();
        return lower.Contains("calibr") || lower.Contains("back") || lower.Contains("close");
    }

    private static void StyleCalibration()
    {
        Button calibration = FindButton("CalibrateButton");

        if (calibration == null)
        {
            foreach (Button candidate in Object.FindObjectsByType<Button>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate != null && candidate.name.ToLowerInvariant().Contains("calibr"))
                {
                    calibration = candidate;
                    break;
                }
            }
        }

        if (calibration == null)
        {
            return;
        }

        RectTransform rect = calibration.GetComponent<RectTransform>();

        if (rect != null)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(250f, 64f);
            rect.anchoredPosition = new Vector2(-26f, 26f);
        }

        Image target = calibration.targetGraphic as Image;

        if (target == null)
        {
            target = calibration.GetComponent<Image>();
        }

        if (target != null)
        {
            target.sprite = UiSkin.Rounded;
            target.type = Image.Type.Sliced;
            target.pixelsPerUnitMultiplier = 1f;
            target.color = new Color(Quiet.r, Quiet.g, Quiet.b, 0.78f);
        }

        foreach (Text text in calibration.GetComponentsInChildren<Text>(true))
        {
            if (text == null)
            {
                continue;
            }

            text.fontSize = 24;
            text.fontStyle = FontStyle.Normal;
            text.color = new Color(0.72f, 0.78f, 0.88f);
        }
    }

    private static void StyleAbout()
    {
        GameObject about = FindByName("AboutPanel");

        if (about == null)
        {
            return;
        }

        Image image = about.GetComponent<Image>();

        if (image != null)
        {
            image.sprite = UiSkin.Rounded;
            image.type = Image.Type.Sliced;
            image.color = Card;
        }

        bool replaced = false;

        foreach (Text text in about.GetComponentsInChildren<Text>(true))
        {
            if (text == null || text.text == null)
            {
                continue;
            }

            string lower = text.text.ToLowerInvariant();

            if (!replaced && text.text.Length > 120)
            {
                text.text = Description;
                text.fontSize = 28;
                text.lineSpacing = 1.15f;
                text.alignment = TextAnchor.UpperLeft;
                text.color = Body;
                replaced = true;
                continue;
            }

            if (lower.Contains("об игре"))
            {
                text.text = "ОБ ИГРЕ";
                text.fontSize = 50;
                text.fontStyle = FontStyle.Bold;
                text.color = Heading;
            }
        }

        Button back = FindButton("AboutBackButton");

        if (back == null)
        {
            return;
        }

        Image target = back.targetGraphic as Image;

        if (target == null)
        {
            target = back.GetComponent<Image>();
        }

        if (target != null)
        {
            target.sprite = UiSkin.Rounded;
            target.type = Image.Type.Sliced;
            target.color = Quiet;
        }

        foreach (Text caption in back.GetComponentsInChildren<Text>(true))
        {
            if (caption != null)
            {
                caption.color = Body;
                caption.fontStyle = FontStyle.Bold;
            }
        }
    }

    private static Button FindButton(string name)
    {
        foreach (Button button in Object.FindObjectsByType<Button>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button != null && button.name == name)
            {
                return button;
            }
        }

        return null;
    }

    private static Sprite GradientSprite()
    {
        if (gradient != null)
        {
            return gradient;
        }

        const int Height = 256;

        Texture2D texture = new Texture2D(1, Height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.DontSave;

        for (int y = 0; y < Height; y++)
        {
            texture.SetPixel(0, y, Color.Lerp(DeepBottom, DeepTop, (float)y / (Height - 1)));
        }

        texture.Apply();

        gradient = Sprite.Create(texture, new Rect(0f, 0f, 1f, Height),
            new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);

        return gradient;
    }
}
