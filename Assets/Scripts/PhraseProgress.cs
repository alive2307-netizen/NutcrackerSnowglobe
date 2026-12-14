using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Учёт собранных букв. Фразу показывает PhraseBoard и только после первой
/// найденной буквы: до этого на экране нет ни фразы, ни подчёркиваний.
/// </summary>
public class PhraseProgress : MonoBehaviour
{
    private static readonly Color[] Palette =
    {
        new Color(1f, 0.25f, 0.25f),
        new Color(1f, 0.82f, 0.25f),
        new Color(0.3f, 0.6f, 1f),
        new Color(0.4f, 1f, 0.5f),
        new Color(0.62f, 0.25f, 0.95f),
        new Color(1f, 1f, 1f)
    };

    public Text[] slots;

    private static string captured;
    private static PhraseProgress active;

    private bool[] found;
    private int collected;

    public static string Phrase
    {
        get
        {
            if (string.IsNullOrEmpty(captured))
            {
                captured = StoryLevel.At(StoryProgress.Current).Phrase;
            }

            return captured;
        }
    }

    public static int LetterCount
    {
        get
        {
            string phrase = Phrase;
            int count = 0;

            foreach (char c in phrase)
            {
                if (c != ' ')
                {
                    count++;
                }
            }

            return count;
        }
    }

    public static Color ColorOf(int charIndex)
    {
        return Palette[charIndex % Palette.Length];
    }

    private void Awake()
    {
        if (active != null && active != this)
        {
            Debug.LogWarning("[Щелкунчик] Второй PhraseProgress отключён: " + name);
            enabled = false;
            return;
        }

        active = this;

        captured = StoryLevel.At(StoryProgress.Current).Phrase;
        found = new bool[captured.Length];

        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null)
            {
                slots[i].text = "";
                slots[i].gameObject.SetActive(false);
            }
        }
    }

    public void Collect(int charIndex)
    {
        if (found == null)
        {
            return;
        }

        if (charIndex < 0 || charIndex >= found.Length || found[charIndex])
        {
            return;
        }

        found[charIndex] = true;
        collected++;

        PhraseBoard.Show(Phrase, found);

        if (collected >= LetterCount && GameManager.Instance != null)
        {
            GameManager.Instance.MarkPhraseCollected();
        }
    }
}
