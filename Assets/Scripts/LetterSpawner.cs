using UnityEngine;

public class LetterSpawner : MonoBehaviour
{
    private const int MaxAttempts = 4000;

    public Transform planet;
    public PhraseProgress phrase;
    public float planetRadius = 30f;
    public float surfaceLift = 1.2f;

    [Tooltip("Минимальный угол между буквами по поверхности планеты, градусов.")]
    public float minSeparation = 28f;

    [Tooltip("Высота объёмной буквы в мировых единицах.")]
    public float letterHeight = 3.4f;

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

        Debug.Log("[Щелкунчик] Букв на планете: " + count + " | LetterSpawner v4");
    }

    /// <summary>
    /// Гасит буквы от прошлого раунда: иначе на планете лежат два набора, и
    /// собранная буква помечает чужую позицию.
    /// </summary>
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

        // Нормаль шара становится локальным «верхом»: буква стоит вертикально.
        root.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = letterHeight * 0.8f;

        LetterMesh3D.Build(PhraseProgress.Phrase[index], root.transform, letterHeight, LetterColor());

        LetterSpin spin = root.AddComponent<LetterSpin>();
        spin.speed = 40f;

        LetterPickup pickup = root.AddComponent<LetterPickup>();
        pickup.phrase = phrase;
        pickup.index = index;

        // Плоская надпись больше не нужна: буква объёмная и вращается сама.
        pickup.label = null;
    }

    /// <summary>Белый на тёмных сказках, тёмный на светлых.</summary>
    private static Color LetterColor()
    {
        Color sky = StoryTheme.At(StoryProgress.Current).Sky;
        float luminance = 0.2126f * sky.r + 0.7152f * sky.g + 0.0722f * sky.b;

        return luminance > 0.55f ? new Color(0.05f, 0.06f, 0.10f) : new Color(1f, 0.93f, 0.72f);
    }
}
