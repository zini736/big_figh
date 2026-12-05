using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 地面巡逻兵：来回巡逻，发现玩家后追击并射击。
    /// 平时左右来回走，走到悬崖边或撞墙就转身；玩家靠近就追上来贴身。
    /// 碰撞检测全用射线，不依赖 NavMesh。
    /// </summary>
    public class PatrolEnemy : EnemyBase
    {
        [Header("移动")]
        [SerializeField] private float patrolSpeed = 2f;
        [SerializeField] private float chaseSpeed = 3.6f;

        [Header("感知")]
        [Tooltip("多远之内能发现玩家。")]
        [SerializeField] private float detectRadius = 7f;
        [Tooltip("高度差超过这个值就不追（避免原地抽搐）。")]
        [SerializeField] private float verticalTolerance = 2.5f;

        [Header("环境")]
        [Tooltip("哪些层算地面/墙。留空会自动找 Ground 层。")]
        [SerializeField] private LayerMask groundLayer;

        [Header("转身")]
        [SerializeField] private float turnCooldown = 0.25f;

        private int _facing = -1;
        private float _turnTimer;
        private bool _chasing;

        protected override void Awake()
        {
            base.Awake();

            if (groundLayer.value == 0)
            {
                int ground = LayerMask.NameToLayer("Ground");
                groundLayer = ground >= 0 ? (1 << ground) : 1;
            }
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            if (IsKnockedBack) return;

            UpdateChaseState();

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            if (_chasing && player != null)
            {
                float dx = player.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.2f) _facing = dx > 0f ? 1 : -1;
            }
            else
            {
                CheckTurn();
            }

            float speed = _chasing ? chaseSpeed : patrolSpeed;
            Body.velocity = new Vector2(_facing * speed, Body.velocity.y);
        }

        private void UpdateChaseState()
        {
            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null)
            {
                _chasing = false;
                return;
            }

            Vector2 delta = (Vector2)player.position - (Vector2)transform.position;
            _chasing = delta.sqrMagnitude <= detectRadius * detectRadius
                       && Mathf.Abs(delta.y) <= verticalTolerance;
        }

        private void CheckTurn()
        {
            _turnTimer -= Time.fixedDeltaTime;
            if (_turnTimer > 0f) return;

            // 前方脚下有没有地
            Vector2 feet = (Vector2)transform.position + new Vector2(0f, -0.5f);
            Vector2 front = feet + new Vector2(_facing * 0.55f, 0f);
            bool groundAhead = Physics2D.Raycast(front, Vector2.down, 0.9f, groundLayer);

            // 前方有没有墙
            bool wallAhead = Physics2D.Raycast((Vector2)transform.position, new Vector2(_facing, 0f), 0.6f, groundLayer);

            if (!groundAhead || wallAhead)
            {
                _facing = -_facing;
                _turnTimer = turnCooldown;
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.5f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);
        }
    }
}
