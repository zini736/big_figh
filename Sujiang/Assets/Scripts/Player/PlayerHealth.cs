using System.Collections;
using Sujiang.Core;
using Sujiang.FX;
using Sujiang.World;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家血量：受伤、无敌帧、击退、闪烁、死亡重生。
    /// 实现了 IDamageable，敌人碰到时会调到这里。
    /// 血量变化通过 EventBus 广播，UI 以后自己订阅，不需要知道玩家在哪。
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("血量")]
        [SerializeField] private int maxHealth = 3;

        [Header("受伤")]
        [Tooltip("受伤后多久无敌，防止被连续贴死。")]
        [SerializeField] private float invincibleDuration = 1.2f;
        [SerializeField] private float knockbackForce = 7f;
        [SerializeField] private float knockbackLift = 5f;
        [SerializeField] private float deathRespawnDelay = 1f;

        [Header("闪烁")]
        [SerializeField] private float blinkInterval = 0.08f;

        [Header("特效")]
        [SerializeField] private FxPuff hurtFxPrefab;

        private Rigidbody2D _body;
        private PlayerController _controller;
        private SpriteRenderer _renderer;

        private float _invincibleTimer;
        private float _blinkTimer;
        private Vector3 _spawnPoint;
        private bool _dead;

        /// <summary>当前血量。</summary>
        public int Current { get; private set; }

        /// <summary>血量上限。</summary>
        public int Max => maxHealth;

        /// <summary>是否处于无敌帧。</summary>
        public bool IsInvincible => _invincibleTimer > 0f;

        /// <summary>是否已死亡。</summary>
        public bool IsDead => _dead;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _controller = GetComponent<PlayerController>();
            _renderer = GetComponent<SpriteRenderer>();
            _spawnPoint = transform.position;
            Current = maxHealth;
        }

        private void Start()
        {
            EventBus.RaisePlayerHealthChanged(Current, maxHealth);
        }

        /// <summary>受伤。</summary>
        public void TakeDamage(int amount, Vector2 hitPoint, Vector2 hitNormal)
        {
            if (_dead || IsInvincible) return;

            Current = Mathf.Max(0, Current - Mathf.Max(1, amount));
            _invincibleTimer = invincibleDuration;
            _blinkTimer = 0f;

            EventBus.RaisePlayerHealthChanged(Current, maxHealth);
            EventBus.RaisePlayerDamaged(Mathf.Max(1, amount));

            if (_body != null)
            {
                float dirX = Mathf.Abs(hitNormal.x) > 0.01f ? Mathf.Sign(hitNormal.x) : 1f;
                _body.velocity = new Vector2(dirX * knockbackForce, knockbackLift);
            }

            if (hurtFxPrefab != null) FxPuff.Spawn(hurtFxPrefab, hitPoint);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("player_hurt", transform.position);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.18f, 0.3f);

            if (Current <= 0) Die();
        }

        private void Update()
        {
            if (_invincibleTimer <= 0f) return;

            _invincibleTimer -= Time.deltaTime;
            _blinkTimer -= Time.deltaTime;

            if (_renderer != null && _blinkTimer <= 0f)
            {
                _renderer.enabled = !_renderer.enabled;
                _blinkTimer = blinkInterval;
            }

            if (_invincibleTimer <= 0f && _renderer != null)
            {
                _renderer.enabled = true;
            }
        }

        /// <summary>直接杀死玩家，不走伤害计算。用于掉出地图下边界。</summary>
        public void Kill()
        {
            if (_dead) return;

            Current = 0;
            EventBus.RaisePlayerHealthChanged(0, maxHealth);
            Die();
        }

        /// <summary>回血。</summary>
        public void Heal(int amount)
        {
            if (_dead || amount <= 0) return;

            Current = Mathf.Min(maxHealth, Current + amount);
            EventBus.RaisePlayerHealthChanged(Current, maxHealth);
        }

        /// <summary>回满血并清掉无敌帧状态。</summary>
        public void ResetHealth()
        {
            _dead = false;
            Current = maxHealth;
            _invincibleTimer = 0f;
            if (_renderer != null) _renderer.enabled = true;
            EventBus.RaisePlayerHealthChanged(Current, maxHealth);
        }

        private void Die()
        {
            _dead = true;
            EventBus.RaisePlayerDied();

            if (_controller != null) _controller.SetControlEnabled(false);

            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(deathRespawnDelay);

            _dead = false;
            Current = maxHealth;
            _invincibleTimer = invincibleDuration;

            if (_controller != null)
            {
                _controller.Respawn();
                _controller.SetControlEnabled(true);
            }
            else
            {
                transform.position = _spawnPoint;
            }

            EventBus.RaisePlayerHealthChanged(Current, maxHealth);
        }
    }
}
