using Sujiang.Core;
using Sujiang.FX;
using Sujiang.World;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 自爆兵：发现玩家就冲过来，贴近后点燃引信爆炸。
    /// 被打死也会爆炸，所以不能贴脸打。
    /// </summary>
    public class BomberEnemy : EnemyBase
    {
        [Header("移动")]
        [SerializeField] private float chaseSpeed = 4.5f;
        [Tooltip("多远开始追。")]
        [SerializeField] private float detectRadius = 9f;

        [Header("爆炸")]
        [Tooltip("进到多近开始点引信。")]
        [SerializeField] private float igniteRadius = 1.4f;
        [Tooltip("引信时长（秒），给玩家逃跑的时间。")]
        [SerializeField] private float fuseTime = 0.5f;
        [SerializeField] private float explodeRadius = 2f;
        [SerializeField] private int explodeDamage = 2;
        [SerializeField] private FxPuff explodeFxPrefab;

        private bool _ignited;
        private float _fuseTimer;
        private float _pulse;

        protected override void OnEnable()
        {
            base.OnEnable();
            _ignited = false;
            _fuseTimer = 0f;
            _pulse = 0f;
        }

        private void FixedUpdate()
        {
            if (IsDead || IsKnockedBack || Body == null) return;

            if (_ignited)
            {
                Body.velocity = new Vector2(0f, Body.velocity.y);
                return;
            }

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null)
            {
                Body.velocity = new Vector2(0f, Body.velocity.y);
                return;
            }

            Vector2 delta = (Vector2)player.position - (Vector2)transform.position;

            // 离得远也慢慢摸过来，不然看起来像不会动的摆设
            if (delta.sqrMagnitude > detectRadius * detectRadius)
            {
                float farDir = Mathf.Sign(delta.x);
                if (Mathf.Approximately(farDir, 0f)) farDir = 1f;

                Body.velocity = new Vector2(farDir * chaseSpeed * 0.45f, Body.velocity.y);
                return;
            }

            if (delta.magnitude <= igniteRadius)
            {
                Ignite();
                return;
            }

            float dir = Mathf.Sign(delta.x);
            if (Mathf.Approximately(dir, 0f)) dir = 1f;

            Body.velocity = new Vector2(dir * chaseSpeed, Body.velocity.y);
        }

        protected override void Update()
        {
            base.Update();

            if (IsDead || !_ignited) return;

            _fuseTimer -= Time.deltaTime;
            _pulse += Time.deltaTime * 20f;

            if (Sprite != null)
            {
                float t = (Mathf.Sin(_pulse) + 1f) * 0.5f;
                Sprite.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.15f, 1f), t);
            }

            if (_fuseTimer <= 0f) ExplodeAndDie();
        }

        private void Ignite()
        {
            if (_ignited) return;
            _ignited = true;
            _fuseTimer = fuseTime;
        }

        /// <summary>被子弹打死时也会炸。</summary>
        protected override void Die(Vector2 deathPoint)
        {
            Explode();
            base.Die(deathPoint);
        }

        private void ExplodeAndDie()
        {
            if (IsDead) return;
            Explode();
            base.Die(transform.position);
        }

        private void Explode()
        {
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(transform.position, explodeRadius);

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D other = overlaps[i];
                if (other == null) continue;
                if (other.gameObject == gameObject) continue;

                IDamageable target = other.GetComponent<IDamageable>();
                if (target == null) continue;

                Vector2 direction = (Vector2)other.bounds.center - (Vector2)transform.position;
                if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

                target.TakeDamage(explodeDamage, transform.position, direction.normalized);
            }

            if (explodeFxPrefab != null) FxPuff.Spawn(explodeFxPrefab, transform.position);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.22f, 0.45f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);

            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, igniteRadius);
        }
    }
}
