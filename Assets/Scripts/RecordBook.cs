using UnityEngine;

/// <summary>
/// Рекорды между запусками: сколько побед и за какое время лучшая.
/// Хранится в PlayerPrefs рядом с монетами, отдельного файла не нужно.
/// </summary>
public static class RecordBook
{
    private const string WinsKey = "record_wins";
    private const string BestTimeKey = "record_best_time_seconds";

    public static int Wins => PlayerPrefs.GetInt(WinsKey, 0);

    /// Лучшее время победы в секундах. Ноль означает, что побед ещё не было.
    public static float BestTimeSeconds => PlayerPrefs.GetFloat(BestTimeKey, 0f);

    private static bool HasBestTime => BestTimeSeconds > 0f;

    /// Засчитывает победу и говорит, побит ли рекорд времени.
    public static bool RegisterWin(float seconds)
    {
        PlayerPrefs.SetInt(WinsKey, Wins + 1);

        bool isRecord = !HasBestTime || seconds < BestTimeSeconds;

        if (isRecord)
        {
            PlayerPrefs.SetFloat(BestTimeKey, seconds);
        }

        PlayerPrefs.Save();
        return isRecord;
    }

    /// Секунды в вид «1:07».
    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return (total / 60) + ":" + (total % 60).ToString("00");
    }
}
