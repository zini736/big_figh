using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.World;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家武器：持有一组武器配置，可以切换，按住开火。
    /// 射速、伤害、弹道都读 WeaponDefinition，换武器只换数据，不动代码。
    /// </summary>
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("武器列表")]
        [Tooltip("玩家随身携带的武器，按顺序对应数字键 1、2、3……")]
        [SerializeField] private WeaponDefinition[] weapons;

        [Header("按键")]
        [KeyBind]
        [Tooltip("开枪键。鼠标左键始终可用。")]
        [SerializeField] private KeyCode fireKey = KeyCode.K;
        [Tooltip("按这个键切换到下一把武器。")]
        [SerializeField] private KeyCode nextWeaponKey = KeyCode.Q;
        [Tooltip("允许用鼠标滚轮切换武器。")]
        [SerializeField] private bool allowMouseWheel = true;

        [Header("挂点")]
        [SerializeField] private Transform muzzle;

        private PlayerController _controller;
        private float _nextFireTime;
        private int _currentIndex;

        /// <summary>当前武器。</summary>
        public WeaponDefinition CurrentWeapon
        {
            get
            {
                if (weapons == null || weapons.Length == 0) return null;
                return weapons[Mathf.Clamp(_currentIndex, 0, weapons.Length - 1)];
            }
        }

        /// <summary>当前武器下标（0 起）。</summary>
        public int CurrentIndex => _currentIndex;

        /// <summary>携带的武器数量。</summary>
        public int WeaponCount => weapons == null ? 0 : weapons.Length;

        /// <summary>枪口世界坐标。</summary>
        public Vector3 MuzzlePosition
        {
            get
            {
                Vector3 origin = muzzle != null ? muzzle.position : transform.position;
                WeaponDefinition weapon = CurrentWeapon;
                float offset = weapon != null ? weapon.MuzzleHeightOffset : 0.45f;
                return origin + Vector3.up * offset;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();

            if (muzzle == null)
            {
                Transform found = transform.Find("Muzzle");
                if (found != null) muzzle = found;
            }

            _currentIndex = 0;
        }

        private void Start()
        {
            RaiseWeaponChanged();
        }

        private void Update()
        {
            if (_controller != null && _controller.IsDead) return;

            HandleSwitch();

            WeaponDefinition weapon = CurrentWeapon;
            if (weapon == null || weapon.BulletPrefab == null) return;

            bool wantFire = Input.GetMouseButton(0) || Input.GetKey(fireKey);
            if (!wantFire) return;

            if (Time.time < _nextFireTime) return;

            _nextFireTime = Time.time + Mathf.Max(0.02f, weapon.FireInterval);
            Fire(weapon);
        }

        private void HandleSwitch()
        {
            if (weapons == null || weapons.Length <= 1) return;

            for (int i = 0; i < weapons.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SwitchTo(i);
                    return;
                }
            }

            if (Input.GetKeyDown(nextWeaponKey))
            {
                SwitchTo((_currentIndex + 1) % weapons.Length);
                return;
            }

            if (allowMouseWheel)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (wheel > 0.1f) SwitchTo((_currentIndex + 1) % weapons.Length);
                else if (wheel < -0.1f) SwitchTo((_currentIndex - 1 + weapons.Length) % weapons.Length);
            }
        }

        /// <summary>切到指定下标的武器。</summary>
        public void SwitchTo(int index)
        {
            if (weapons == null || weapons.Length == 0) return;

            int clamped = Mathf.Clamp(index, 0, weapons.Length - 1);
            if (clamped == _currentIndex) return;

            _currentIndex = clamped;
            _nextFireTime = 0f;
            RaiseWeaponChanged();
        }

        private void RaiseWeaponChanged()
        {
            WeaponDefinition weapon = CurrentWeapon;
            EventBus.RaiseWeaponChanged(weapon != null ? weapon.DisplayName : "");
        }

        private void Fire(WeaponDefinition weapon)
        {
            int facing = _controller != null ? _controller.Facing : 1;
            Vector3 origin = MuzzlePosition;

            int pellets = Mathf.Max(1, weapon.PelletsPerShot);
            float spread = weapon.SpreadAngle;

            for (int i = 0; i < pellets; i++)
            {
                Vector3 direction = new Vector3(facing, 0f, 0f);

                if (pellets > 1 && spread > 0.01f)
                {
                    float t = (i / (float)(pellets - 1)) - 0.5f;
                    direction = Quaternion.Euler(0f, 0f, t * spread) * direction;
                }

                Bullet bullet = PoolManager.Instance != null
                    ? PoolManager.Instance.Spawn(weapon.BulletPrefab, origin, Quaternion.identity)
                    : Instantiate(weapon.BulletPrefab, origin, Quaternion.identity);

                if (bullet != null) bullet.Launch(direction, weapon.BulletSpeed, weapon.Damage);
            }

            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.05f, weapon.ShakePerShot);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(weapon.ShootSfx, origin);
        }
    }
}
