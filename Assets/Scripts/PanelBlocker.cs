using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Затемнение под панелью меню и запрет управления, пока она открыта.
///
/// Из-за прозрачной панели было видно игру и казалось, что за Щелкунчика можно
/// играть прямо сквозь «Опции». Блокер закрывает сцену плотной заливкой,
/// перехватывает нажатия и останавливает персонажа, пока панель активна.
///
/// Все методы принимают GameObject, а не Transform: у Transform нет ни
/// activeSelf, ни SetActive, и обращение к ним не компилируется.
/// </summary>
public class PanelBlocker : MonoBehaviour
{
    public GameObject blocker;

    private bool frozen;
    private bool saved;

    private void OnEnable()
    {
        if (blocker != null)
        {
            blocker.SetActive(true);
        }

        Freeze(true);
    }

    private void OnDisable()
    {
        if (blocker != null)
        {
            blocker.SetActive(false);
        }

        Freeze(false);
    }

    private void Freeze(bool value)
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        if (value)
        {
            saved = player.canMove;
            frozen = true;
            player.canMove = false;
            return;
        }

        if (frozen)
        {
            player.canMove = saved;
            frozen = false;
        }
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
