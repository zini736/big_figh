using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家技能：目前只有「时间减速」。
    /// 喝药水学会技能，按 L 释放，整个游戏（包括自己、敌人、子弹）减速若干秒。
    /// 技能按真实时间计时，所以减速期间冷却和持续时间不会被一起拖慢。
    /// </summary>
    public class PlayerSkills : MonoBehaviour
    {
        [Header("按键")]
        [KeyBind]
        [Tooltip("释放技能")]
        [SerializeField] private KeyCode castKey = KeyCode.L;

        [Header("时间减速")]
        [Tooltip("减速时的时间缩放。0.35 = 只剩 35% 速度。")]
        [SerializeField] private float slowScale = 0.35f;
        [Tooltip("持续多少真实秒。")]
        [SerializeField] private float slowDuration = 3f;
        [Tooltip("释放后冷却多少真实秒。")]
        [SerializeField] private float cooldown = 6f;

        private bool _hasTimeSlow;
        private bool _active;
        private float _activeTimer;
        private float _cooldownTimer;

        /// <summary>是否已经学会时间减速。</summary>
        public bool HasTimeSlow => _hasTimeSlow;

        /// <summary>时间减速是否正在生效。</summary>
        public bool IsSlowed => _active;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= dt;

                if (_cooldownTimer <= 0f && !_active) Notify("就绪");
            }

            if (_active)
            {
                _activeTimer -= dt;
                if (_activeTimer <= 0f) EndSlow();
            }

            if (!_hasTimeSlow || _active || _cooldownTimer > 0f) return;

            if (Input.GetKeyDown(castKey)) StartSlow();
        }

        /// <summary>学会时间减速（喝药水调用）。</summary>
        public void LearnTimeSlow()
        {
            if (_hasTimeSlow) return;

            _hasTimeSlow = true;
            _cooldownTimer = 0f;
            Notify("已获得");
        }

        private void StartSlow()
        {
            _active = true;
            _activeTimer = slowDuration;
            _cooldownTimer = cooldown;

            Time.timeScale = slowScale;
            Notify("生效中");
        }

        private void EndSlow()
        {
            _active = false;
            _activeTimer = 0f;

            // 暂停时不要覆盖成 1，暂停本身要的是 0
            bool paused = GameManager.Instance != null && GameManager.Instance.IsPaused;
            if (!paused) Time.timeScale = 1f;

            Notify("冷却 " + Mathf.CeilToInt(_cooldownTimer) + "s");
        }

        private void Notify(string state)
        {
            EventBus.RaiseSkillChanged("时间减速  " + state);
        }

        private void OnDisable()
        {
            if (!_active) return;

            _active = false;
            Time.timeScale = 1f;
        }
    }
}
