using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 存档：星级、关卡解锁、音量设置。用 PlayerPrefs，够用且不会因为路径问题丢档。
    /// </summary>
    public static class SaveSystem
    {
        private const string StarsKey = "sujiang.stars.";
        private const string UnlockedKey = "sujiang.unlocked.";
        private const string VolumeKey = "sujiang.volume.";

        /// <summary>读某关历史最高星级（0~3）。</summary>
        public static int GetBestStars(int levelIndex)
        {
            return PlayerPrefs.GetInt(StarsKey + levelIndex, 0);
        }

        /// <summary>记录某关星级，只保留更高的。</summary>
        public static void SetBestStars(int levelIndex, int stars)
        {
            if (stars <= GetBestStars(levelIndex)) return;

            PlayerPrefs.SetInt(StarsKey + levelIndex, Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.Save();
        }

        /// <summary>关卡是否解锁。第一关永远解锁。</summary>
        public static bool IsLevelUnlocked(int levelIndex)
        {
            if (levelIndex <= 1) return true;
            return PlayerPrefs.GetInt(UnlockedKey + levelIndex, 0) == 1;
        }

        /// <summary>解锁某一关。</summary>
        public static void UnlockLevel(int levelIndex)
        {
            PlayerPrefs.SetInt(UnlockedKey + levelIndex, 1);
            PlayerPrefs.Save();
        }

        /// <summary>读音量（0~1），分组名：Master / Bgm / Sfx。</summary>
        public static float GetVolume(string group)
        {
            return PlayerPrefs.GetFloat(VolumeKey + group, 1f);
        }

        /// <summary>写音量（0~1）。</summary>
        public static void SetVolume(string group, float value)
        {
            PlayerPrefs.SetFloat(VolumeKey + group, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }

        /// <summary>立即落盘。</summary>
        public static void SaveAll()
        {
            PlayerPrefs.Save();
        }

        /// <summary>清空全部存档（调试用）。</summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
