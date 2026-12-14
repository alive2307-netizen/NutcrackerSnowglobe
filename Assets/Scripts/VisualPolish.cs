using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Оформление сцены: свет, скруглённые панели, деревья, скин персонажа.
/// Меню красит MenuOverhaul собственным ранним запуском, поэтому здесь его нет.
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

    private IEnumerator ApplySoon()
    {
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);

        StageLighting.Apply();
        UiSkin.Apply();
        Foliage.Apply();
        PlayerRig.Attach();
        NutcrackerSkins.Apply();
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

        if (player == null || player.GetComponent<PlayerAnimator>() != null)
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
            return;
        }

        PlayerAnimator animator = player.gameObject.AddComponent<PlayerAnimator>();
        animator.visual = visual;
        animator.movement = player;
    }
}
