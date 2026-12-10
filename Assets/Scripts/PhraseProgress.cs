using UnityEngine;
using UnityEngine.UI;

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

    private bool[] found;
    private int collected;

    /// Фраза текущей сказки. Слотов в сцене должно хватать на самую длинную
    /// фразу из StoryLevel — сейчас это 13 символов.
    public static string Phrase => StoryLevel.At(StoryProgress.Current).Phrase;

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
        string phrase = Phrase;
        found = new bool[slots.Length];

        if (phrase.Length > slots.Length)
        {
            Debug.LogWarning("[Щелкунчик] В фразе " + phrase.Length + " символов, а слотов "
                + slots.Length + ". Запустите Nutcracker/Apply Stage 35 заново.");
        }

        for (int i = 0; i < slots.Length; i++)
        {
            bool inside = i < phrase.Length;
            bool space = inside && phrase[i] == ' ';

            slots[i].gameObject.SetActive(inside);
            slots[i].text = space ? "" : "_";
            slots[i].color = new Color(1f, 1f, 1f, 0.35f);
        }
    }

    public void Collect(int charIndex)
    {
        if (charIndex < 0 || charIndex >= found.Length || charIndex >= slots.Length || found[charIndex])
        {
            return;
        }

        found[charIndex] = true;
        collected++;
        slots[charIndex].text = Phrase[charIndex].ToString();
        slots[charIndex].color = ColorOf(charIndex);

        if (collected >= LetterCount && GameManager.Instance != null)
        {
            GameManager.Instance.MarkPhraseCollected();
        }
    }
}
