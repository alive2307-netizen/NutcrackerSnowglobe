using UnityEngine;

public abstract class Collectible : MonoBehaviour
{
    protected virtual AudioManager.Sfx PickupSound => AudioManager.Sfx.Pickup;

    protected virtual void OnTriggerEnter(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

        if (player == null || GameManager.Instance == null)
        {
            return;
        }

        // Обратный отсчёт не мешает подбору: иначе первые три секунды раунда
        // герой ходит мимо предметов, и они не срабатывают.
        GameState state = GameManager.Instance.State;

        if (state != GameState.Running && state != GameState.Countdown)
        {
            return;
        }

        OnCollect(player);
        AudioManager.Play(PickupSound);
        Consume();
    }

    protected virtual void Consume()
    {
        Destroy(gameObject);
    }

    protected abstract void OnCollect(PlayerMovement player);
}
