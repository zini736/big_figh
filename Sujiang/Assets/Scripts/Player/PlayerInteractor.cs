using Sujiang.Combat;
using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家交互：走到武器旁边时显示提示，按交互键拾取。
    /// 不自动拾取，避免路过就换掉手里的枪。
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        /// <summary>当前玩家的交互组件（敌人、商人以后可以通过它转发交互）。</summary>
        public static PlayerInteractor Instance { get; private set; }

        [Header("交互")]
        [KeyBind]
        [Tooltip("拾取用的键。站在武器旁边时这个键优先用于拾取，不会开枪。")]
        [SerializeField] private KeyCode interactKey = KeyCode.K;

        [Tooltip("多近才会出现拾取提示。")]
        [SerializeField] private float radius = 1.6f;

        [Tooltip("哪些层上的东西可以交互。留空表示所有层。")]
        [SerializeField] private LayerMask interactLayers;

        private WeaponPickup _target;
        private string _lastHint = "";

        /// <summary>当前是否有可交互目标。</summary>
        public bool HasTarget => _target != null;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _target = FindNearestPickup();

            string hint = _target != null
                ? "按 " + interactKey + " 拾取：" + (_target.Weapon != null ? _target.Weapon.DisplayName : "武器")
                : "";

            if (hint != _lastHint)
            {
                _lastHint = hint;
                EventBus.RaiseInteractHintChanged(hint);
            }

            if (_target == null) return;
            if (!Input.GetKeyDown(interactKey)) return;

            PickUpCurrent();
        }

        private void PickUpCurrent()
        {
            if (_target == null) return;

            PlayerWeapon weapon = GetComponent<PlayerWeapon>();
            if (weapon != null) weapon.PickUp(_target.Weapon);

            GameObject picked = _target.gameObject;
            _target = null;

            Destroy(picked);

            _lastHint = "";
            EventBus.RaiseInteractHintChanged("");
        }

        private WeaponPickup FindNearestPickup()
        {
            int mask = interactLayers.value != 0 ? interactLayers.value : ~0;
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, mask);

            WeaponPickup best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;

                WeaponPickup pickup = hit.GetComponent<WeaponPickup>();
                if (pickup == null) pickup = hit.GetComponentInParent<WeaponPickup>();
                if (pickup == null) continue;
                if (pickup.Weapon == null) continue;

                float distance = ((Vector2)pickup.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = pickup;
                }
            }

            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
