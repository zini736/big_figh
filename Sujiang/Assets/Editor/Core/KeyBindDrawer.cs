using Sujiang.Core;
using UnityEditor;
using UnityEngine;

namespace Sujiang.EditorTools
{
    /// <summary>
    /// 按键绑定控件：点一下变成「按任意键…」，按下某个键就绑上；按 Esc 取消。
    /// 比在 KeyCode 下拉列表里翻几十项快得多。
    /// </summary>
    [CustomPropertyDrawer(typeof(KeyBindAttribute))]
    public class KeyBindDrawer : PropertyDrawer
    {
        // 同一时刻只允许一个字段处于「等待按键」状态
        private static string _listeningId;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Enum)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            string id = property.serializedObject.targetObject.GetInstanceID() + "." + property.propertyPath;
            bool listening = _listeningId == id;

            Rect fieldRect = EditorGUI.PrefixLabel(position, label);

            if (listening)
            {
                EditorGUI.DrawRect(fieldRect, new Color(0.20f, 0.45f, 0.75f, 0.35f));

                if (GUI.Button(fieldRect, "按任意键…（Esc 取消）", EditorStyles.miniButton))
                {
                    _listeningId = null;
                }

                if (Event.current != null)
                {
                    Event e = Event.current;

                    if (e.type == EventType.KeyDown)
                    {
                        if (e.keyCode == KeyCode.Escape)
                        {
                            _listeningId = null;
                            e.Use();
                            return;
                        }

                        if (e.keyCode != KeyCode.None)
                        {
                            property.intValue = (int)e.keyCode;
                            property.serializedObject.ApplyModifiedProperties();
                            _listeningId = null;
                            e.Use();
                            GUI.changed = true;
                        }
                    }
                }

                return;
            }

            KeyCode current = (KeyCode)property.intValue;
            if (GUI.Button(fieldRect, current.ToString(), EditorStyles.miniButton))
            {
                _listeningId = id;
            }
        }
    }
}
