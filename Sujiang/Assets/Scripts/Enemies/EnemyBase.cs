using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.FX;
using Sujiang.Player;
using UnityEngine;

namespace Sujiang.Enemies
{
    /// <summary>
    /// 敌人基类：血量、受伤、受击变色、击退、死亡反馈。
    /// 具体怎么走、怎么打人，交给子类实现。
    /// 实现了 IDamageable，子弹打中会自动调到这里。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("血量")]
        [SerializeField] protected int maxHp = 3;

        [Header("接触伤害")]
        [Tooltip("碰到玩家时造成几点伤害。")]
        [SerializeField] protected int contactDamage = 1;

        [Header("受击")]
        [Tooltip("被打中时被推开多快。")]
        [SerializeField] protected float knockbackForce = 5f;
        [Tooltip("被推开后多久不受自己控制。")]
        [SerializeField] protected float knockbackDuration = 0.15f;
        [Tooltip("被打中时的染色。")]
        [SerializeField] protected Color hitTint = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] protected float tintDuration = 0.09f;

        [Header("特效")]
        [SerializeField] protected FxPuff hitSparkPrefab;
        [SerializeField] protected FxPuff deathFxPrefab;

        [Header("武器掉落")]
        [Tooltip("死亡时可能掉落的武器，留空表示不掉。")]
        [SerializeField] protected WeaponDefinition[] dropWeapons;
        [Tooltip("掉落概率，0~1。")]
        [SerializeField] protected float dropChance = 0.25f;
        [Tooltip("掉出来的拾取物预制体。")]
        [SerializeField] protected GameObject weaponPickupPrefab;

        protected Rigidbody2D Body;
        protected SpriteRenderer Sprite;

        private Color _baseColor = Color.white;
        private float _tintTimer;
        private float _knockbackTimer;
        private bool _dead;

        /// <summary>最大血量。</summary>
        public int MaxHp => maxHp;

        /// <summary>当前血量。</summary>
        public int CurrentHp { get; protected set; }

        /// <summary>是否已死亡。</summary>
        public bool IsDead => _dead;

        /// <summary>是否正处于被击退状态（此时不接受自身移动控制）。</summary>
        public bool IsKnockedBack => _knockbackTimer > 0f;

        /// <summary>接触伤害。</summary>
        public int ContactDamage => contactDamage;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Sprite = GetComponentInChildren<SpriteRenderer>();
            if (Sprite != null) _baseColor = Sprite.color;
            CurrentHp = maxHp;

            if (Body != null)
            {
                // 敌人也不许休眠：休眠后设置速度唤不醒，表现就是「站着不动」
                Body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            }
        }

        protected virtual void OnEnable()
        {
            // 从对象池取出时重置，避免带着上一次的死亡状态
            _dead = false;
            CurrentHp = maxHp;
            _tintTimer = 0f;
            _knockbackTimer = 0f;
            if (Sprite != null) Sprite.color = _baseColor;
        }

        /// <summary>受到伤害。</summary>
        public virtual void TakeDamage(int amount, Vector2 hitPoint, Vector2 hitNormal)
        {
            if (_dead) return;

            CurrentHp -= Mathf.Max(1, amount);

            _tintTimer = tintDuration;
            if (Sprite != null) Sprite.color = hitTint;

            if (hitSparkPrefab != null) FxPuff.Spawn(hitSparkPrefab, hitPoint);

            // 沿命中法线往外推（法线指向子弹来向，也就是"被打退"的方向）
            Vector2 dir = hitNormal.sqrMagnitude > 0.0001f ? hitNormal.normalized : Vector2.up;
            _knockbackTimer = knockbackDuration;

            if (Body != null)
            {
                Body.velocity = new Vector2(dir.x * knockbackForce, Mathf.Max(Body.velocity.y, dir.y * knockbackForce));
            }

            if (CurrentHp <= 0) Die(hitPoint);
        }

        protected virtual void Update()
        {
            if (_tintTimer > 0f)
            {
                _tintTimer -= Time.deltaTime;
                if (_tintTimer <= 0f && Sprite != null) Sprite.color = _baseColor;
            }

            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= Time.deltaTime;
            }
        }

        /// <summary>死亡。</summary>
        protected virtual void Die(Vector2 deathPoint)
        {
            _dead = true;

            EventBus.RaiseEnemyDied(gameObject);

            if (deathFxPrefab != null) FxPuff.Spawn(deathFxPrefab, transform.position);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("enemy_die", transform.position);

            TryDropWeapon();

            Despawn();
        }

        /// <summary>死亡时按概率掉一把武器。</summary>
        protected void TryDropWeapon()
        {
            if (dropWeapons == null || dropWeapons.Length == 0) return;
            if (weaponPickupPrefab == null) return;
            if (Random.value > dropChance) return;

            WeaponDefinition picked = dropWeapons[Random.Range(0, dropWeapons.Length)];
            if (picked == null) return;

            // 掉落物数量极少，直接用 Instantiate 就够了，不占对象池
            GameObject go = Instantiate(weaponPickupPrefab, transform.position, Quaternion.identity);

            WeaponPickup pickup = go.GetComponent<WeaponPickup>();
            if (pickup != null) pickup.SetWeapon(picked);
        }

        /// <summary>回收：有对象池就回池，没有就直接销毁。</summary>
        protected void Despawn()
        {
            if (PoolManager.Instance != null) PoolManager.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
