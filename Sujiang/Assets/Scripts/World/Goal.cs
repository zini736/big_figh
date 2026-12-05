using UnityEngine;

namespace Sujiang.World
{
    /// <summary>
    /// 终点（江灯）：玩家碰到就算通关。
    /// 需要一个勾了 Is Trigger 的碰撞体。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Goal : MonoBehaviour
    {
        [Header("触发条件")]
        [SerializeField] private string playerTag = "Player";

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(playerTag)) return;
            if (LevelFlow.Instance == null) return;

            LevelFlow.Instance.Complete();
        }
    }
}
