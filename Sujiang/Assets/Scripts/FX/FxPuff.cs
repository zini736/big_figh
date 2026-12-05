using Sujiang.Core;
using UnityEngine;

namespace Sujiang.FX
{
    /// <summary>
    /// 通用短命特效：出现 → 放大 → 淡出 → 自动回对象池。
    /// 火花、枪口火焰、小爆炸都用它，只是参数不同。
    /// 所有数值在 Inspector 里可调，不需要为每种特效单独写脚本。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class FxPuff : MonoBehaviour
    {
        [Header("持续时间（秒）")]
        [SerializeField] private float duration = 0.12f;

        [Header("起始缩放 → 结束缩放")]
        [SerializeField] private float startScale = 0.6f;
        [SerializeField] private float endScale = 1.4f;

        [Header("起始颜色 → 结束颜色")]
        [SerializeField] private Color startColor = Color.white;
        [SerializeField] private Color endColor = new Color(1f, 1f, 1f, 0f);

        private SpriteRenderer _renderer;
        private float _elapsed;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            // 从池里取出时重置，否则会带着上一次的残影
            _elapsed = 0f;
            Apply(0f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;

            float t = duration <= 0f ? 1f : Mathf.Clamp01(_elapsed / duration);
            Apply(t);

            if (t >= 1f) Despawn();
        }

        private void Apply(float t)
        {
            float scale = Mathf.Lerp(startScale, endScale, t);
            transform.localScale = new Vector3(scale, scale, 1f);

            if (_renderer != null) _renderer.color = Color.Lerp(startColor, endColor, t);
        }

        private void Despawn()
        {
            if (PoolManager.Instance != null) PoolManager.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }

        /// <summary>在指定位置生成一个特效实例（走对象池）。</summary>
        public static FxPuff Spawn(FxPuff prefab, Vector3 position)
        {
            if (prefab == null || PoolManager.Instance == null) return null;
            return PoolManager.Instance.Spawn(prefab, position);
        }
    }
}
