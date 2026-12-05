using System.Collections.Generic;
using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 单个预制体对应的对象池。
    /// 用「栈」存闲置实例：取的时候出栈，还的时候入栈，避免频繁 Instantiate / Destroy。
    /// </summary>
    public class ObjectPool
    {
        private readonly GameObject _prefab;
        private readonly Transform _root;
        private readonly Stack<GameObject> _idle = new Stack<GameObject>();

        public ObjectPool(GameObject prefab, Transform root)
        {
            _prefab = prefab;
            _root = root;
        }

        /// <summary>当前池里闲置的实例数量，调试用。</summary>
        public int IdleCount => _idle.Count;

        /// <summary>取出一个实例并摆到指定位置。</summary>
        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject go = null;

            // 跳过被外部销毁掉的空引用
            while (_idle.Count > 0 && go == null)
            {
                go = _idle.Pop();
            }

            if (go == null)
            {
                go = Object.Instantiate(_prefab, _root);
            }

            Transform t = go.transform;
            t.SetParent(_root, false);
            t.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        /// <summary>把实例还回池里（不是销毁）。</summary>
        public void Release(GameObject go)
        {
            if (go == null) return;

            go.SetActive(false);
            go.transform.SetParent(_root, false);
            _idle.Push(go);
        }

        /// <summary>预热：提前造好若干实例，避免运行时第一次生成卡一下。</summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject go = Object.Instantiate(_prefab, _root);
                go.SetActive(false);
                _idle.Push(go);
            }
        }
    }
}
