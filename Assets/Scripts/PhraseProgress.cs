using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Строка букв и учёт собранного.
///
/// Фраза захватывается ОДИН раз, в Awake, и дальше не перечитывается. Раньше
/// свойство читало PlayerPrefs при каждом обращении: буквы на планете были
/// расставлены по старой фразе, а запись в слот брала новую, поэтому собранная
/// «Г» превращалась в «В».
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

    /// <summary>Фраза текущего раунда. Фиксируется при загрузке сцены.</summary>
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
        // В сцене может оказаться несколько таких компонентов от старых этапов.
        // Второй начал бы писать в те же слоты своими индексами.
        if (active != null && active != this)
        {
            Debug.LogWarning("[Щелкунчик] Второй PhraseProgress отключён: " + name);
            enabled = false;
            return;
        }

        active = this;

        captured = StoryLevel.At(StoryProgress.Current).Phrase;

        string text = captured;

        found = new bool[slots != null ? slots.Length : 0];

        if (slots == null)
        {
            Debug.LogWarning("[Щелкунчик] У PhraseProgress не заданы slots");
            return;
        }

        if (text.Length > slots.Length)
        {
            Debug.LogWarning("[Щелкунчик] В фразе " + text.Length
                + " символов, а слотов " + slots.Length + ". Запустите Nutcracker/Apply Stage 35 заново.");
        }

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null)
            {
                continue;
            }

            bool inside = i < text.Length;
            bool space = inside && text[i] == ' ';

            slots[i].gameObject.SetActive(inside);
            slots[i].text = space ? "" : "_";
            slots[i].color = new Color(1f, 1f, 1f, 0.35f);
        }
    }

    public void Collect(int charIndex)
    {
        if (found == null || slots == null)
        {
            return;
        }

        if (charIndex < 0 || charIndex >= found.Length || charIndex >= slots.Length || found[charIndex])
        {
            return;
        }

        if (slots[charIndex] == null)
        {
            return;
        }

        found[charIndex] = true;
        collected++;

        // Берём символ из той же строки, по которой расставлялись буквы.
        slots[charIndex].text = Phrase[charIndex].ToString();
        slots[charIndex].color = ColorOf(charIndex);

        if (collected >= LetterCount && GameManager.Instance != null)
        {
            GameManager.Instance.MarkPhraseCollected();
        }
    }
}
