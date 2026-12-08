using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家控制器：跑、跳、二段跳、冲刺、土狼时间、跳跃缓冲。
    /// 只负责「移动手感」，不管攻击、血量、动画 —— 那些是别的脚本的事。
    /// 所有手感参数都在 Inspector 里可调，不用改代码。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        /// <summary>玩家状态机。后面加受伤、死亡状态。</summary>
        public enum PlayerState
        {
            Idle,
            Move,
            Jump,
            Fall,
            Dash,
            WallCling,
            Hurt,
            Dead
        }

        [Header("移动")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float acceleration = 90f;
        [SerializeField] private float airControlFactor = 0.65f;

        [Header("跳跃")]
        [SerializeField] private float jumpForce = 13f;
        [SerializeField] private float gravityScale = 3.5f;
        [SerializeField] private float maxFallSpeed = 22f;
        [SerializeField] private int maxJumpCount = 2;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("冲刺")]
        [SerializeField] private float dashSpeed = 18f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 1.2f;
        [SerializeField] private float dashInvincibleTime = 0.15f;

        [Header("跌落保护")]
        [Tooltip("掉到这个高度以下就送回出生点，防止掉出地图后卡死。")]
        [SerializeField] private float respawnY = -40f;

        [Header("攀爬")]
        [Tooltip("贴墙判定距离。")]
        [SerializeField] private float wallCheckDistance = 0.62f;
        [Tooltip("贴墙时默认的下滑速度。")]
        [SerializeField] private float wallSlideSpeed = 2.5f;
        [Tooltip("贴墙时按住跳跃键的爬升速度。")]
        [SerializeField] private float wallClimbSpeed = 4f;
        [Tooltip("蹬墙跳的力度：X 是水平，Y 是向上。")]
        [SerializeField] private Vector2 wallJumpForce = new Vector2(7.5f, 12f);
        [Tooltip("蹬墙跳之后多久不接受方向输入，避免立刻又贴回墙上。")]
        [SerializeField] private float wallJumpLockTime = 0.12f;

        [Header("按键")]
        [KeyBind]
        [Tooltip("向左移动")]
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [KeyBind]
        [Tooltip("向右移动")]
        [SerializeField] private KeyCode rightKey = KeyCode.D;
        [KeyBind]
        [Tooltip("跳跃")]
        [SerializeField] private KeyCode jumpKey = KeyCode.Space;
        [KeyBind]
        [Tooltip("冲刺")]
        [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;

        [Header("地面检测")]
        [SerializeField] private Transform groundCheck;        [SerializeField] private float groundCheckRadius = 0.12f;
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody2D _rb;
        private Collider2D _collider;

        private float _moveInput;
        private int _facing = 1;

        private int _jumpCount;
        private float _coyoteTimer;
        private float _jumpBufferTimer;

        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _invincibleTimer;

        private bool _isGrounded;
        private bool _controlEnabled = true;
        private Vector3 _spawnPosition;

        private int _wallDir;
        private bool _isWallClinging;
        private float _wallJumpLockTimer;

        private PlayerState _state = PlayerState.Idle;

        /// <summary>当前是否站在地面上。</summary>
        public bool IsGrounded => _isGrounded;

        /// <summary>是否正在冲刺。</summary>
        public bool IsDashing => _dashTimer > 0f;

        /// <summary>是否处于无敌帧（冲刺期间）。</summary>
        public bool IsInvincible => _invincibleTimer > 0f;

        /// <summary>是否已死亡。</summary>
        public bool IsDead => _state == PlayerState.Dead;

        /// <summary>朝向：1 右，-1 左。</summary>
        public int Facing => _facing;

        /// <summary>当前状态。</summary>
        public PlayerState State => _state;

        /// <summary>操作是否被允许（死亡时会被关掉）。</summary>
        public bool ControlEnabled => _controlEnabled;

        /// <summary>当前代码内部读到的横向输入（-1 / 0 / 1），调试用。</summary>
        public float MoveInput => _moveInput;

        /// <summary>每帧物理步结束前的内部快照，调试用。</summary>
        public string FixedSnapshot { get; private set; } = "";

        /// <summary>物理刚体，供武器等模块读取速度。</summary>
        public Rigidbody2D Body => _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _spawnPosition = transform.position;

            _rb.gravityScale = gravityScale;
            _rb.freezeRotation = true;
            // 玩家永远不休眠。刚体会在静止一小会儿后自动休眠，休眠后再设速度可能唤不醒，
            // 表现就是「按什么都没反应」。玩家角色不该休眠。
            _rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            // 物理按固定步长跑，渲染按另一套节拍，中间要插值抹平，否则看着一顿一顿。
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (groundLayer.value == 0)
            {
                int ground = LayerMask.NameToLayer("Ground");
                groundLayer = ground >= 0 ? (1 << ground) : 1;
            }

            if (groundCheck == null) groundCheck = CreateGroundCheck();

            // 零摩擦材质：避免沿地面滑动时被摩擦力粘住
            if (_collider != null)
            {
                PhysicsMaterial2D slippery = new PhysicsMaterial2D("PlayerNoFriction");
                slippery.friction = 0f;
                slippery.bounciness = 0f;
                _collider.sharedMaterial = slippery;
            }

            if (GameManager.Instance != null) GameManager.Instance.RegisterPlayer(transform);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.UnregisterPlayer(transform);
        }

        private Transform CreateGroundCheck()
        {
            float halfHeight = 0.8f;
            if (_collider != null) halfHeight = _collider.bounds.extents.y;

            GameObject go = new GameObject("GroundCheck");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -halfHeight, 0f);
            return go.transform;
        }

        private void Update()
        {
            if (_state == PlayerState.Dead) return;

            if (transform.position.y < respawnY)
            {
                // 掉出地图下边界 = 死亡。游戏里没有其他摔落伤害。
                PlayerHealth health = GetComponent<PlayerHealth>();
                if (health != null && !health.IsDead) health.Kill();
                else Respawn();
            }

            UpdateTimers();

            if (!_controlEnabled)
            {
                _moveInput = 0f;
                _jumpBufferTimer = -1f;
                return;
            }

            // 左右都用 KeyCode 读，方便在面板里改键。方向键永远保留作备用。
            _moveInput = 0f;
            if (Input.GetKey(leftKey) || Input.GetKey(KeyCode.LeftArrow)) _moveInput -= 1f;
            if (Input.GetKey(rightKey) || Input.GetKey(KeyCode.RightArrow)) _moveInput += 1f;

            if (Mathf.Abs(_moveInput) > 0.01f) _facing = _moveInput > 0f ? 1 : -1;

            if (_isWallClinging)
            {
                // 贴墙时：跳跃键 + 反方向 = 蹬墙跳；只按跳跃键 = 往上爬（FixedUpdate 里处理）
                if (Input.GetKeyDown(jumpKey) && Mathf.Abs(_moveInput) > 0.1f && Mathf.Sign(_moveInput) == -_wallDir)
                {
                    PerformWallJump();
                }
            }
            else if (Input.GetKeyDown(jumpKey))
            {
                _jumpBufferTimer = jumpBufferTime;
            }

            if (Input.GetKeyDown(dashKey)) TryDash();
        }

        private void UpdateTimers()
        {
            _coyoteTimer -= Time.deltaTime;
            _jumpBufferTimer -= Time.deltaTime;
            _dashCooldownTimer -= Time.deltaTime;
            _invincibleTimer -= Time.deltaTime;

            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer -= Time.deltaTime;

            if (_dashTimer > 0f) _dashTimer -= Time.deltaTime;
        }

        private void TryDash()
        {
            if (_dashCooldownTimer > 0f || _dashTimer > 0f) return;

            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _invincibleTimer = dashInvincibleTime;

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("dash", transform.position);
        }

        private void FixedUpdate()
        {
            if (_state == PlayerState.Dead) return;

            CheckGround();
            CheckWall();

            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_jumpCount > 0) _jumpCount = 0;
            }

            if (_dashTimer > 0f)
            {
                DoDash();
            }
            else if (CanStickToWall())
            {
                DoWallCling();
            }
            else
            {
                DoMove();
                DoJump();
            }

            ClampFallSpeed();
            UpdateState();

            FixedSnapshot =
                "fx: in=" + _moveInput.ToString("0.0") +
                " ground=" + _isGrounded +
                " cling=" + _isWallClinging +
                " dash=" + _dashTimer.ToString("0.00") +
                " vx=" + _rb.velocity.x.ToString("0.00") +
                " vy=" + _rb.velocity.y.ToString("0.00");
        }

        private void CheckGround()
        {
            if (_collider == null)
            {
                _isGrounded = false;
                return;
            }

            // 用一条贴着脚底的盒子判地。
            // 盒子要往下探得够深（0.2），否则站在地块接缝上会漏判成悬空，
            // 进而误触发贴墙吸附，表现就是「按住方向突然卡死」。
            Bounds bounds = _collider.bounds;
            Vector2 size = new Vector2(bounds.size.x * 0.95f, 0.2f);
            Vector2 center = new Vector2(bounds.center.x, bounds.min.y - 0.1f);

            _isGrounded = Physics2D.OverlapBox(center, size, 0f, groundLayer) != null;

            if (_isGrounded) _isWallClinging = false;

            // 走出平台边缘时，别白送一次空中跳
            if (!_isGrounded && _coyoteTimer <= 0f && _jumpCount == 0) _jumpCount = 1;
        }

        private void CheckWall()
        {
            _wallDir = 0;

            if (_isGrounded)
            {
                _isWallClinging = false;
                return;
            }

            int dir = _facing;
            if (Mathf.Abs(_moveInput) > 0.1f) dir = _moveInput > 0f ? 1 : -1;

            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.right * dir, wallCheckDistance, groundLayer);

            if (hit.collider != null)
            {
                _wallDir = dir;
            }
            else
            {
                _isWallClinging = false;
            }
        }

        private bool CanStickToWall()
        {
            if (_wallDir == 0 || _isGrounded) return false;
            if (_wallJumpLockTimer > 0f) return false;

            // 已经贴住了就一直贴着（松手也会往下滑，符合预期）
            if (_isWallClinging) return true;

            // 只有真正在下落时才允许起手吸墙。
            // 站在地上时竖直速度接近 0，这样就不会因为判地漏了一帧就被吸住。
            if (_rb.velocity.y > -0.5f) return false;

            // 空中按住朝墙的方向键才会吸上去
            return Mathf.Abs(_moveInput) > 0.1f && Mathf.Sign(_moveInput) == _wallDir;
        }

        private void DoWallCling()
        {
            _isWallClinging = true;
            _jumpCount = 1;

            // 按住跳跃键往上爬，松开就缓缓下滑
            float vertical = Input.GetKey(jumpKey) ? wallClimbSpeed : -wallSlideSpeed;
            _rb.velocity = new Vector2(0f, vertical);
        }

        private void PerformWallJump()
        {
            _isWallClinging = false;
            _wallJumpLockTimer = wallJumpLockTime;
            _jumpCount = 1;
            _jumpBufferTimer = -1f;
            _facing = -_wallDir;

            _rb.velocity = new Vector2(-_wallDir * wallJumpForce.x, wallJumpForce.y);
        }

        private void DoMove()
        {
            if (Mathf.Abs(_moveInput) > 0.01f && _rb.IsSleeping()) _rb.WakeUp();

            float control = _isGrounded ? 1f : airControlFactor;
            float targetX = _moveInput * moveSpeed;

            float newX = Mathf.MoveTowards(_rb.velocity.x, targetX, acceleration * control * Time.fixedDeltaTime);
            _rb.velocity = new Vector2(newX, _rb.velocity.y);
        }

        private void DoJump()
        {
            if (_jumpBufferTimer <= 0f) return;

            bool canGroundJump = _coyoteTimer > 0f || _isGrounded;
            bool canAirJump = _jumpCount < maxJumpCount;

            if (!canGroundJump && !canAirJump) return;

            if (_rb.IsSleeping()) _rb.WakeUp();

            _rb.velocity = new Vector2(_rb.velocity.x, jumpForce);

            if (canGroundJump) _jumpCount = 1;
            else _jumpCount++;

            _jumpBufferTimer = -1f;
            _coyoteTimer = 0f;
            _state = PlayerState.Jump;
        }

        private void DoDash()
        {
            _rb.velocity = new Vector2(_facing * dashSpeed, 0f);
        }

        private void ClampFallSpeed()
        {
            if (_rb.velocity.y < -maxFallSpeed)
            {
                _rb.velocity = new Vector2(_rb.velocity.x, -maxFallSpeed);
            }
        }

        private void UpdateState()
        {
            if (_dashTimer > 0f)
            {
                _state = PlayerState.Dash;
                return;
            }

            if (_isWallClinging)
            {
                _state = PlayerState.WallCling;
                return;
            }

            if (!_isGrounded)
            {
                _state = _rb.velocity.y > 0.1f ? PlayerState.Jump : PlayerState.Fall;
                return;
            }

            _state = Mathf.Abs(_rb.velocity.x) > 0.1f ? PlayerState.Move : PlayerState.Idle;
        }

        /// <summary>开关操作。过场、死亡时用。</summary>
        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
        }

        /// <summary>标记死亡，停止一切移动。</summary>
        public void MarkDead()
        {
            _state = PlayerState.Dead;
            _moveInput = 0f;
            if (_rb != null) _rb.velocity = Vector2.zero;
        }

        /// <summary>送回出生点并清空速度。掉出地图或被击退落地时用。</summary>
        public void Respawn()
        {
            if (_rb == null) return;

            _rb.velocity = Vector2.zero;
            _rb.position = _spawnPosition;
            transform.position = _spawnPosition;

            _jumpCount = 0;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            _isWallClinging = false;
            _wallJumpLockTimer = 0f;
            _state = PlayerState.Idle;
        }

        private void OnDrawGizmosSelected()
        {
            if (_collider == null) return;

            Bounds bounds = _collider.bounds;
            Vector2 size = new Vector2(bounds.size.x * 0.9f, 0.1f);
            Vector2 center = new Vector2(bounds.center.x, bounds.min.y - 0.04f);

            Gizmos.color = _isGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
