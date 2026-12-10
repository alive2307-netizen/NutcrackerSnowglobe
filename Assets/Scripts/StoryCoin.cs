using UnityEngine;

/// <summary>
/// Монета — то, что собирают в нехи праздничных сказках вместо игрушек.
/// Наполняет шкалу так же, как игрушка наполняла ёлку, и добавляет монет в кошелёк.
/// Крутится, чтобы её было видно издалека.
/// </summary>
public class StoryCoin : Collectible
{
    public float progressAmount = 10f;
    public int points = 10;
    public int walletCoins = 1;

    protected override AudioManager.Sfx PickupSound => AudioManager.Sfx.ToyPickup;

    private void Update()
    {
        transform.Rotate(Vector3.up * 150f * Time.deltaTime, Space.Self);
    }

    protected override void OnCollect(PlayerMovement player)
    {
        HealthManager health = player.GetComponent<HealthManager>();

        if (health != null)
        {
            health.Collect(progressAmount);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(points);
        }

        CoinWallet.Add(walletCoins);
    }
}
