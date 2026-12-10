using UnityEngine;

/// <summary>
/// Какой сказкой игрок занят сейчас.
///
/// Сказки — это разные места, а не награда за прохождение, поэтому открыты все
/// сразу. Раньше количество открытых хранилось в PlayerPrefs, и старое значение
/// с прошлых запусков перекрывало новые: две локации оставались закрытыми даже
/// после того, как для них появился мир. Теперь сохранённое число не читается.
/// </summary>
public static class StoryProgress
{
    private const string CurrentKey = "story_current";

    /// <summary>Сказка, которая загрузится в следующем раунде.</summary>
    public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, 0), 0, StoryLevel.Count - 1);

    /// <summary>Открыты все сказки: это локации, а не награда.</summary>
    public static int Unlocked => StoryLevel.Count;

    /// <summary>
    /// Засчитывает победу и переводит на следующую сказку. Открытость больше не
    /// меняется, поэтому метод остался только ради перехода вперёд.
    /// </summary>
    public static void Complete(int index)
    {
        int nextLevel = Mathf.Min(index + 1, StoryLevel.Count - 1);

        PlayerPrefs.SetInt(CurrentKey, nextLevel);
        PlayerPrefs.Save();
    }

    /// <summary>Перейти к сказке. Возвращает false, только если такого номера нет.</summary>
    public static bool Select(int index)
    {
        if (index < 0 || index >= StoryLevel.Count)
        {
            return false;
        }

        PlayerPrefs.SetInt(CurrentKey, index);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Сбрасывает прогресс: снова первая сказка. Ключ открытости чистим,
    /// чтобы старые сохранения не мешали.</summary>
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(CurrentKey);
        PlayerPrefs.DeleteKey("story_unlocked");
        PlayerPrefs.Save();
    }
}
