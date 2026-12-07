using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.World;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家武器：同一时刻只持有一把。
    /// 捡到新武器会立刻替换旧的，没有切换延迟（这是刻意的设计）。
    /// 射速、伤害、弹道都读 WeaponDefinition。
    /// </summary>
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("初始武器")]
        [Tooltip("进关卡时手里拿的武器。")]
        [SerializeField] private WeaponDefinition startWeapon;

        [Header("按键")]
        [KeyBind]
        [Tooltip("开枪键。鼠标左键始终可用。")]
        [SerializeField] private KeyCode fireKey = KeyCode.K;

        [Header("挂点")]
        [SerializeField] private Transform muzzle;

        private PlayerController _controller;
        private float _nextFireTime;
        private WeaponDefinition _current;

        /// <summary>当前手里那把武器。</summary>
        public WeaponDefinition CurrentWeapon => _current;

        /// <summary>枪口世界坐标。</summary>
        public Vector3 MuzzlePosition
        {
            get
            {
                Vector3 origin = muzzle != null ? muzzle.position : transform.position;
                float offset = _current != null ? _current.MuzzleHeightOffset : 0.45f;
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

            _current = startWeapon;
        }

        private void Start()
        {
            RaiseWeaponChanged();
        }

        /// <summary>捡起一把武器，立刻替换当前武器，无延迟。</summary>
        public void PickUp(WeaponDefinition weapon)
        {
            if (weapon == null) return;

            _current = weapon;
            _nextFireTime = 0f;
            RaiseWeaponChanged();
        }

        private void Update()
        {
            if (_controller != null && _controller.IsDead) return;
            if (_current == null || _current.BulletPrefab == null) return;

            bool wantFire = Input.GetMouseButton(0);

            // 站在武器旁边时，开枪键让位给拾取（鼠标左键仍然可以开火）
            bool interactBlocking = PlayerInteractor.Instance != null && PlayerInteractor.Instance.HasTarget;
            if (!wantFire && !interactBlocking) wantFire = Input.GetKey(fireKey);

            if (!wantFire) return;

            if (Time.time < _nextFireTime) return;

            _nextFireTime = Time.time + Mathf.Max(0.02f, _current.FireInterval);
            Fire(_current);
        }

        private void RaiseWeaponChanged()
        {
            EventBus.RaiseWeaponChanged(_current != null ? _current.DisplayName : "");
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

                if (Mathf.Abs(spread) > 0.01f)
                {
                    float angle;

                    if (pellets > 1)
                    {
                        // 多弹丸：在扇形里均匀铺开
                        angle = ((i / (float)(pellets - 1)) - 0.5f) * spread;
                    }
                    else
                    {
                        // 单发：在散布范围内随机抖动
                        angle = Random.Range(-0.5f, 0.5f) * spread;
                    }

                    direction = Quaternion.Euler(0f, 0f, angle) * direction;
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
