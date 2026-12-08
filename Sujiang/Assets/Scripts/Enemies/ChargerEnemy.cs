using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 冲锋兵：慢速巡逻，发现玩家先蓄力（闪红），然后高速直线冲撞。
    /// 冲到墙会撞晕一段时间，是它的破绽。
    /// </summary>
    public class ChargerEnemy : EnemyBase
    {
        private enum ChargerState
        {
            Patrol,
            Windup,
            Charge,
            Stunned
        }

        [Header("巡逻")]
        [SerializeField] private float patrolSpeed = 1.6f;

        [Header("冲锋")]
        [Tooltip("多远开始蓄力。")]
        [SerializeField] private float detectRadius = 8f;
        [Tooltip("高度差太大就不冲了。")]
        [SerializeField] private float verticalTolerance = 2f;
        [SerializeField] private float windupTime = 0.45f;
        [SerializeField] private float chargeSpeed = 10f;
        [Tooltip("最长冲多久，超时自动停下。")]
        [SerializeField] private float chargeDuration = 1.6f;
        [Tooltip("撞墙后眩晕时长。")]
        [SerializeField] private float stunTime = 1f;

        [Header("环境")]
        [SerializeField] private LayerMask groundLayer;

        private ChargerState _state = ChargerState.Patrol;
        private int _facing = -1;
        private float _turnTimer;
        private float _stateTimer;
        private int _chargeDir = 1;

        private Vector2 _lastStuckCheck;
        private float _stuckTimer;

        protected override void Awake()
        {
            base.Awake();

            if (groundLayer.value == 0)
            {
                int ground = LayerMask.NameToLayer("Ground");
                groundLayer = ground >= 0 ? (1 << ground) : 1;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _state = ChargerState.Patrol;
            _stateTimer = 0f;
        }

        private void FixedUpdate()
        {
            if (IsDead || IsKnockedBack || Body == null) return;

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            switch (_state)
            {
                case ChargerState.Patrol:
                    UpdatePatrol(player);
                    break;
                case ChargerState.Windup:
                    UpdateWindup();
                    break;
                case ChargerState.Charge:
                    UpdateCharge();
                    break;
                case ChargerState.Stunned:
                    UpdateStunned();
                    break;
            }
        }

        private void UpdatePatrol(Transform player)
        {
            _turnTimer -= Time.fixedDeltaTime;

            Body.velocity = new Vector2(_facing * patrolSpeed, Body.velocity.y);

            // 卡住检测：一直在给速度但位置几乎不动，说明被地形卡住了，掉头
            if (Vector2.Distance(transform.position, _lastStuckCheck) < 0.02f)
            {
                _stuckTimer += Time.fixedDeltaTime;

                if (_stuckTimer > 0.6f)
                {
                    _facing = -_facing;
                    _turnTimer = 0.3f;
                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = 0f;
                _lastStuckCheck = transform.position;
            }

            if (_turnTimer <= 0f)
            {
                Vector2 feet = (Vector2)transform.position + new Vector2(0f, -0.5f);
                Vector2 front = feet + new Vector2(_facing * 0.55f, 0f);

                bool groundAhead = Physics2D.Raycast(front, Vector2.down, 0.9f, groundLayer);
                bool wallAhead = Physics2D.Raycast((Vector2)transform.position, new Vector2(_facing, 0f), 0.6f, groundLayer);

                if (!groundAhead || wallAhead)
                {
                    _facing = -_facing;
                    _turnTimer = 0.25f;
                }
            }

            if (player == null) return;

            Vector2 delta = (Vector2)player.position - (Vector2)transform.position;
            if (delta.sqrMagnitude > detectRadius * detectRadius) return;
            if (Mathf.Abs(delta.y) > verticalTolerance) return;

            _chargeDir = delta.x >= 0f ? 1 : -1;
            _facing = _chargeDir;
            _state = ChargerState.Windup;
            _stateTimer = windupTime;
        }

        private void UpdateWindup()
        {
            Body.velocity = new Vector2(0f, Body.velocity.y);
            _stateTimer -= Time.fixedDeltaTime;

            if (Sprite != null)
            {
                float t = Mathf.PingPong(Time.time * 12f, 1f);
                Sprite.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.2f, 1f), t);
            }

            if (_stateTimer <= 0f)
            {
                if (Sprite != null) Sprite.color = Color.white;
                _state = ChargerState.Charge;
                _stateTimer = chargeDuration;
            }
        }

        private void UpdateCharge()
        {
            _stateTimer -= Time.fixedDeltaTime;
            Body.velocity = new Vector2(_chargeDir * chargeSpeed, Body.velocity.y);

            // 撞墙 → 晕
            RaycastHit2D wall = Physics2D.Raycast((Vector2)transform.position, new Vector2(_chargeDir, 0f), 0.55f, groundLayer);
            if (wall.collider != null || _stateTimer <= 0f)
            {
                EnterStun();
            }
        }

        private void UpdateStunned()
        {
            _stateTimer -= Time.fixedDeltaTime;
            Body.velocity = new Vector2(0f, Body.velocity.y);

            // 眩晕期间闪灰，方便看出破绽
            if (Sprite != null)
            {
                float t = Mathf.PingPong(Time.time * 8f, 1f);
                Sprite.color = Color.Lerp(Color.white, new Color(0.65f, 0.65f, 0.65f, 1f), t);
            }

            if (_stateTimer <= 0f)
            {
                if (Sprite != null) Sprite.color = Color.white;
                _state = ChargerState.Patrol;
                _turnTimer = 0f;
            }
        }

        private void EnterStun()
        {
            _state = ChargerState.Stunned;
            _stateTimer = stunTime;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsDead) return;
            if (_state != ChargerState.Charge) return;

            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0 && collision.gameObject.layer == ground) EnterStun();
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);
        }
    }
}
