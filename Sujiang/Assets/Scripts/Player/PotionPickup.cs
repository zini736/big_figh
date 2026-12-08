using Sujiang.Core;
using UnityEngine;

namespace Sujiang.Player
{
    /// <summary>
    /// 药水：喝下去获得技能。目前只有「时间减速」一种。
    /// 靠近显示提示，按交互键喝下。
    /// </summary>
    public class PotionPickup : Interactable
    {
        [Header("浮动")]
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 2.0f;

        private Vector3 _basePosition;
        private float _time;
        private bool _consumed;

        public override string Prompt => "按 K 喝下：时间减速";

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

        public override void Interact(GameObject player)
        {
            if (_consumed) return;

            PlayerSkills skills = player.GetComponent<PlayerSkills>();
            if (skills == null) skills = player.GetComponentInParent<PlayerSkills>();
            if (skills == null) return;

            skills.LearnTimeSlow();

            _consumed = true;
            Destroy(gameObject);
        }
    }
}
