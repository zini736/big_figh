using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 玩家交互：走到可交互物件旁边时显示提示，按 K 触发。
    /// 武器、药水、以后的商人都走这一套。
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        /// <summary>当前玩家的交互组件。</summary>
        public static PlayerInteractor Instance { get; private set; }

        [Header("交互")]
        [KeyBind]
        [Tooltip("交互键。和开枪键分开，互不干扰。")]
        [SerializeField] private KeyCode interactKey = KeyCode.K;

        [Tooltip("多近才会出现交互提示。")]
        [SerializeField] private float radius = 1.6f;

        [Tooltip("哪些层上的东西可以交互。留空表示所有层。")]
        [SerializeField] private LayerMask interactLayers;

        private Interactable _target;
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
            _target = FindNearest();

            string hint = _target != null ? _target.Prompt : "";

            if (hint != _lastHint)
            {
                _lastHint = hint;
                EventBus.RaiseInteractHintChanged(hint);
            }

            if (_target == null) return;
            if (!Input.GetKeyDown(interactKey)) return;

            _target.Interact(gameObject);

            _target = null;
            _lastHint = "";
            EventBus.RaiseInteractHintChanged("");
        }

        private Interactable FindNearest()
        {
            int mask = interactLayers.value != 0 ? interactLayers.value : ~0;
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, mask);

            Interactable best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;

                Interactable candidate = hit.GetComponent<Interactable>();
                if (candidate == null) candidate = hit.GetComponentInParent<Interactable>();
                if (candidate == null) continue;

                float distance = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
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
