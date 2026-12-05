using Sujiang.Core;
using UnityEngine;

namespace Sujiang.World
{
    /// <summary>
    /// 关卡流程：计时、统计受伤、判定通关、生成结算数据。
    /// 一关一个，挂在场景里。终点触发 Complete() 就会走结算。
    /// </summary>
    public class LevelFlow : MonoBehaviour
    {
        /// <summary>当前关卡的单例（切场景会换）。</summary>
        public static LevelFlow Instance { get; private set; }

        [Header("关卡")]
        [Tooltip("关卡序号，1 起。")]
        [SerializeField] private int levelIndex = 1;

        [Header("计时")]
        [SerializeField] private bool countTime = true;

        /// <summary>本关已用时间（秒）。</summary>
        public float Elapsed { get; private set; }

        /// <summary>本关累计受到的总伤害。</summary>
        public int DamageTaken { get; private set; }

        /// <summary>是否已通关。</summary>
        public bool IsCompleted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            Elapsed = 0f;
            DamageTaken = 0;
            IsCompleted = false;
        }

        private void OnEnable()
        {
            EventBus.OnPlayerDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            EventBus.OnPlayerDamaged -= HandlePlayerDamaged;
        }

        private void HandlePlayerDamaged(int amount)
        {
            if (IsCompleted) return;
            DamageTaken += Mathf.Max(1, amount);
        }

        private void Update()
        {
            if (!countTime || IsCompleted) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            Elapsed += Time.deltaTime;
        }

        /// <summary>通关。由终点触发。</summary>
        public void Complete()
        {
            if (IsCompleted) return;

            IsCompleted = true;

            LevelResult result = new LevelResult
            {
                LevelIndex = levelIndex,
                TimeUsed = Elapsed,
                CollectiblesGot = 0,
                CollectiblesTotal = 0,
                DamageTaken = DamageTaken,
                Stars = CalculateStars()
            };

            SaveSystem.SetBestStars(levelIndex, result.Stars);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("clear");

            EventBus.RaiseLevelCompleted(result);
        }

        private int CalculateStars()
        {
            // 没受伤 3 星，轻伤 2 星，重伤 1 星
            if (DamageTaken <= 0) return 3;
            if (DamageTaken <= 2) return 2;
            return 1;
        }
    }
}
