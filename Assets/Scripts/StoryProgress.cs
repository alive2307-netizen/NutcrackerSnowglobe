using UnityEngine;

/// <summary>
/// Какой сказкой игрок занят сейчас и сколько открыто. Хранится в PlayerPrefs
/// рядом с монетами и рекордом, отдельного файла не нужно.
/// </summary>
public static class StoryProgress
{
    private const string CurrentKey = "story_current";
    private const string UnlockedKey = "story_unlocked";

    /// Сказка, которая загрузится при следующем раунде.
    public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, 0), 0, StoryLevel.Count - 1);

    /// Сколько сказок пройдено. Первая открыта всегда.
    /// <summary>
    /// По умолчанию открыты все сказки: это разные места, а не награда за
    /// прохождение. Прогресс по-прежнему сохраняется в Complete().
    /// </summary>
    public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, StoryLevel.Count), 1, StoryLevel.Count);

    /// Засчитывает победу: следующая сказка открывается и становится текущей.
    public static void Complete(int index)
    {
        int nextUnlocked = Mathf.Clamp(index + 2, 1, StoryLevel.Count);
        int nextLevel = Mathf.Min(index + 1, StoryLevel.Count - 1);

        PlayerPrefs.SetInt(UnlockedKey, Mathf.Max(Unlocked, nextUnlocked));
        PlayerPrefs.SetInt(CurrentKey, nextLevel);
        PlayerPrefs.Save();
    }

    /// Перейти к уже открытой сказке. Возвращает false, если она закрыта.
    public static bool Select(int index)
    {
        if (index < 0 || index >= StoryLevel.Count || index >= Unlocked)
        {
            return false;
        }

        PlayerPrefs.SetInt(CurrentKey, index);
        PlayerPrefs.Save();
        return true;
    }

    /// Сбрасывает прогресс: снова первая сказка.
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(CurrentKey);
        PlayerPrefs.DeleteKey(UnlockedKey);
        PlayerPrefs.Save();
    }
}
