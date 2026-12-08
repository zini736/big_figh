using System.Collections.Generic;
using Sujiang.Core;
using Sujiang.FX;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sujiang.World
{
    /// <summary>
    /// 可破坏地形：给瓦片地图上每一格记录独立血量，被打到就扣血，血光了把格子删掉。
    ///
    /// 实现了 IDamageable，所以子弹打中时会自动调到这里，子弹不需要知道对面是地形。
    /// 遍历时只算圆形包围盒内的格子，不做全场扫描。
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class DestructibleTerrain : MonoBehaviour, IDamageable
    {
        [Header("每格血量")]
        [Tooltip("普通地形格子的耐久。1 表示一枪一格。")]
        [SerializeField] private int defaultTileHp = 1;

        [Header("破坏范围")]
        [Tooltip("伤害每 1 点对应的破坏半径（世界单位）。1 格 = 1 单位。")]
        [SerializeField] private float radiusPerDamage = 0.45f;

        [Header("性能保护")]
        [Tooltip("单次调用最多删多少格，防止一发大爆炸卡一帧。")]
        [SerializeField] private int maxDestroyPerCall = 40;

        [Header("表现")]
        [Tooltip("碎片特效预制体，可以不配。")]
        [SerializeField] private FxPuff debrisPrefab;
        [SerializeField] private float shakeStrength = 0.12f;
        [SerializeField] private float shakeDuration = 0.08f;

        private Tilemap _tilemap;

        // 只记录被打过但没打碎的格子，没记录的格子血量按默认值算
        private readonly Dictionary<Vector3Int, int> _damagedHp = new Dictionary<Vector3Int, int>();
        private readonly List<Vector3> _destroyedPositions = new List<Vector3>();

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();
            SetupCompositeCollider();
        }

        /// <summary>
        /// 把逐格碰撞合并成一整块。
        /// 不合并的话，角色滑过两个格子的交界处会被卡住 —— 表现为「按住方向键突然停住」。
        /// 生成失败会自动回退到逐格碰撞，不会把人掉下去。
        /// </summary>
        private void SetupCompositeCollider()
        {
            TilemapCollider2D tileCollider = GetComponent<TilemapCollider2D>();
            if (tileCollider == null) return;

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;

            CompositeCollider2D composite = GetComponent<CompositeCollider2D>();
            if (composite == null) composite = gameObject.AddComponent<CompositeCollider2D>();

            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;

            tileCollider.usedByComposite = true;
            composite.GenerateGeometry();

            if (composite.pathCount == 0)
            {
                // 兜底：合并没成功就退回逐格碰撞，宁可偶尔卡一下也不能让人穿过地面
                Debug.LogWarning("[DestructibleTerrain] 复合碰撞体生成失败，回退到逐格碰撞。");
                tileCollider.usedByComposite = false;
                composite.enabled = false;
            }
        }

        /// <summary>实现 IDamageable：子弹打中就在这里炸一个圆。</summary>
        public void TakeDamage(int amount, Vector2 hitPoint, Vector2 hitNormal)
        {
            // 命中点落在方块「表面」上，离格子中心还有半格。
            // 不往里推的话，破坏圆可能一个格子都圈不到，看起来就是"打上去没反应"。
            Vector2 normal = hitNormal.sqrMagnitude > 0.0001f ? hitNormal.normalized : Vector2.down;
            Vector2 center = hitPoint - normal * 0.5f;

            // 半径下限 0.55：保证至少能吃到"被打中的那一格"（格子中心距离为 0，半径 0.55 稳吃）。
            float radius = Mathf.Max(0.55f, radiusPerDamage * Mathf.Max(1, amount));

            DestroyInCircle(center, radius, amount);
        }

        /// <summary>在世界坐标 center 处，以 radius 为半径破坏一圈格子。</summary>
        public void DestroyInCircle(Vector2 worldCenter, float radius, int damage)
        {
            if (_tilemap == null) return;

            _destroyedPositions.Clear();

            // 只遍历圆形外接的格子矩形，避免全场扫描
            Vector3Int min = _tilemap.WorldToCell(worldCenter - Vector2.one * radius);
            Vector3Int max = _tilemap.WorldToCell(worldCenter + Vector2.one * radius);

            float sqrRadius = radius * radius;
            int damagePerHit = Mathf.Max(1, damage);

            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (!_tilemap.HasTile(cell)) continue;

                    // 圆心到格子中心的距离超出半径就跳过，这样破坏形状是圆的不是方的
                    Vector3 cellCenter = _tilemap.GetCellCenterWorld(cell);
                    if ((cellCenter - (Vector3)worldCenter).sqrMagnitude > sqrRadius) continue;

                    int hp = _damagedHp.TryGetValue(cell, out int stored) ? stored : defaultTileHp;
                    hp -= damagePerHit;

                    if (hp <= 0)
                    {
                        _damagedHp.Remove(cell);
                        _tilemap.SetTile(cell, null);
                        _destroyedPositions.Add(cellCenter);
                    }
                    else
                    {
                        _damagedHp[cell] = hp;
                    }

                    if (_destroyedPositions.Count >= maxDestroyPerCall) goto Done;
                }
            }

        Done:
            if (_destroyedPositions.Count == 0) return;

            SpawnDebris();

            if (CameraRig.Instance != null)
            {
                CameraRig.Instance.Shake(shakeDuration, shakeStrength);
            }
        }

        private void SpawnDebris()
        {
            if (debrisPrefab == null) return;

            for (int i = 0; i < _destroyedPositions.Count; i++)
            {
                FxPuff.Spawn(debrisPrefab, _destroyedPositions[i]);
            }
        }

        /// <summary>某个世界坐标上是否还有实心瓦片。</summary>
        public bool IsSolidAt(Vector2 worldPos)
        {
            if (_tilemap == null) return false;
            return _tilemap.HasTile(_tilemap.WorldToCell(worldPos));
        }

        /// <summary>把整块地形恢复到满血（重开关卡时用）。</summary>
        public void ResetAllHp()
        {
            _damagedHp.Clear();
        }
    }
}
