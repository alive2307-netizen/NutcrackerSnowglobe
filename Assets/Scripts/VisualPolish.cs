using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Подключает оформление без правок в существующие скрипты. Ставится один раз
/// при загрузке сцены и повторяет работу при каждом переходе и перезапуске.
/// </summary>
public static class VisualPolish
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        GameObject host = new GameObject("VisualPolish");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<VisualPolishRunner>();
    }
}

public class VisualPolishRunner : MonoBehaviour
{
    private static VisualPolishRunner instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(ApplySoon());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplySoon());
    }

    /// <summary>
    /// Ждём, пока отработают Awake и Start: мир строится в GameManager, буквы —
    /// в LetterSpawner, и раньше этих методов трогать сцену бессмысленно.
    /// </summary>
    private IEnumerator ApplySoon()
    {
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);

        StageLighting.Apply();
        UiSkin.Apply();
        Foliage.Apply();
        PlayerRig.Attach();
    }
}

/// <summary>Находит модель персонажа и отдаёт её аниматору.</summary>
public static class PlayerRig
{
    private static readonly string[] Candidates =
    {
        "NutcrackerVisual", "Visual", "Model", "Mesh", "Body", "Graphics", "PlayerModel"
    };

    public static void Attach()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        if (player.GetComponent<PlayerAnimator>() != null)
        {
            return;
        }

        Transform visual = null;

        foreach (string name in Candidates)
        {
            visual = player.transform.Find(name);

            if (visual != null)
            {
                break;
            }
        }

        if (visual == null)
        {
            string names = "";

            foreach (Transform child in player.transform)
            {
                names += child.name + " ";
            }

            Debug.Log("[Щелкунчик] Модель персонажа не найдена, дети: " + names.Trim());
            return;
        }

        PlayerAnimator animator = player.gameObject.AddComponent<PlayerAnimator>();
        animator.visual = visual;
        animator.movement = player;

        Debug.Log("[Щелкунчик] Анимация персонажа подключена к «" + visual.name + "»");
    }
}
