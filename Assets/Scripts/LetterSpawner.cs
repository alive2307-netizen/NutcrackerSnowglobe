using UnityEngine;

public class LetterSpawner : MonoBehaviour
{
    private const int MaxAttempts = 4000;

    public Transform planet;
    public PhraseProgress phrase;
    public float planetRadius = 30f;

    [Tooltip("Высота над поверхностью до центра буквы, м. Буква должна парить, а не тонуть.")]
    public float surfaceLift = 2.4f;

    [Tooltip("Минимальный угол между буквами по поверхности планеты, градусов.")]
    public float minSeparation = 26f;

    [Tooltip("Высота буквы в мировых единицах. Меньше — заметнее и легче читается.")]
    public float letterHeight = 1.9f;

    private void Start()
    {
        ClearOldLetters();

        Vector3[] placed = new Vector3[PhraseProgress.LetterCount];
        int count = 0;

        for (int i = 0; i < PhraseProgress.Phrase.Length && count < placed.Length; i++)
        {
            if (PhraseProgress.Phrase[i] == ' ')
            {
                continue;
            }

            placed[count] = RandomFreeDirection(placed, count);
            CreateLetter(i, placed[count]);
            count++;
        }

        Debug.Log("[Щелкунчик] Букв на планете: " + count + " | LetterSpawner v7");
    }

    private static void ClearOldLetters()
    {
        foreach (LetterPickup pickup in Object.FindObjectsByType<LetterPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pickup != null)
            {
                Object.Destroy(pickup.gameObject);
            }
        }
    }

    private Vector3 RandomFreeDirection(Vector3[] placed, int count)
    {
        Vector3 best = Random.onUnitSphere;
        float bestGap = -1f;

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Vector3 dir = Random.onUnitSphere;
            float gap = float.MaxValue;

            for (int j = 0; j < count; j++)
            {
                gap = Mathf.Min(gap, Vector3.Angle(dir, placed[j]));
            }

            if (gap >= minSeparation)
            {
                return dir;
            }

            if (gap > bestGap)
            {
                bestGap = gap;
                best = dir;
            }
        }

        return best;
    }

    private void CreateLetter(int index, Vector3 normal)
    {
        Vector3 position = planet.position + normal * (planetRadius + surfaceLift);

        GameObject root = new GameObject("Letter_" + PhraseProgress.Phrase[index]);
        root.transform.position = position;
        root.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);

        // Нижний край буквы на 1.45 м выше поверхности: она висит, а не лежит.
        float half = letterHeight * 0.5f;
        float gap = surfaceLift - half;

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = Mathf.Max(1.4f, half + 0.9f);

        LetterMesh3D.Build(PhraseProgress.Phrase[index], root.transform, letterHeight, LetterColor());

        LetterSpin spin = root.AddComponent<LetterSpin>();
        spin.speed = 34f;
        spin.bobAmplitude = 0.26f;
        spin.bobSpeed = 1.5f;

        LetterPickup pickup = root.AddComponent<LetterPickup>();
        pickup.phrase = phrase;
        pickup.index = index;
        pickup.label = null;

        Debug.Log("[Щелкунчик] Буква «" + PhraseProgress.Phrase[index] + "» над поверхностью на "
            + gap.ToString("0.0") + " м");
    }

    /// <summary>
    /// Цвет берётся от земли, а не от неба: на белом шаре белая буква не видна.
    /// </summary>
    private static Color LetterColor()
    {
        StoryTheme theme = StoryTheme.At(StoryProgress.Current);

        if (theme.Holiday)
        {
            return new Color(0.86f, 0.11f, 0.16f);
        }

        switch (theme.Props)
        {
            case PropKind.Ice:
                return new Color(0.10f, 0.18f, 0.72f);

            case PropKind.Mushroom:
                return new Color(1f, 0.70f, 0.12f);

            case PropKind.Candy:
                return new Color(0.38f, 0.06f, 0.52f);

            default:
                return new Color(1f, 0.84f, 0.25f);
        }
    }
}
