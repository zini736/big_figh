using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 加在 KeyCode 字段上，让它变成「点一下，然后按想绑的键」的绑定框。
    /// 不用在下拉列表里翻几十个键名。
    /// </summary>
    public class KeyBindAttribute : PropertyAttribute
    {
    }
}
