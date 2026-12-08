using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 可交互物件基类。玩家靠近会显示提示，按交互键触发。
    /// 武器拾取、药水、以后的商人，都继承这个。
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>靠近时显示的提示文字。</summary>
        public abstract string Prompt { get; }

        /// <summary>按下交互键时调用。player 是触发交互的玩家物体。</summary>
        public abstract void Interact(GameObject player);
    }
}
