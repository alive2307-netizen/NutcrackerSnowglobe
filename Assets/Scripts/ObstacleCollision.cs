using UnityEngine;

/// <summary>
/// Препятствие сказки: ледяной шип, гриб, карамельный столб. Касание игроком
/// заканчивает раунд так же, как раньше ёлка: игра останавливается, показывается
/// панель «воскреснуть» или «закончить».
///
/// Нужен потому, что новый декор строится из примитивов без коллайдеров, а ёлки
/// со TreeCollision в сказках скрыты — убивать было нечему.
/// </summary>
public class ObstacleCollision : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        Kill(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        Kill(other.gameObject);
    }

    private static void Kill(GameObject hit)
    {
        if (hit == null || hit.GetComponentInParent<PlayerMovement>() == null)
        {
            return;
        }

        GameManager manager = GameManager.Instance;

        if (manager == null || manager.State != GameState.Running)
        {
            return;
        }

        AudioManager.Play(AudioManager.Sfx.TreeHit);
        manager.GameOver(Reason());
    }

    private static string Reason()
    {
        switch (StoryTheme.At(StoryProgress.Current).Props)
        {
            case PropKind.Ice:
                return "налетел на ледяной шип";

            case PropKind.Mushroom:
                return "налетел на гриб";

            case PropKind.Candy:
                return "налетел на карамельный столб";

            default:
                return "столкновение с ёлкой";
        }
    }
}
