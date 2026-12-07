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
        [Tooltip("上下摆动的幅度，单位是格（1 = 一个瓦片）。0.5 表示上下各半格。")]
        [SerializeField] private float waveAmplitude = 0.45f;

        [Tooltip("每秒摆动几个来回。")]
        [SerializeField] private float waveFrequency = 1.5f;

        [Tooltip("额外的随机上下漂移（单位/秒），让弹道不那么规律。")]
        [SerializeField] private float randomDrift = 0.25f;

        [Header("爆炸")]
        [Tooltip("大于 0 时，命中会产生范围伤害（火箭弹用）。")]
        [SerializeField] private float explosionRadius = 0f;
        [Tooltip("爆炸能伤到哪些层。留空则沿用上面的命中层。火箭弹要勾上 Player 才有自伤。")]
        [SerializeField] private LayerMask explosionLayers;
        [SerializeField] private FxPuff explosionFxPrefab;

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

            // 每发子弹从正弦波的不同相位出发，连续几枪就会落在不同高度，
            // 而不是每一枪都从同一个高度开始、贴着墙走。
            _wavePhase = Random.Range(0f, Mathf.PI * 2f);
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

                // 位移 = 振幅 × sin(相位)，所以速度取导数：振幅 × 2π × 频率 × cos(相位)
                float verticalSpeed = Mathf.Cos(_wavePhase) * waveAmplitude * waveFrequency * Mathf.PI * 2f;

                // 保险：垂直速度不许超过水平速度的一半，否则子弹会斜着飞天上去
                float limit = _speed * 0.5f;
                verticalSpeed = Mathf.Clamp(verticalSpeed, -limit, limit);

                velocity.y += verticalSpeed + _currentRandomDrift;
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

            if (explosionRadius > 0.01f)
            {
                Explode(hit.point);
            }
            else
            {
                IDamageable damageable = hit.collider.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(_damage, hit.point, hit.normal);
                }
            }

            _hitsLeft--;
            if (_hitsLeft <= 0) Despawn();
        }

        /// <summary>范围伤害：把半径内所有可受伤目标打一遍。</summary>
        private void Explode(Vector2 center)
        {
            LayerMask mask = explosionLayers.value != 0 ? explosionLayers : hitLayers;
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(center, explosionRadius, mask);

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D other = overlaps[i];
                if (other == null) continue;

                IDamageable damageable = other.GetComponent<IDamageable>();
                if (damageable == null) continue;

                Vector2 direction = (Vector2)other.bounds.center - center;
                if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

                damageable.TakeDamage(_damage, center, direction.normalized);
            }

            if (explosionFxPrefab != null) FxPuff.Spawn(explosionFxPrefab, center);

            if (Sujiang.World.CameraRig.Instance != null)
            {
                Sujiang.World.CameraRig.Instance.Shake(0.18f, 0.35f);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("hit", center);
        }

        private void Despawn()
        {
            if (PoolManager.Instance != null) PoolManager.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
