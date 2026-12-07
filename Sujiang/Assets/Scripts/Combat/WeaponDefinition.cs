using UnityEngine;

namespace Sujiang.Combat
{
    /// <summary>
    /// 一种武器的配置。做一份资产就是一个武器，玩家可以带着一组武器切换。
    /// 所有数值都在资产里改，不用动代码。
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "Sujiang/武器配置")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("基本信息")]
        [Tooltip("显示名，会出现在界面上。")]
        [SerializeField] private string displayName = "手枪";

        [Header("弹道")]
        [Tooltip("这一枪用哪种子弹预制体。")]
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private int damage = 1;
        [Tooltip("两发之间的间隔（秒）。")]
        [SerializeField] private float fireInterval = 0.1f;
        [SerializeField] private float bulletSpeed = 26f;
        [Tooltip("一次打出几发。霰弹枪可以设 5。")]
        [SerializeField] private int pelletsPerShot = 1;
        [Tooltip("一次打出多发表弹时的扇形角度。")]
        [SerializeField] private float spreadAngle = 0f;

        [Header("手感")]
        [SerializeField] private float shakePerShot = 0.04f;
        [SerializeField] private float muzzleHeightOffset = 0.15f;
        [SerializeField] private string shootSfx = "shoot";

        /// <summary>武器显示名。</summary>
        public string DisplayName => displayName;

        /// <summary>子弹预制体。</summary>
        public Bullet BulletPrefab => bulletPrefab;

        /// <summary>单发伤害。</summary>
        public int Damage => damage;

        /// <summary>开火间隔（秒）。</summary>
        public float FireInterval => fireInterval;

        /// <summary>子弹飞行速度。</summary>
        public float BulletSpeed => bulletSpeed;

        /// <summary>每次打出几发。</summary>
        public int PelletsPerShot => pelletsPerShot;

        /// <summary>扇形散布角度。</summary>
        public float SpreadAngle => spreadAngle;

        /// <summary>每次开火相机震动强度。</summary>
        public float ShakePerShot => shakePerShot;

        /// <summary>枪口相对基础位置再抬高多少。</summary>
        public float MuzzleHeightOffset => muzzleHeightOffset;

        /// <summary>开枪音效名。</summary>
        public string ShootSfx => shootSfx;
    }
}
