using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 可受伤对象。子弹、爆炸打中时，只要对方实现了这个接口就会调用 TakeDamage。
    /// 敌人、可破坏物、玩家以后都实现它，子弹不需要知道对方具体是什么类。
    /// </summary>
    public interface IDamageable
    {
        /// <summary>受到伤害。</summary>
        /// <param name="amount">伤害值</param>
        /// <param name="hitPoint">命中点（世界坐标）</param>
        /// <param name="hitNormal">命中法线，用来决定特效朝哪边弹</param>
        void TakeDamage(int amount, Vector2 hitPoint, Vector2 hitNormal);
    }
}
