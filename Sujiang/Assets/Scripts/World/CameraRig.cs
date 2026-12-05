using UnityEngine;

namespace Sujiang.World
{
    /// <summary>
    /// 相机跟随：平滑追踪目标 + 前瞻 + 受击震屏。
    /// 震屏是叠加在跟随结果上的偏移，不会污染跟随的平滑状态。
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static CameraRig Instance { get; private set; }

        [Header("跟随")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
        [SerializeField] private float smoothTime = 0.12f;
        [SerializeField] private float lookAhead = 1.5f;

        [Header("震屏")]
        [SerializeField] private float shakeDecay = 8f;

        private Vector3 _velocity;
        private Vector3 _basePosition;
        private float _shakeStrength;
        private float _shakeTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _basePosition = transform.position;
        }

        /// <summary>设置跟随目标。</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        /// <summary>触发震屏。</summary>
        public void Shake(float duration, float strength)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // 跟随：目标位置 + 偏移 + 朝向前瞻
            Vector3 desired = new Vector3(
                target.position.x + offset.x + lookAhead,
                target.position.y + offset.y,
                _basePosition.z);

            _basePosition = Vector3.SmoothDamp(_basePosition, desired, ref _velocity, smoothTime);

            // 震屏：独立衰减，只作为偏移叠加
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                _shakeStrength = Mathf.MoveTowards(_shakeStrength, 0f, shakeDecay * Time.unscaledDeltaTime);
            }

            Vector3 shake = Vector3.zero;
            if (_shakeStrength > 0f)
            {
                shake = new Vector3(
                    Random.Range(-_shakeStrength, _shakeStrength),
                    Random.Range(-_shakeStrength, _shakeStrength),
                    0f);
            }

            transform.position = _basePosition + shake;
        }
    }
}
