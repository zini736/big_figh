using Sujiang.Combat;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 场景里的武器拾取物：上下漂浮，玩家碰到就换枪。
    /// 由敌人掉落、要塞刷新、商人出售三种方式生成。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WeaponPickup : MonoBehaviour
    {
        [Header("这一件是什么武器")]
        [SerializeField] private WeaponDefinition weapon;

        [Header("浮动表现")]
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 2.2f;

        private Vector3 _basePosition;
        private float _time;

        /// <summary>这件拾取物对应的武器。</summary>
        public WeaponDefinition Weapon => weapon;

        /// <summary>运行时指定武器（掉落和商人用）。</summary>
        public void SetWeapon(WeaponDefinition newWeapon)
        {
            weapon = newWeapon;
        }

        private void Awake()
        {
            _basePosition = transform.position;

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            transform.position = _basePosition + Vector3.up * (Mathf.Sin(_time * bobSpeed) * bobAmplitude);
        }

        // 拾取由 PlayerInteractor 负责：靠近显示提示，按交互键才换枪。
        // 这里不写 OnTriggerEnter，避免路过就把手里的枪换掉。
    }
}
