using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Держит мышей запертыми первые двадцать секунд раунда.
///
/// Раньше первая же мышь могла вцепиться в игрока на второй секунде и обнулить
/// весь прогресс раунда. Теперь крысы выходят, когда игрок осмотрелся или собрал
/// несколько зарядов.
/// </summary>
public static class MouseSchedule
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        GameObject host = new GameObject("MouseSchedule");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<MouseScheduleRunner>();
    }
}

public class MouseScheduleRunner : MonoBehaviour
{
    [Tooltip("Сколько секунд раунда мыши сидят в норах.")]
    public float graceSeconds = 20f;

    [Tooltip("Или сколько зарядов должен собрать игрок, чтобы они вышли раньше.")]
    public int ammoThreshold = 3;

    private static MouseScheduleRunner instance;

    private bool released;
    private float roundStarted;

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
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        released = false;
        roundStarted = 0f;
    }

    private void Update()
    {
        GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Menu;

        if (state != GameState.Running)
        {
            return;
        }

        if (roundStarted <= 0f)
        {
            roundStarted = Time.time;
        }

        if (released)
        {
            return;
        }

        bool timeUp = Time.time - roundStarted >= graceSeconds;
        bool armed = AmmoCollected() >= ammoThreshold;

        if (!timeUp && !armed)
        {
            Suppress();
            return;
        }

        released = true;

        Debug.Log("[Щелкунчик] Мыши выходят через " + (Time.time - roundStarted).ToString("0")
            + " с | MouseSchedule v1");
    }

    private static int AmmoCollected()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return 0;
        }

        SnowballShooter shooter = player.GetComponent<SnowballShooter>();

        return shooter != null ? shooter.Ammo : 0;
    }

    private static void Suppress()
    {
        foreach (MouseEnemy mouse in Object.FindObjectsByType<MouseEnemy>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mouse != null && mouse.gameObject.activeSelf)
            {
                mouse.gameObject.SetActive(false);
            }
        }
    }
}
