using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Скруглённые панели меню и значки счётчика.
///
/// Меняются только спрайты у уже существующих плашек — новых объектов здесь не
/// создаётся. Спрайты рисуются кодом: скруглённый прямоугольник и круг со
/// сглаженным краем.
/// </summary>
public static class UiSkin
{
    private const int TextureSize = 128;
    private const int CornerRadius = 28;
    private const float SoftEdge = 1.4f;

    private static readonly string[] PanelNames =
    {
        "MenuPanel", "OptionsPanel", "HudPanel", "ResultPanel", "RevivePanel",
        "AdPanel", "StorySelectPanel", "Panel", "Back", "Play", "Options",
        "Restart", "Menu", "ReviveCoin", "ReviveAd", "GiveUp"
    };

    private static Sprite roundedSprite;
    private static Sprite circleSprite;

    public static Sprite Rounded
    {
        get
        {
            Ensure();

            return roundedSprite;
        }
    }

    public static Sprite Circle
    {
        get
        {
            Ensure();

            return circleSprite;
        }
    }

    public static void Apply()
    {
        Ensure();
        RemoveOldPlates();

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas canvas in canvases)
        {
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                continue;
            }

            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                Style(image);
            }
        }
    }

    private static void RemoveOldPlates()
    {
        List<GameObject> stale = new List<GameObject>();

        foreach (Transform item in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item == null)
            {
                continue;
            }

            if (item.name == "UiShadow" || item.name == "UiFrame" || item.name == "UiPlate")
            {
                stale.Add(item.gameObject);
            }
        }

        foreach (GameObject go in stale)
        {
            Object.Destroy(go);
        }
    }

    private static void Style(Image image)
    {
        if (image == null || !LooksLikePanel(image.gameObject.name))
        {
            return;
        }

        RectTransform rect = image.rectTransform;

        if (rect == null)
        {
            return;
        }

        if (rect.rect.width >= Screen.width * 0.98f && rect.rect.height >= Screen.height * 0.98f)
        {
            return;
        }

        image.sprite = Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
    }

    private static bool LooksLikePanel(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        if (name.StartsWith("Card", System.StringComparison.Ordinal))
        {
            return true;
        }

        if (name.IndexOf("Panel", System.StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        foreach (string candidate in PanelNames)
        {
            if (name == candidate)
            {
                return true;
            }
        }

        return false;
    }

    private static void Ensure()
    {
        if (roundedSprite != null && circleSprite != null)
        {
            return;
        }

        roundedSprite = Build(TextureSize, CornerRadius, true);
        circleSprite = Build(TextureSize, TextureSize / 2, false);
    }

    private static Sprite Build(int size, int radius, bool sliced)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.DontSave;

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = RoundedDistance(x, y, size, radius);
                float alpha = Mathf.Clamp01(-distance / SoftEdge);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect,
            sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero);
    }

    private static float RoundedDistance(float x, float y, int size, int radius)
    {
        float half = size * 0.5f;
        float inner = half - radius;

        float qx = Mathf.Abs(x - half + 0.5f) - inner;
        float qy = Mathf.Abs(y - half + 0.5f) - inner;

        float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f)
                                   + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));

        float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);

        return outside + inside - radius;
    }
}
