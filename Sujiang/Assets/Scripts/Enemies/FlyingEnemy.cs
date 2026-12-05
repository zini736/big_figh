using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 飞行敌人：在空中游荡，玩家靠近后俯冲，撞到地形会眩晕。
    /// </summary>
    public class FlyingEnemy : EnemyBase
    {
        private enum FlyingState
        {
            Wander,
            Dive,
            Stunned
        }

        [Header("游荡")]
        [Tooltip("游荡时最大移动速度。")]
        [SerializeField] private float wanderSpeed = 2.5f;
        [Tooltip("围绕出生点左右飘动的半径。")]
        [SerializeField] private float patrolRadius = 3f;
        [Tooltip("上下起伏的高度。")]
        [SerializeField] private float waveAmplitude = 1.2f;
        [Tooltip("上下起伏的节奏。")]
        [SerializeField] private float waveFrequency = 0.7f;

        [Header("俯冲")]
        [Tooltip("多远发现玩家。")]
        [SerializeField] private float detectRadius = 7f;
        [SerializeField] private float diveSpeed = 9f;
        [Tooltip("俯冲最长持续多久，超时就放弃回到巡逻。")]
        [SerializeField] private float diveDuration = 3f;

        [Header("眩晕")]
        [SerializeField] private float stunDuration = 1.2f;
        [Tooltip("眩晕时缓慢下沉的速度。")]
        [SerializeField] private float stunSinkSpeed = 1.2f;

        private FlyingState _state = FlyingState.Wander;
        private Vector2 _home;
        private float _time;
        private float _stateTimer;

        protected override void Awake()
        {
            base.Awake();

            _home = transform.position;

            if (Body != null)
            {
                Body.gravityScale = 0f;
                Body.freezeRotation = true;
                Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            _state = FlyingState.Wander;
            _home = transform.position;
            _time = 0f;
            _stateTimer = 0f;
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            if (IsKnockedBack) return;
            if (Body == null) return;

            _time += Time.fixedDeltaTime;

            switch (_state)
            {
                case FlyingState.Wander:
                    UpdateWander();
                    break;

                case FlyingState.Dive:
                    UpdateDive();
                    break;

                case FlyingState.Stunned:
                    UpdateStunned();
                    break;
            }
        }

        private void UpdateWander()
        {
            Vector2 target = new Vector2(
                _home.x + Mathf.Sin(_time * 0.7f) * patrolRadius,
                _home.y + Mathf.Sin(_time * waveFrequency * Mathf.PI * 2f) * waveAmplitude);

            Vector2 delta = target - (Vector2)transform.position;
            Body.velocity = Vector2.ClampMagnitude(delta * 3f, wanderSpeed);

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;

            float sqrDistance = ((Vector2)player.position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDistance <= detectRadius * detectRadius)
            {
                _state = FlyingState.Dive;
                _stateTimer = 0f;
            }
        }

        private void UpdateDive()
        {
            _stateTimer += Time.fixedDeltaTime;

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            if (player == null || _stateTimer > diveDuration)
            {
                _state = FlyingState.Wander;
                return;
            }

            Vector2 direction = ((Vector2)player.position - (Vector2)transform.position).normalized;
            Body.velocity = direction * diveSpeed;
        }

        private void UpdateStunned()
        {
            _stateTimer -= Time.fixedDeltaTime;
            Body.velocity = new Vector2(0f, -stunSinkSpeed);

            if (_stateTimer <= 0f)
            {
                _state = FlyingState.Wander;
                _time = 0f;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsDead) return;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) return;

            // 俯冲撞墙 → 眩晕，给玩家反击窗口
            if (collision.gameObject.layer == groundLayer && _state == FlyingState.Dive)
            {
                Stun();
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (IsDead) return;
            if (!collision.collider.CompareTag("Player")) return;

            IDamageable target = collision.collider.GetComponent<IDamageable>();
            if (target == null) return;

            Vector2 push = (Vector2)collision.transform.position - (Vector2)transform.position;
            if (push.sqrMagnitude < 0.0001f) push = Vector2.up;

            Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;

            target.TakeDamage(ContactDamage, point, push.normalized);
        }

        private void Stun()
        {
            _state = FlyingState.Stunned;
            _stateTimer = stunDuration;

            if (Body != null) Body.velocity = Vector2.zero;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.9f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);

            Gizmos.color = new Color(0.6f, 0.9f, 1f, 0.25f);
            Gizmos.DrawWireSphere(Application.isPlaying ? (Vector3)_home : transform.position, patrolRadius);
        }
    }
}
