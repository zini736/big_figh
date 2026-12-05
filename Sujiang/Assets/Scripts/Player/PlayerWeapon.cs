using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.FX;
using Sujiang.World;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家武器：按住开火，按射速连续生成子弹。
    /// 子弹出池、枪口火花出池，不开枪时零开销。
    /// </summary>
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("弹药与弹道")]
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private int damage = 1;
        [SerializeField] private float bulletSpeed = 26f;

        [Tooltip("枪口再往上抬多少格（1 格 = 1 世界单位）。用来打更高的目标。")]
        [SerializeField] private float muzzleHeightOffset = 0.45f;

        [Header("射速")]
        [Tooltip("两发之间的间隔（秒）。0.08 大约每秒 12 发。")]
        [SerializeField] private float fireInterval = 0.1f;

        [Header("表现")]
        [SerializeField] private FxPuff muzzleFlashPrefab;
        [SerializeField] private float shakePerShot = 0.04f;
        [SerializeField] private float shakeDuration = 0.05f;

        [Header("按键")]
        [KeyBind]
        [Tooltip("开枪键。鼠标左键始终可用。")]
        [SerializeField] private KeyCode fireKey = KeyCode.K;

        [Header("音效")]
        [SerializeField] private string shootSfxName = "shoot";

        private PlayerController _controller;
        private float _nextFireTime;

        /// <summary>枪口世界坐标。没配枪口点时退回角色中心。</summary>
        public Vector3 MuzzlePosition
        {
            get
            {
                Vector3 origin = muzzle != null ? muzzle.position : transform.position;
                return origin + Vector3.up * muzzleHeightOffset;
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
        }

        private void Update()
        {
            if (_controller != null && _controller.IsDead) return;
            if (bulletPrefab == null) return;

            bool wantFire = Input.GetMouseButton(0) || Input.GetKey(fireKey);
            if (!wantFire) return;

            if (Time.time < _nextFireTime) return;
            _nextFireTime = Time.time + Mathf.Max(0.02f, fireInterval);

            Fire();
        }

        private void Fire()
        {
            int facing = _controller != null ? _controller.Facing : 1;
            Vector3 origin = MuzzlePosition;
            Vector3 direction = new Vector3(facing, 0f, 0f);

            Bullet bullet = PoolManager.Instance != null
                ? PoolManager.Instance.Spawn(bulletPrefab, origin, Quaternion.identity)
                : Instantiate(bulletPrefab, origin, Quaternion.identity);

            if (bullet != null)
            {
                bullet.Launch(direction, bulletSpeed, damage);
            }

            if (muzzleFlashPrefab != null) FxPuff.Spawn(muzzleFlashPrefab, origin);

            if (CameraRig.Instance != null) CameraRig.Instance.Shake(shakeDuration, shakePerShot);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(shootSfxName, origin);
        }
    }
}
