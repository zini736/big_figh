using Sujiang.Combat;
using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 场景里的武器拾取物：上下漂浮，靠近显示提示，按交互键换枪。
    /// 由敌人掉落、要塞刷新、商人出售三种方式生成。
    /// </summary>
    public class WeaponPickup : Interactable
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

        /// <summary>靠近时的提示文字。</summary>
        public override string Prompt => "按 K 拾取：" + (weapon != null ? weapon.DisplayName : "武器");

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

        /// <summary>被玩家交互：换枪并消失。</summary>
        public override void Interact(GameObject player)
        {
            if (weapon == null) return;

            PlayerWeapon playerWeapon = player.GetComponent<PlayerWeapon>();
            if (playerWeapon == null) playerWeapon = player.GetComponentInParent<PlayerWeapon>();
            if (playerWeapon == null) return;

            playerWeapon.PickUp(weapon);
            Destroy(gameObject);
        }
    }
}
