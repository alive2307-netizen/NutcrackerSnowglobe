using UnityEngine;
using UnityEngine.UI;

public class RoundUI : MonoBehaviour
{
    private const float AdStubSeconds = 3f;

    public GameManager game;
    public HealthManager health;

    public GameObject menuPanel;
    public GameObject optionsPanel;
    public GameObject hudPanel;
    public GameObject resultPanel;
    public GameObject revivePanel;
    public GameObject adPanel;

    public Button playButton;
    public Button optionsButton;
    public Button backButton;
    public Button restartButton;
    public Button menuButton;
    public Button reviveCoinButton;
    public Button reviveAdButton;
    public Button giveUpButton;

    public Text resultTitle;
    public Text resultReason;
    public Text timerText;
    public Text healthText;
    public Text countdownText;
    public Text coinsText;
    public Text adText;

    private bool optionsOpen;
    private bool watchingAd;
    private float adEndsAt;

    private void Awake()
    {
        playButton.onClick.AddListener(() => StorySelect.Open(game));
        optionsButton.onClick.AddListener(() => optionsOpen = true);
        backButton.onClick.AddListener(() => optionsOpen = false);
        restartButton.onClick.AddListener(game.Restart);
        menuButton.onClick.AddListener(game.ReturnToMenu);
        reviveCoinButton.onClick.AddListener(() => game.TryReviveWithCoins());
        reviveAdButton.onClick.AddListener(StartAdStub);
        giveUpButton.onClick.AddListener(game.GiveUp);
        timerText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (watchingAd)
        {
            float left = adEndsAt - Time.unscaledTime;
            adText.text = "Реклама (заглушка)\n" + Mathf.CeilToInt(left);

            if (left <= 0f)
            {
                watchingAd = false;
                game.Revive();
            }
        }

        GameState state = game.State;
        bool menu = state == GameState.Menu;
        bool counting = state == GameState.Countdown;
        bool reviving = state == GameState.Revive;
        bool finished = state == GameState.Win || state == GameState.Lose;

        if (!menu)
        {
            optionsOpen = false;

            if (StorySelect.IsOpen)
            {
                StorySelect.Close();
            }
        }

        menuPanel.SetActive(menu && !optionsOpen && !StorySelect.IsOpen);
        optionsPanel.SetActive(menu && optionsOpen);
        hudPanel.SetActive(state == GameState.Running || counting || state == GameState.Defeat);
        resultPanel.SetActive(finished);
        revivePanel.SetActive(reviving && !watchingAd);
        adPanel.SetActive(reviving && watchingAd);
        countdownText.gameObject.SetActive(counting);
        coinsText.gameObject.SetActive(menu || reviving);

        if (counting)
        {
            countdownText.text = game.CountdownValue.ToString();
        }

        if (finished)
        {
            resultTitle.text = state == GameState.Win ? "ПОБЕДА!" : "ПОРАЖЕНИЕ";
            resultReason.text = state == GameState.Win ? WinSummary() : game.ResultReason;
        }

        coinsText.text = "Монеты: " + CoinWallet.Coins + "   Побед: " + RecordBook.Wins;
        reviveCoinButton.interactable = CoinWallet.Coins >= GameManager.ReviveCost;
        healthText.text = StoryTheme.At(StoryProgress.Current).ProgressName + ": "
            + Mathf.CeilToInt(health.CurrentHealth) + " / " + Mathf.CeilToInt(health.maxHealth);
    }

    private string WinSummary()
    {
        // Поле результата на сцене — 960x120 при шрифте 38, то есть ровно две
        // строки с обрезкой по вертикали. Поэтому время идёт в ту же строку,
        // что и монеты: третья строка просто не отрисовалась бы.
        string time = RecordBook.FormatTime(game.LastWinSeconds);
        string tail = game.LastWinWasRecord
            ? time + " — рекорд!"
            : time + ", лучше " + RecordBook.FormatTime(RecordBook.BestTimeSeconds);

        return game.ResultReason + "\n+" + GameManager.WinReward + " монет · " + tail;
    }

    private void StartAdStub()
    {
        watchingAd = true;
        adEndsAt = Time.unscaledTime + AdStubSeconds;
    }
}
