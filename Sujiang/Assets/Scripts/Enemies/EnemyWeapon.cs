using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.FX;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 敌人武器：在射程内、且中间没有遮挡时，朝玩家开火。
    /// 挂在任意敌人身上就能让它变成远程单位，不需要改敌人的移动逻辑。
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public class EnemyWeapon : MonoBehaviour
    {
        /// <summary>瞄准方式。</summary>
        public enum AimMode
        {
            /// <summary>直接瞄准玩家。</summary>
            DirectAtPlayer,
            /// <summary>水平朝玩家所在的那一侧。</summary>
            Horizontal,
            /// <summary>固定方向。</summary>
            FixedDirection
        }

        [Header("弹药")]
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private int damage = 1;
        [SerializeField] private float bulletSpeed = 14f;

        [Header("开火条件")]
        [Tooltip("射程（世界单位）。")]
        [SerializeField] private float fireRange = 9f;
        [Tooltip("两发间隔（秒）。")]
        [SerializeField] private float fireInterval = 1.5f;
        [Tooltip("刚生成时先等这么久再开第一枪，给玩家反应时间。")]
        [SerializeField] private float firstShotDelay = 0.9f;
        [Tooltip("中间被地形挡住就不开火。")]
        [SerializeField] private bool requireLineOfSight = true;

        [Header("连发与休整")]
        [Tooltip("一次连续开火最多持续多少秒。到点强制停火。")]
        [SerializeField] private float burstDuration = 2.5f;
        [Tooltip("停火多少秒之后才会重新开火。")]
        [SerializeField] private float restDuration = 1.8f;

        [Header("遮挡")]
        [SerializeField] private LayerMask obstacleMask;

        [Header("瞄准")]
        [Tooltip("DirectAtPlayer = 直接瞄玩家；Horizontal = 水平朝玩家那侧；FixedDirection = 固定方向。")]
        [SerializeField] private AimMode aimMode = AimMode.DirectAtPlayer;

        [Tooltip("AimMode 选 FixedDirection 时用的方向。")]
        [SerializeField] private Vector2 fixedDirection = new Vector2(-1f, 0f);

        [Tooltip("在基础方向上再旋转多少度。正数逆时针，负数顺时针。")]
        [SerializeField] private float aimAngleOffset = 0f;

        [Tooltip("随机散布角度（度）。0 = 完全精准，8 = 手抖，20 = 散弹枪。")]
        [SerializeField] private float spreadAngle = 0f;

        [Header("表现")]
        [SerializeField] private Vector2 muzzleOffset = new Vector2(0f, 0.15f);
        [SerializeField] private FxPuff muzzleFlashPrefab = default;

        private EnemyBase _enemy;
        private float _cooldown;
        private float _delay;
        private float _burstTimer;
        private float _restTimer;

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();

            if (obstacleMask.value == 0)
            {
                int ground = LayerMask.NameToLayer("Ground");
                if (ground >= 0) obstacleMask = 1 << ground;
            }

            ResetWeaponState();
        }

        private void OnEnable()
        {
            // 从池里取出时重新计时
            ResetWeaponState();
        }

        private void ResetWeaponState()
        {
            _cooldown = 0f;
            _delay = firstShotDelay;
            _burstTimer = 0f;
            _restTimer = 0f;
        }

        private void Update()
        {
            if (_enemy == null || _enemy.IsDead || bulletPrefab == null) return;

            float dt = Time.deltaTime;

            if (_cooldown > 0f) _cooldown -= dt;

            // 起手延迟
            if (_delay > 0f)
            {
                _delay -= dt;
                return;
            }

            // 休整中：什么都不做，等计时结束
            if (_restTimer > 0f)
            {
                _restTimer -= dt;
                return;
            }

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            Vector2 from = (Vector2)transform.position + muzzleOffset;
            Vector2 target = player != null
                ? (Vector2)player.position + Vector2.up * 0.2f
                : Vector2.zero;

            bool canAttack = player != null
                             && (target - from).sqrMagnitude <= fireRange * fireRange
                             && (!requireLineOfSight || HasLineOfSight(from, target));

            // 打不着（超距/被挡/没玩家）：连发计时归零，下次重新蓄力
            if (!canAttack)
            {
                _burstTimer = 0f;
                return;
            }

            // 连发计时
            _burstTimer += dt;

            if (_burstTimer >= burstDuration)
            {
                _burstTimer = 0f;
                _restTimer = restDuration;
                return;
            }

            if (_cooldown > 0f) return;

            _cooldown = fireInterval;
            Fire(from, target);
        }

        private bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < 0.0001f) return true;

            RaycastHit2D hit = Physics2D.Raycast(from, delta.normalized, delta.magnitude, obstacleMask);
            return hit.collider == null;
        }

        private void Fire(Vector2 from, Vector2 target)
        {
            Vector2 direction = GetAimDirection(from, target);

            Bullet bullet = PoolManager.Instance != null
                ? PoolManager.Instance.Spawn(bulletPrefab, from, Quaternion.identity)
                : Instantiate(bulletPrefab, from, Quaternion.identity);

            if (bullet == null) return;

            bullet.Launch(direction, bulletSpeed, damage);

            if (muzzleFlashPrefab != null) FxPuff.Spawn(muzzleFlashPrefab, from);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("enemy_shoot", from);
        }

        /// <summary>按当前瞄准方式算出这一枪的方向。</summary>
        private Vector2 GetAimDirection(Vector2 from, Vector2 target)
        {
            Vector2 direction;

            switch (aimMode)
            {
                case AimMode.Horizontal:
                {
                    float sign = Mathf.Sign(target.x - from.x);
                    if (Mathf.Approximately(sign, 0f)) sign = 1f;
                    direction = new Vector2(sign, 0f);
                    break;
                }

                case AimMode.FixedDirection:
                {
                    direction = fixedDirection.sqrMagnitude > 0.0001f
                        ? fixedDirection.normalized
                        : Vector2.left;
                    break;
                }

                default:
                {
                    Vector2 delta = target - from;
                    direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.left;
                    break;
                }
            }

            if (Mathf.Abs(aimAngleOffset) > 0.01f)
            {
                direction = Rotate(direction, aimAngleOffset);
            }

            if (spreadAngle > 0.01f)
            {
                direction = Rotate(direction, Random.Range(-spreadAngle, spreadAngle));
            }

            return direction;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.6f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, fireRange);
        }
    }
}
