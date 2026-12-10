using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Подпись сказки: «Сказка 2 из 4 — Ледяное озеро». Строится в коде на канвасе,
/// поэтому сцену править не нужно. Без неё уровни неразличимы на глаз: числа
/// сложности не видны, а фраза меняется только в строке букв.
/// </summary>
public static class StoryBanner
{
    private const string BannerName = "StoryBanner";

    public static void Show()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            return;
        }

        Text text = FindExisting(canvas);

        if (text == null)
        {
            GameObject go = new GameObject(BannerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(canvas.transform, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -20f);
            rect.sizeDelta = new Vector2(-80f, 56f);

            text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 36;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }

        int index = StoryProgress.Current;
        text.text = "Сказка " + (index + 1) + " из " + StoryLevel.Count
            + " — " + StoryLevel.At(index).Name;
    }

    private static Text FindExisting(Canvas canvas)
    {
        Transform found = canvas.transform.Find(BannerName);
        return found != null ? found.GetComponent<Text>() : null;
    }
}
