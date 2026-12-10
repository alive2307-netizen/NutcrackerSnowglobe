using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Скруглённые панели меню. Спрайт рисуется кодом в 128 точек по формуле
/// расстояния до края, поэтому углы гладкие при любом размере панели.
///
/// Здесь СОЗНАТЕЛЬНО не создаются новые объекты: ни тени, ни рамки. В прошлой
/// версии плашка рамки копировала якоря панели и растягивалась на её размер,
/// а спрайт был сплошной заливкой — золото просвечивало через полупрозрачные
/// панели и закрывало экран. Поэтому меняется только спрайт и тип заливки
/// у уже существующих плашек.
///
/// Оформляются элементы с известными именами. Всё остальное — значки, шкалы,
/// полоски зарядов, полноэкранные фоны — остаётся нетронутым.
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

    private static Sprite rounded;

    public static void Apply()
    {
        EnsureSprite();

        // Плашки от предыдущей версии: убираем, иначе золото останется висеть,
        // пока сцена не перезагрузится.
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
        if (image == null)
        {
            return;
        }

        if (!LooksLikePanel(image.gameObject.name))
        {
            return;
        }

        RectTransform rect = image.rectTransform;

        if (rect == null)
        {
            return;
        }

        // Полноэкранные заливки не трогаем ни при каких условиях.
        if (rect.rect.width >= Screen.width * 0.98f && rect.rect.height >= Screen.height * 0.98f)
        {
            return;
        }

        image.sprite = rounded;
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

    private static void EnsureSprite()
    {
        if (rounded != null)
        {
            return;
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.DontSave;

        Color32[] pixels = new Color32[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float distance = RoundedDistance(x, y, TextureSize, CornerRadius);
                float alpha = Mathf.Clamp01(-distance / SoftEdge);
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        rounded = Sprite.Create(texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect,
            new Vector4(CornerRadius, CornerRadius, CornerRadius, CornerRadius));
    }

    /// <summary>
    /// Расстояние до края скруглённого прямоугольника: внутри отрицательное,
    /// снаружи положительное, ноль — ровно на границе.
    /// </summary>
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
