using System.Collections.Generic;
using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 对象池总管。同一预制体共用一个池，用完还回来而不是销毁。
    /// 赛题要求「高频生成/回收的对象使用对象池」，子弹、粒子、敌人、伤害数字都走这里。
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static PoolManager Instance { get; private set; }

        private readonly Dictionary<GameObject, ObjectPool> _pools = new Dictionary<GameObject, ObjectPool>();
        private readonly Dictionary<GameObject, ObjectPool> _owner = new Dictionary<GameObject, ObjectPool>();
        private Transform _root;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            GameObject rootGo = new GameObject("[Pool]");
            rootGo.transform.SetParent(transform, false);
            _root = rootGo.transform;
        }

        private ObjectPool GetPool(GameObject prefab)
        {
            if (_pools.TryGetValue(prefab, out ObjectPool pool)) return pool;

            pool = new ObjectPool(prefab, _root);
            _pools.Add(prefab, pool);
            return pool;
        }

        /// <summary>预热指定预制体若干个实例。</summary>
        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null) return;
            GetPool(prefab).Prewarm(count);
        }

        /// <summary>从池里取一个实例并摆到指定位置。没有闲置的就新建。</summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion? rotation = null)
        {
            if (prefab == null)
            {
                Debug.LogError("[PoolManager] Spawn 的 prefab 为空。");
                return null;
            }

            ObjectPool pool = GetPool(prefab);
            GameObject go = pool.Get(position, rotation ?? Quaternion.identity);
            if (go != null) _owner[go] = pool;
            return go;
        }

        /// <summary>取实例并返回指定组件（常用写法）。</summary>
        public T Spawn<T>(T prefab, Vector3 position, Quaternion? rotation = null) where T : Component
        {
            if (prefab == null) return null;

            GameObject go = Spawn(prefab.gameObject, position, rotation);
            return go == null ? null : go.GetComponent<T>();
        }

        /// <summary>把实例还回池里。找不到归属就直接销毁。</summary>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (_owner.TryGetValue(instance, out ObjectPool pool))
            {
                pool.Release(instance);
                _owner.Remove(instance);
            }
            else
            {
                Destroy(instance);
            }
        }

        /// <summary>把组件所在的 GameObject 还回池里。</summary>
        public void Despawn(Component instance)
        {
            if (instance == null) return;
            Despawn(instance.gameObject);
        }
    }
}
