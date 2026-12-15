using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Затемнение под панелью меню и, по желанию, остановка персонажа.
///
/// Из-за прозрачной панели было видно игру и казалось, что за Щелкунчика можно
/// играть прямо сквозь «Опции». Блокер закрывает сцену плотной заливкой и
/// перехватывает нажатия.
///
/// Движением управляет GameManager, и только он. Раньше блокер запоминал
/// canMove при открытии панели и возвращал это значение при закрытии: на
/// экране воскрешения он запоминал «стоим», а после возрождения ставил игрока
/// обратно в стойку, и герой замирал на месте. Теперь заморозка включается
/// только для тех панелей, где геймплей не идёт, — по умолчанию она выключена.
/// </summary>
public class PanelBlocker : MonoBehaviour
{
    public GameObject blocker;

    /// <summary>Останавливать персонажа, пока панель открыта. Только для меню.</summary>
    public bool pausePlayer;

    private bool paused;

    private void OnEnable()
    {
        if (blocker != null)
        {
            blocker.SetActive(true);
        }

        if (pausePlayer)
        {
            Pause();
        }
    }

    private void OnDisable()
    {
        if (blocker != null)
        {
            blocker.SetActive(false);
        }

        if (paused)
        {
            Resume();
        }
    }

    private void Pause()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        player.canMove = false;
        paused = true;
    }

    /// <summary>
    /// Возвращает управление. Если раунд идёт, движение включается безусловно:
    /// состояние GameManager здесь главнее запомненного значения.
    /// </summary>
    private void Resume()
    {
        paused = false;

        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        if (GameManager.Instance != null)
        {
            player.canMove = GameManager.Instance.State == GameState.Running;
            return;
        }

        player.canMove = true;
    }

    /// <summary>Создаёт полноэкранную заливку позади панели.</summary>
    public static GameObject CreateBackdrop(GameObject panel, Color color)
    {
        if (panel == null || panel.transform.parent == null)
        {
            return null;
        }

        GameObject go = new GameObject("PanelBackdrop",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        go.transform.SetParent(panel.transform.parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-2000f, -2000f);
        rect.offsetMax = new Vector2(2000f, 2000f);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        // Позади самой панели, иначе заливка накроет заголовок и кнопки.
        go.transform.SetSiblingIndex(Mathf.Max(0, panel.transform.GetSiblingIndex()));

        go.SetActive(panel.activeSelf);
        return go;
    }
}
