using Sujiang.Core;
using Sujiang.Player;
using UnityEngine;

namespace Sujiang.UI
{
    /// <summary>
    /// 临时调试显示：屏幕底部打印玩家状态，用来定位「按住方向键突然卡住」这类问题。
    /// 只在编辑器和开发版里自动创建，正式打包不会出现。
    /// </summary>
    public class PlayerDebugHud : MonoBehaviour
    {
        [SerializeField] private bool visible = true;

        private void OnGUI()
        {
            if (!visible) return;

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;

            PlayerController controller = player.GetComponent<PlayerController>();
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (controller == null || body == null) return;

            string text =
                "状态 " + controller.State +
                "  |  可操作 " + controller.ControlEnabled +
                "  |  时间缩放 " + Time.timeScale.ToString("0.00") +
                "  |  判地 " + controller.IsGrounded +
                "  |  轴输入 " + Input.GetAxisRaw("Horizontal") +
                "  |  内部输入 " + controller.MoveInput.ToString("0.0") +
                "  |  速度 (" + body.velocity.x.ToString("0.00") + ", " + body.velocity.y.ToString("0.00") + ")" +
                "  |  位置 (" + player.position.x.ToString("0.0") + ", " + player.position.y.ToString("0.0") + ")";

            // 列出角色周围 0.8 格内的所有碰撞体，看是谁挡住的
            Collider2D[] nearby = Physics2D.OverlapCircleAll(player.position, 0.8f);
            string blockers = "";

            for (int i = 0; i < nearby.Length && i < 6; i++)
            {
                Collider2D c = nearby[i];
                if (c == null) continue;
                if (blockers.Length > 0) blockers += ", ";
                blockers += c.name + "(" + LayerMask.LayerToName(c.gameObject.layer) + ")" + (c.isTrigger ? "[触发]" : "");
            }

            if (string.IsNullOrEmpty(blockers)) blockers = "无";

            string second = "周围 " + nearby.Length + " 个碰撞体: " + blockers;
            string third = controller.FixedSnapshot;

            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.normal.textColor = Color.white;

            // 放在屏幕中间偏左的空白区，避开左上生命、左下武器、右下统计
            Rect area = new Rect(12f, Screen.height * 0.5f - 44f, Screen.width - 24f, 88f);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(text, style);
            GUILayout.Label(second, style);
            GUILayout.Label(third, style);
            GUILayout.EndArea();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindObjectOfType<PlayerDebugHud>() != null) return;

            GameObject go = new GameObject("[PlayerDebug]");
            go.AddComponent<PlayerDebugHud>();
            DontDestroyOnLoad(go);
        }
#endif
    }
}
