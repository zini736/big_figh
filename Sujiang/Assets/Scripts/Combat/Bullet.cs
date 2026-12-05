using Sujiang.Core;
using Sujiang.FX;
using UnityEngine;

namespace Sujiang.Combat
{
    /// <summary>
    /// 子弹：按固定方向直线飞行，每帧用射线检测前面一段距离有没有撞到东西。
    /// 用射线而不是刚体，是为了高速子弹不会穿模，同时开销更小。
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        [Header("能打中哪些层")]
        [SerializeField] private LayerMask hitLayers;

        [Header("命中特效")]
        [SerializeField] private FxPuff hitSparkPrefab;

        [Header("寿命（秒）")]
        [SerializeField] private float lifetime = 2f;

        [Header("能穿透几个目标")]
        [SerializeField] private int maxHits = 1;

        [Header("弹道抖动")]
        [Tooltip("上下摆动幅度（单位/秒）。0 = 完全直线。")]
        [SerializeField] private float waveAmplitude = 1.1f;

        [Tooltip("每秒摆动几个来回。")]
        [SerializeField] private float waveFrequency = 2.4f;

        [Tooltip("额外的随机上下漂移强度。")]
        [SerializeField] private float randomDrift = 0.6f;

        private Vector2 _direction = Vector2.right;
        private float _speed = 20f;
        private int _damage = 1;
        private float _life;
        private int _hitsLeft;

        private float _wavePhase;
        private float _currentRandomDrift;

        private void OnEnable()
        {
            _life = lifetime;
            _hitsLeft = maxHits;
        }

        /// <summary>发射。方向会被归一化。</summary>
        public void Launch(Vector3 direction, float speed, int damage)
        {
            _direction = ((Vector2)direction).normalized;
            if (_direction.sqrMagnitude < 0.01f) _direction = Vector2.right;

            _speed = speed;
            _damage = damage;
            _life = lifetime;
            _hitsLeft = maxHits;
            _wavePhase = 0f;
            _currentRandomDrift = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            _life -= dt;
            if (_life <= 0f)
            {
                Despawn();
                return;
            }

            // 基础速度沿发射方向，再叠一层上下摆动 + 随机漂移，让它不老实走直线
            Vector2 velocity = _direction * _speed;

            if (waveAmplitude > 0.001f || randomDrift > 0.001f)
            {
                _wavePhase += dt * waveFrequency * Mathf.PI * 2f;

                float targetDrift = Random.Range(-1f, 1f) * randomDrift;
                _currentRandomDrift = Mathf.Lerp(_currentRandomDrift, targetDrift, dt * 8f);

                velocity.y += Mathf.Sin(_wavePhase) * waveAmplitude + _currentRandomDrift;
            }

            Vector2 delta = velocity * dt;
            float distance = delta.magnitude;

            if (distance <= 0.0001f) return;

            Vector2 origin = transform.position;

            RaycastHit2D hit = Physics2D.Raycast(origin, delta / distance, distance, hitLayers);
            if (hit.collider != null)
            {
                OnHit(hit);
                return;
            }

            transform.position = origin + delta;
        }

        private void OnHit(RaycastHit2D hit)
        {
            if (hitSparkPrefab != null)
            {
                // 沿着法线往外推一点，免得火花被埋在墙里
                Vector3 sparkPos = hit.point + hit.normal * 0.05f;
                FxPuff.Spawn(hitSparkPrefab, sparkPos);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("hit", hit.point);

            IDamageable damageable = hit.collider.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(_damage, hit.point, hit.normal);
            }

            _hitsLeft--;
            if (_hitsLeft <= 0) Despawn();
        }

        private void Despawn()
        {
            if (PoolManager.Instance != null) PoolManager.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
