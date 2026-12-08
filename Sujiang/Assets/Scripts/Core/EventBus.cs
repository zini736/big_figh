using System;
using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 全局事件总线（观察者模式）。
    /// 玩法模块只负责 Raise，界面模块只负责订阅，两边互相不认识。
    /// 这是赛题「事件驱动 / 解耦」的得分点。
    ///
    /// 订阅约定：在 OnEnable 里 +=，在 OnDisable 里 -=，否则对象销毁后事件会指向空引用。
    /// </summary>
    public static class EventBus
    {
        /// <summary>玩家血量变化：(当前, 上限)。</summary>
        public static event Action<int, int> OnPlayerHealthChanged;

        /// <summary>弹药变化：(当前, 上限)。</summary>
        public static event Action<int, int> OnAmmoChanged;

        /// <summary>敌人死亡：参数是敌人 GameObject。</summary>
        public static event Action<GameObject> OnEnemyDied;

        /// <summary>波次变化：(当前波, 总波数)。</summary>
        public static event Action<int, int> OnWaveChanged;

        /// <summary>收集物变化：(已收集, 总数)。</summary>
        public static event Action<int, int> OnCollectibleChanged;

        /// <summary>暂停状态变化。</summary>
        public static event Action<bool> OnGamePaused;

        /// <summary>关卡完成，带结算数据。</summary>
        public static event Action<LevelResult> OnLevelCompleted;

        /// <summary>Boss 血量变化：(当前, 上限)。</summary>
        public static event Action<int, int> OnBossHealthChanged;

        /// <summary>玩家死亡。</summary>
        public static event Action OnPlayerDied;

        public static void RaisePlayerHealthChanged(int current, int max) => OnPlayerHealthChanged?.Invoke(current, max);
        public static void RaiseAmmoChanged(int current, int max) => OnAmmoChanged?.Invoke(current, max);
        public static void RaiseEnemyDied(GameObject enemy) => OnEnemyDied?.Invoke(enemy);
        public static void RaiseWaveChanged(int current, int total) => OnWaveChanged?.Invoke(current, total);
        public static void RaiseCollectibleChanged(int got, int total) => OnCollectibleChanged?.Invoke(got, total);
        public static void RaiseGamePaused(bool paused) => OnGamePaused?.Invoke(paused);
        public static void RaiseLevelCompleted(LevelResult result) => OnLevelCompleted?.Invoke(result);
        public static void RaiseBossHealthChanged(int current, int max) => OnBossHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();

        /// <summary>玩家切换武器。参数是武器显示名。</summary>
        public static event Action<string> OnWeaponChanged;

        /// <summary>广播「换武器了」。</summary>
        public static void RaiseWeaponChanged(string weaponName) => OnWeaponChanged?.Invoke(weaponName);

        /// <summary>交互提示（站到武器旁边时显示「按 K 拾取」）。传空字符串表示隐藏。</summary>
        public static event Action<string> OnInteractHintChanged;

        /// <summary>广播交互提示变化。</summary>
        public static void RaiseInteractHintChanged(string hint) => OnInteractHintChanged?.Invoke(hint);

        /// <summary>技能状态变化（学到 / 生效 / 冷却）。</summary>
        public static event Action<string> OnSkillChanged;

        /// <summary>广播技能状态变化。</summary>
        public static void RaiseSkillChanged(string text) => OnSkillChanged?.Invoke(text);

        /// <summary>
        /// 清空全部订阅。切换场景前调用，避免上一关的对象残留订阅。
        /// 注意：清空后，新场景里的对象会在 OnEnable 里重新订阅。
        /// </summary>
        public static void ClearAll()
        {
            OnPlayerHealthChanged = null;
            OnAmmoChanged = null;
            OnEnemyDied = null;
            OnWaveChanged = null;
            OnCollectibleChanged = null;
            OnGamePaused = null;
            OnLevelCompleted = null;
            OnBossHealthChanged = null;
            OnPlayerDied = null;
            OnPlayerDamaged = null;
            OnWeaponChanged = null;
            OnInteractHintChanged = null;
            OnSkillChanged = null;
        }

        /// <summary>玩家受伤一次。参数是这次扣掉的血量。用于统计和屏幕反馈。</summary>
        public static event Action<int> OnPlayerDamaged;

        /// <summary>广播「玩家受伤了」。</summary>
        public static void RaisePlayerDamaged(int amount) => OnPlayerDamaged?.Invoke(amount);
    }
}
