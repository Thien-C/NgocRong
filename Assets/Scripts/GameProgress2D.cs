using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgress2D
{
    public static bool IsMeleeUnlocked => true;
    public static bool IsKameUnlocked { get; private set; }
    public static bool IsEnergyRegenUnlocked { get; private set; }
    public static bool AreAdvancedSkillsLocked { get; private set; }
    public static bool Level1Completed { get; private set; }
    public static bool Level2Completed { get; private set; }

    public static event Action OnProgressChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsKameUnlocked = false;
        IsEnergyRegenUnlocked = false;
        AreAdvancedSkillsLocked = false;
        Level1Completed = false;
        Level2Completed = false;
        OnProgressChanged = null;
    }

    public static void InitializeForActiveScene()
    {
        InitializeForScene(SceneManager.GetActiveScene().name);
    }

    public static void InitializeForScene(string sceneName)
    {
        bool isLevel2 =
            string.Equals(sceneName, "Level_02", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(sceneName, "Level_02_PreRedCanyon_Backup", StringComparison.OrdinalIgnoreCase);
        AreAdvancedSkillsLocked = isLevel2;
        if (isLevel2)
        {
            // Màn 2 diễn ra sau khi hoàn thành Màn 1: Kame đã mở khóa,
            // còn Tái tạo năng lượng chỉ mở khi đánh bại Dodoria trong Màn 2.
            Level1Completed = true;
            IsKameUnlocked = true;
            if (!Level2Completed)
                IsEnergyRegenUnlocked = false;
        }
        OnProgressChanged?.Invoke();
    }

    public static void UnlockKameFromLevel1()
    {
        bool changed = !Level1Completed || !IsKameUnlocked;
        Level1Completed = true;
        IsKameUnlocked = true;
        if (changed)
            OnProgressChanged?.Invoke();
    }

    public static void UnlockEnergyRegenFromLevel2()
    {
        bool changed = !IsEnergyRegenUnlocked;
        IsEnergyRegenUnlocked = true;
        if (changed)
            OnProgressChanged?.Invoke();
    }

    public static void MarkLevel2Completed()
    {
        if (Level2Completed)
            return;
        Level2Completed = true;
        OnProgressChanged?.Invoke();
    }

    public static void ResetLevel2CompletionForReplay()
    {
        Level1Completed = true;
        IsKameUnlocked = true;
        AreAdvancedSkillsLocked = true;
        Level2Completed = false;
        IsEnergyRegenUnlocked = false;
        OnProgressChanged?.Invoke();
    }
}
