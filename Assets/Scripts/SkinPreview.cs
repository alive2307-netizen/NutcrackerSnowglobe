using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Нарисованный Щелкунчик для витрины магазина.
///
/// Части делятся на три группы: дерево (лицо, руки, шея), одежда (кафтан, шапка,
/// штаны) и отделка (пуговицы, пряжка, помпон). Скин перекрашивает только
/// одежду — лицо остаётся телесным, как у настоящего деревянного Щелкунчика.
/// </summary>
public class SkinPreview : MonoBehaviour
{
    private readonly List<Image> clothMain = new List<Image>();
    private readonly List<Image> clothDark = new List<Image>();
    private readonly List<Image> gold = new List<Image>();
    private readonly List<Image> wood = new List<Image>();
    private readonly List<Image> woodLight = new List<Image>();

    private Color tint = Color.white;

    private static readonly Color WoodColor = new Color(0.87f, 0.68f, 0.53f);
    private static readonly Color WoodLightColor = new Color(0.94f, 0.78f, 0.65f);
    private static readonly Color GoldColor = new Color(1f, 0.84f, 0.34f);
    private static readonly Color Dark = new Color(0.18f, 0.15f, 0.14f);

    public static SkinPreview Create(Transform parent, Vector2 size)
    {
        GameObject host = new GameObject("SkinPreview",
            typeof(RectTransform), typeof(CanvasRenderer));

        host.transform.SetParent(parent, false);

        RectTransform rect = host.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;

        SkinPreview preview = host.AddComponent<SkinPreview>();
        preview.Build();

        return preview;
    }

    private void Build()
    {
        Arms();
        Legs();
        Body();
        Head();
        Hat();
        Face();
    }

    private void Arms()
    {
        Rect("ArmLeft", -108f, -30f, 40f, 150f, 0);
        Rect("ArmRight", 108f, -30f, 40f, 150f, 0);
        Circle("HandLeft", -108f, 52f, 44f, 3);
        Circle("HandRight", 108f, 52f, 44f, 3);
    }

    private void Legs()
    {
        Rect("LegLeft", -46f, -196f, 54f, 84f, 1);
        Rect("LegRight", 46f, -196f, 54f, 84f, 1);
        Rect("BootLeft", -48f, -244f, 70f, 34f, 2);
        Rect("BootRight", 48f, -244f, 70f, 34f, 2);
    }

    private void Body()
    {
        Rect("Torso", 0f, -40f, 158f, 200f, 0);
        Rect("Belt", 0f, -104f, 162f, 26f, 2);
        Circle("Buckle", 0f, -104f, 30f, 4);

        Circle("Button0", -26f, -18f, 16f, 4);
        Circle("Button1", 26f, -18f, 16f, 4);
        Circle("Button2", -26f, -50f, 16f, 4);
        Circle("Button3", 26f, -50f, 16f, 4);

        Rect("ShoulderLeft", -70f, 56f, 44f, 18f, 4);
        Rect("ShoulderRight", 70f, 56f, 44f, 18f, 4);
    }

    private void Head()
    {
        Rect("Neck", 0f, 76f, 52f, 26f, 3);
        Rect("Head", 0f, 148f, 132f, 132f, 3);
        Circle("CheekLeft", -38f, 132f, 26f, 5);
        Circle("CheekRight", 38f, 132f, 26f, 5);
    }

    private void Face()
    {
        Circle("EyeLeft", -28f, 168f, 18f, 2);
        Circle("EyeRight", 28f, 168f, 18f, 2);
        Circle("Nose", 0f, 150f, 16f, 5);
        Rect("Mustache", 0f, 130f, 96f, 20f, 2);
        Rect("Mouth", 0f, 106f, 46f, 16f, 2);
    }

    private void Hat()
    {
        Rect("HatBody", 0f, 244f, 150f, 66f, 0);
        Rect("HatBrim", 0f, 210f, 178f, 22f, 1);
        Circle("HatPompom", 0f, 282f, 34f, 4);
    }

    /// <summary>
    /// role: 0 — кафтан, 1 — тот же цвет темнее, 2 — почти чёрный,
    /// 3 — дерево, 4 — золото, 5 — светлое дерево.
    /// </summary>
    private Image Rect(string name, float x, float y, float width, float height, int role)
    {
        return Shape(name, x, y, width, height, UiSkin.Rounded, role, true);
    }

    private Image Circle(string name, float x, float y, float size, int role)
    {
        return Shape(name, x, y, size, size, UiSkin.Circle, role, false);
    }

    private Image Shape(string name, float x, float y, float width, float height,
        Sprite sprite, int role, bool sliced)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        go.transform.SetParent(transform, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        image.color = ColorFor(role);

        if (role == 1)
        {
            clothDark.Add(image);
        }
        else if (role == 0)
        {
            clothMain.Add(image);
        }
        else if (role == 4)
        {
            gold.Add(image);
        }
        else if (role == 5)
        {
            woodLight.Add(image);
        }
        else if (role == 3)
        {
            wood.Add(image);
        }

        return image;
    }

    private Color ColorFor(int role)
    {
        Color darkCloth = Color.Lerp(tint, Color.black, 0.55f);

        switch (role)
        {
            case 1:
                return darkCloth;

            case 2:
                return Dark;

            case 3:
                return WoodColor;

            case 4:
                return GoldColor;

            case 5:
                return WoodLightColor;

            default:
                return tint;
        }
    }

    /// <summary>Красит одежду, дерево и золото остаются прежними.</summary>
    public void SetSkin(Color color)
    {
        tint = color;

        foreach (Image part in clothMain)
        {
            if (part != null)
            {
                part.color = tint;
            }
        }

        foreach (Image part in clothDark)
        {
            if (part != null)
            {
                part.color = Color.Lerp(tint, Color.black, 0.55f);
            }
        }

        foreach (Image part in gold)
        {
            if (part != null)
            {
                part.color = GoldColor;
            }
        }

        foreach (Image part in wood)
        {
            if (part != null)
            {
                part.color = WoodColor;
            }
        }

        foreach (Image part in woodLight)
        {
            if (part != null)
            {
                part.color = WoodLightColor;
            }
        }
    }
}
