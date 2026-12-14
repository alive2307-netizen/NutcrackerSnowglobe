using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Фраза раунда в верхней части экрана.
///
/// Появляется после первой собранной буквы. Найденные буквы стоят плотным
/// золотом, остальные видны тем же знаком, но почти прозрачным: видно, какую
/// фразу собираешь, и какая позиция уже закрыта.
///
/// Каждая буква — отдельный Text, поэтому прозрачность задаётся посимвольно.
/// </summary>
public class PhraseBoard : MonoBehaviour
{
    private const float GhostAlpha = 0.22f;

    private static PhraseBoard instance;

    private RectTransform row;
    private CanvasGroup group;
    private string built;

    public static void Show(string phrase, bool[] found)
    {
        if (string.IsNullOrEmpty(phrase))
        {
            return;
        }

        PhraseBoard board = Ensure();

        if (board == null)
        {
            return;
        }

        board.Rebuild(phrase, found);
        board.group.alpha = 1f;
        board.group.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        if (instance != null && instance.group != null)
        {
            instance.group.gameObject.SetActive(false);
        }
    }

    private static PhraseBoard Ensure()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject host = new GameObject("PhraseBoard");
        instance = host.AddComponent<PhraseBoard>();
        instance.Create();
        return instance;
    }

    private void Create()
    {
        GameObject canvasObject = new GameObject("PhraseCanvas",
            typeof(Canvas), typeof(CanvasScaler));

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 54;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject rowObject = new GameObject("Row",
            typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));

        rowObject.transform.SetParent(canvasObject.transform, false);

        row = rowObject.GetComponent<RectTransform>();
        row.anchorMin = new Vector2(0.5f, 1f);
        row.anchorMax = new Vector2(0.5f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -92f);

        HorizontalLayoutGroup layout = rowObject.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 3f;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        ContentSizeFitter fitter = rowObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        canvasObject.SetActive(false);
    }

    private void Rebuild(string phrase, bool[] found)
    {
        string key = phrase + "|";

        for (int i = 0; i < phrase.Length; i++)
        {
            key += found != null && i < found.Length && found[i] ? "1" : "0";
        }

        if (key == built)
        {
            return;
        }

        built = key;

        for (int i = row.childCount - 1; i >= 0; i--)
        {
            Destroy(row.GetChild(i).gameObject);
        }

        for (int i = 0; i < phrase.Length; i++)
        {
            char c = phrase[i];

            GameObject letterObject = new GameObject("Char" + i,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

            letterObject.transform.SetParent(row, false);

            Text text = letterObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (c == ' ')
            {
                text.text = "  ";
                text.fontSize = 30;
                text.color = new Color(1f, 1f, 1f, 0f);
                continue;
            }

            bool collected = found != null && i < found.Length && found[i];

            text.text = c.ToString();
            text.fontSize = 46;
            text.color = collected
                ? new Color(1f, 0.84f, 0.34f, 1f)
                : new Color(1f, 0.90f, 0.70f, GhostAlpha);
        }
    }
}
