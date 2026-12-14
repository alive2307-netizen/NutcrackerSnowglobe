using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кнопка магазина в главном меню.
///
/// Раньше она открывала собственную панель с одним счётчиком монет, а рядом
/// появилась вторая кнопка от SkinShop — магазинов стало два. Теперь кнопка
/// одна, и она открывает витрину скинов.
/// </summary>
public class ShopMenu : MonoBehaviour
{
    public Button openButton;
    public Button closeButton;
    public GameObject panel;
    public Text coinsText;

    private void Awake()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }

        if (openButton != null)
        {
            openButton.onClick.AddListener(SkinShop.Open);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(SkinShop.Close);
        }
    }

    private void Update()
    {
        bool inMenu = GameManager.Instance == null || GameManager.Instance.State == GameState.Menu;

        if (openButton != null)
        {
            openButton.gameObject.SetActive(inMenu);
        }

        if (coinsText != null)
        {
            coinsText.text = "Монеты: " + CoinWallet.Coins;
        }

        if (panel != null && panel.activeSelf)
        {
            panel.SetActive(false);
        }
    }
}
