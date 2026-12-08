using System.IO;
using Sujiang.Combat;
using Sujiang.Core;
using Sujiang.Enemies;
using Sujiang.FX;
using Sujiang.Player;
using Sujiang.UI;
using Sujiang.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Sujiang.EditorTools
{
    /// <summary>
    /// 一键初始化工程：配好 Layer / Tag / 玩家设置，生成占位美术，并搭出一个能按 ▶ 直接玩的测试场景。
    /// 菜单入口：Sujiang / ① 初始化工程
    /// </summary>
    public static class ProjectBootstrap
    {
        private const string TileDir = "Assets/Resources/Art/Tiles";
        private const string SpriteDir = "Assets/Resources/Art/Characters";
        private const string SceneDir = "Assets/Scenes";
        private const string TestScenePath = SceneDir + "/Level01.unity";

        private static readonly string[] LayerNames =
        {
            "Ground", "OneWayPlatform", "Player", "PlayerBullet",
            "Enemy", "EnemyBullet", "Destructible", "Pickup", "Hazard"
        };

        private static readonly int[] LayerIndices = { 8, 9, 10, 11, 12, 13, 14, 15, 16 };

        private static readonly string[] ExtraTags =
        {
            "Enemy", "Bullet", "Ground", "Pickup", "Destructible", "Boss"
        };

        [MenuItem("Sujiang/① 初始化工程", false, 0)]
        public static void SetupAll()
        {
            Debug.Log("[ProjectBootstrap] 开始初始化工程…");

            EnsureLayers();
            EnsureTags();
            SetupPlayerSettings();

            AssetDatabase.Refresh();

            Sprite groundSprite = GenerateGroundSprite("tile_ground", false);
            Sprite groundTopSprite = GenerateGroundSprite("tile_ground_top", true);
            Sprite playerSprite = GeneratePlayerSprite("player_idle");

            Tile groundTile = CreateTileAsset("Tile_Ground", groundSprite, true);
            Tile groundTopTile = CreateTileAsset("Tile_GroundTop", groundTopSprite, true);

            BuildTestScene(groundTile, groundTopTile, playerSprite);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ProjectBootstrap] 初始化完成，打开 Assets/Scenes/Level01.unity 按 ▶ 就能玩。");
        }

        // ---------------- Layer / Tag / 玩家设置 ----------------

        private static SerializedObject LoadTagManager()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[ProjectBootstrap] 读不到 TagManager.asset");
                return null;
            }

            return new SerializedObject(assets[0]);
        }

        private static void EnsureLayers()
        {
            SerializedObject tagManager = LoadTagManager();
            if (tagManager == null) return;

            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null) return;

            for (int i = 0; i < LayerNames.Length; i++)
            {
                int index = LayerIndices[i];
                if (index < 0 || index >= layers.arraySize) continue;

                SerializedProperty slot = layers.GetArrayElementAtIndex(index);
                if (string.IsNullOrEmpty(slot.stringValue)) slot.stringValue = LayerNames[i];
            }

            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureTags()
        {
            SerializedObject tagManager = LoadTagManager();
            if (tagManager == null) return;

            SerializedProperty tags = tagManager.FindProperty("tags");
            if (tags == null) return;

            for (int i = 0; i < ExtraTags.Length; i++)
            {
                string tag = ExtraTags[i];
                bool exists = false;

                for (int k = 0; k < tags.arraySize; k++)
                {
                    if (tags.GetArrayElementAtIndex(k).stringValue == tag)
                    {
                        exists = true;
                        break;
                    }
                }

                if (exists) continue;

                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }

            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        private static void SetupPlayerSettings()
        {
            // 内部分辨率 480×270，这里设窗口按 4 倍显示
            PlayerSettings.defaultScreenWidth = GameConst.InternalWidth * 3;
            PlayerSettings.defaultScreenHeight = GameConst.InternalHeight * 3;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.productName = "未命名";
            PlayerSettings.companyName = "Sujiang";
        }

        // ---------------- 占位美术 ----------------

        private static Sprite GenerateGroundSprite(string fileName, bool withGrass)
        {
            Color32 rock = new Color32(0x2E, 0x3B, 0x4E, 0xFF);
            Color32 rockDark = new Color32(0x23, 0x2D, 0x3C, 0xFF);
            Color32 rockLight = new Color32(0x3A, 0x4A, 0x60, 0xFF);
            Color32 grass = new Color32(0x4E, 0x7A, 0x62, 0xFF);
            Color32 grassLight = new Color32(0x66, 0x99, 0x77, 0xFF);

            return GenerateSprite(fileName, 16, 16, (x, y) =>
            {
                if (withGrass && y >= 12)
                {
                    return (x % 3 == 0) ? grassLight : grass;
                }

                if ((x * 7 + y * 13) % 11 == 0) return rockLight;
                if ((x * 5 + y * 3) % 7 == 0) return rockDark;
                return rock;
            }, SpriteDir.Replace("Characters", "Tiles"));
        }

        private static Sprite GeneratePlayerSprite(string fileName)
        {
            Color32 body = new Color32(0xE8, 0xE4, 0xD0, 0xFF);
            Color32 bodyDark = new Color32(0xB9, 0xB3, 0x9C, 0xFF);
            Color32 hat = new Color32(0x3E, 0x6B, 0x8A, 0xFF);
            Color32 lantern = new Color32(0xF2, 0xB8, 0x5C, 0xFF);
            Color32 clear = new Color32(0, 0, 0, 0);

            return GenerateSprite(fileName, 32, 32, (x, y) =>
            {
                // 帽子
                if (y >= 25 && y <= 28 && x >= 9 && x <= 22) return hat;

                // 头
                if (x >= 10 && x <= 21 && y >= 18 && y <= 24)
                {
                    return (x == 10 || x == 21) ? bodyDark : body;
                }

                // 身体
                if (x >= 9 && x <= 22 && y >= 6 && y <= 17)
                {
                    return (x == 9 || x == 22) ? bodyDark : body;
                }

                // 腿
                if (y >= 2 && y <= 5 && ((x >= 10 && x <= 13) || (x >= 18 && x <= 21))) return bodyDark;

                // 手提的灯
                if (x >= 24 && x <= 27 && y >= 10 && y <= 13) return lantern;

                return clear;
            }, SpriteDir);
        }

        private delegate Color32 PixelPainter(int x, int y);

        private static Sprite GenerateSprite(string fileName, int width, int height, System.Func<int, int, Color32> painter, string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string path = dir + "/" + fileName + ".png";

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, painter(x, y));
                }
            }

            texture.Apply();

            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            File.WriteAllBytes(path, png);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = GameConst.PPU;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Tile CreateTileAsset(string assetName, Sprite sprite, bool collides)
        {
            string path = TileDir + "/" + assetName + ".asset";
            AssetDatabase.DeleteAsset(path);

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = collides ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tile.color = Color.white;

            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        // ---------------- 测试场景 ----------------

        private static void BuildTestScene(Tile groundTile, Tile groundTopTile, Sprite playerSprite)
        {
            if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- 相机 ----
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = (GameConst.InternalHeight * 0.5f) / GameConst.PPU;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x10, 0x16, 0x22, 0xFF);
            camera.transform.position = new Vector3(0f, -4f, -10f);

            cameraGo.AddComponent<AudioListener>();
            CameraRig rig = cameraGo.AddComponent<CameraRig>();

            // ---- 2D 全局光（URP 2D 没有光的话画面会全黑）----
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;

            // ---- 地形 ----
            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(gridGo.transform, false);

            Tilemap tilemap = groundGo.AddComponent<Tilemap>();
            groundGo.AddComponent<TilemapRenderer>();

            // 刻意不使用 CompositeCollider2D（复合碰撞体）：
            // 1) 脚本建场景时，复合体经常来不及生成形状，存盘后是个空壳，导致整块地形没有碰撞；
            // 2) 本项目地形要「可破坏」，每炸掉一格都要重建复合体，反而更慢；
            // 3) 每格独立碰撞体在删格子时零额外开销，正好契合破坏需求。
            groundGo.AddComponent<TilemapCollider2D>();

            Rigidbody2D groundBody = groundGo.AddComponent<Rigidbody2D>();
            groundBody.bodyType = RigidbodyType2D.Static;

            int groundLayer = LayerMask.NameToLayer("Ground");
            groundGo.layer = groundLayer >= 0 ? groundLayer : 0;

            // 地面：宽 72 格，厚 3 格
            for (int x = -24; x < 48; x++)
            {
                for (int y = -14; y <= -12; y++)
                {
                    Tile tile = (y == -12) ? groundTopTile : groundTile;
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }

            // 三段浮空平台
            AddPlatform(tilemap, groundTopTile, -8, -7, 5);
            AddPlatform(tilemap, groundTopTile, 2, -4, 4);
            AddPlatform(tilemap, groundTopTile, 12, -6, 6);

            // ---- 玩家 ----
            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";

            int playerLayer = LayerMask.NameToLayer("Player");
            playerGo.layer = playerLayer >= 0 ? playerLayer : 0;
            playerGo.transform.position = new Vector3(0f, -10.5f, 0f);

            SpriteRenderer renderer = playerGo.AddComponent<SpriteRenderer>();
            renderer.sprite = playerSprite;

            Rigidbody2D playerBody = playerGo.AddComponent<Rigidbody2D>();
            playerBody.gravityScale = 3.5f;
            playerBody.freezeRotation = true;
            playerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D playerCollider = playerGo.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.75f, 1.5f);

            playerGo.AddComponent<Sujiang.Player.PlayerController>();

            rig.SetTarget(playerGo.transform);

            // ---- 存档 ----
            EditorSceneManager.SaveScene(scene, TestScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TestScenePath, true)
            };

            Debug.Log("[ProjectBootstrap] 测试场景已生成：" + TestScenePath);
        }

        private static void AddPlatform(Tilemap tilemap, Tile tile, int startX, int y, int width)
        {
            for (int x = startX; x < startX + width; x++)
            {
                tilemap.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }

        // ---------------- 第二步：给玩家装枪 ----------------

        [MenuItem("Sujiang/④ 给玩家装枪", false, 10)]
        public static void SetupWeapon()
        {
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";
            const string prefabProjDir = "Assets/Prefabs/Projectiles";

            if (!Directory.Exists(fxDir)) Directory.CreateDirectory(fxDir);
            if (!Directory.Exists(prefabFxDir)) Directory.CreateDirectory(prefabFxDir);
            if (!Directory.Exists(prefabProjDir)) Directory.CreateDirectory(prefabProjDir);

            // ---- 1. 占位图 ----
            Sprite bulletSprite = GenerateSprite("bullet", 8, 4, (x, y) =>
            {
                if (y >= 1 && y <= 2) return new Color32(0xFF, 0xE8, 0x9A, 0xFF);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            Sprite sparkSprite = GenerateSprite("fx_spark", 8, 8, (x, y) =>
            {
                int d = Mathf.Abs(x - 3) + Mathf.Abs(y - 3);
                if (d <= 1) return new Color32(0xFF, 0xFF, 0xFF, 0xFF);
                if (d <= 3) return new Color32(0xFF, 0xC8, 0x5A, 0xFF);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            Sprite flashSprite = GenerateSprite("fx_muzzle", 12, 12, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(5.5f, 5.5f));
                if (d < 2.2f) return new Color32(0xFF, 0xFF, 0xE6, 0xFF);
                if (d < 4.2f) return new Color32(0xFF, 0xC0, 0x50, 0xC8);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            // ---- 2. 特效预制体 ----
            FxPuff hitSpark = CreateFxPrefab("HitSpark", sparkSprite,
                0.10f, 0.6f, 1.6f,
                new Color(1f, 0.95f, 0.7f, 1f), new Color(1f, 0.55f, 0.15f, 0f),
                prefabFxDir);

            FxPuff muzzleFlash = CreateFxPrefab("MuzzleFlash", flashSprite,
                0.07f, 0.7f, 1.8f,
                new Color(1f, 1f, 0.85f, 1f), new Color(1f, 0.7f, 0.2f, 0f),
                prefabFxDir);

            // ---- 3. 子弹预制体 ----
            Bullet bulletPrefab = CreateBulletPrefab(bulletSprite, hitSpark, prefabProjDir + "/Bullet.prefab");

            // ---- 4. 挂到场景里的玩家身上 ----
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 场景里找不到 Tag 为 Player 的物体，先把 Level01 打开再执行。");
                return;
            }

            Transform muzzle = player.transform.Find("Muzzle");
            if (muzzle == null)
            {
                GameObject muzzleGo = new GameObject("Muzzle");
                muzzleGo.transform.SetParent(player.transform, false);
                muzzleGo.transform.localPosition = new Vector3(0.55f, 0.15f, 0f);
                muzzle = muzzleGo.transform;
            }

            PlayerWeapon weapon = player.GetComponent<PlayerWeapon>();
            if (weapon == null) weapon = player.AddComponent<PlayerWeapon>();

            SetObjectRef(weapon, "bulletPrefab", bulletPrefab);
            SetObjectRef(weapon, "muzzle", muzzle);
            SetObjectRef(weapon, "muzzleFlashPrefab", muzzleFlash);

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 装枪完成：子弹 " + prefabProjDir + "/Bullet.prefab");
        }

        private static FxPuff CreateFxPrefab(string name, Sprite sprite,
            float duration, float startScale, float endScale, Color startColor, Color endColor, string dir)
        {
            string path = dir + "/" + name + ".prefab";

            GameObject go = new GameObject(name);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 20;

            FxPuff fx = go.AddComponent<FxPuff>();
            SetFloat(fx, "duration", duration);
            SetFloat(fx, "startScale", startScale);
            SetFloat(fx, "endScale", endScale);
            SetColor(fx, "startColor", startColor);
            SetColor(fx, "endColor", endColor);

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);

            return AssetDatabase.LoadAssetAtPath<FxPuff>(path);
        }

        private static Bullet CreateBulletPrefab(Sprite sprite, FxPuff hitSpark, string path)
        {
            GameObject go = new GameObject("Bullet");
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 15;

            Bullet bullet = go.AddComponent<Bullet>();
            SetObjectRef(bullet, "hitSparkPrefab", hitSpark);
            SetInt(bullet, "hitLayers", BuildHitMask());
            SetFloat(bullet, "lifetime", 2f);
            SetInt(bullet, "maxHits", 1);

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);

            return AssetDatabase.LoadAssetAtPath<Bullet>(path);
        }

        private static int BuildHitMask()
        {
            string[] names = { "Ground", "OneWayPlatform", "Enemy", "Destructible" };
            int mask = 0;

            for (int i = 0; i < names.Length; i++)
            {
                int index = LayerMask.NameToLayer(names[i]);
                if (index >= 0) mask |= 1 << index;
            }

            return mask;
        }

        /// <summary>爆炸伤害能波及的层，含玩家（火箭自伤）。</summary>
        private static int BuildExplosionMask()
        {
            string[] names = { "Ground", "OneWayPlatform", "Enemy", "Destructible", "Player" };
            int mask = 0;

            for (int i = 0; i < names.Length; i++)
            {
                int index = LayerMask.NameToLayer(names[i]);
                if (index >= 0) mask |= 1 << index;
            }

            return mask;
        }

        private static void SetFloat(Object target, string field, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string field, Color value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectRef(Object target, string field, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string field, string value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string field, bool value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(Object target, string field, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[ProjectBootstrap] 字段不存在：" + field); return; }

            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 第三步：让地形可破坏 ----------------

        [MenuItem("Sujiang/⑤ 让地形可破坏", false, 12)]
        public static void SetupDestructibleTerrain()
        {
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";

            if (!Directory.Exists(fxDir)) Directory.CreateDirectory(fxDir);
            if (!Directory.Exists(prefabFxDir)) Directory.CreateDirectory(prefabFxDir);

            Sprite debrisSprite = GenerateSprite("fx_debris", 4, 4, (x, y) =>
            {
                if ((x + y) % 2 == 0) return new Color32(0x4C, 0x5F, 0x7A, 0xFF);
                return new Color32(0x33, 0x42, 0x57, 0xFF);
            }, fxDir);

            FxPuff debris = CreateFxPrefab("Debris", debrisSprite,
                0.22f, 1.4f, 0.4f,
                new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f),
                prefabFxDir);

            GameObject ground = GameObject.Find("Ground");
            if (ground == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 场景里找不到名为 Ground 的物体，先把 Level01 打开。");
                return;
            }

            DestructibleTerrain terrain = ground.GetComponent<DestructibleTerrain>();
            if (terrain == null) terrain = ground.AddComponent<DestructibleTerrain>();

            SetObjectRef(terrain, "debrisPrefab", debris);
            SetInt(terrain, "defaultTileHp", 1);
            SetFloat(terrain, "radiusPerDamage", 0.45f);
            SetFloat(terrain, "shakeStrength", 0.12f);
            SetFloat(terrain, "shakeDuration", 0.08f);

            EditorSceneManager.MarkSceneDirty(ground.scene);
            EditorSceneManager.SaveScene(ground.scene);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 地形现在可破坏了：子弹打上去会炸掉格子。");
        }

        // ---------------- 第五步：敌人与玩家血量 ----------------

        [MenuItem("Sujiang/⑥ 生成敌人并给玩家加血", false, 14)]
        public static void SetupEnemies()
        {
            // 先确保打开的是测试场景，否则摆进去的东西会落在别的场景里
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != TestScenePath)
            {
                if (!File.Exists(TestScenePath))
                {
                    Debug.LogError("[ProjectBootstrap] 找不到测试场景，先点「① 初始化工程」。");
                    return;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                scene = EditorSceneManager.OpenScene(TestScenePath);
                Debug.Log("[ProjectBootstrap] 已自动切到 " + TestScenePath);
            }

            const string enemyDir = "Assets/Resources/Art/Enemies";
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabEnemyDir = "Assets/Prefabs/Enemies";
            const string prefabFxDir = "Assets/Prefabs/FX";

            string[] dirs = { enemyDir, fxDir, prefabEnemyDir, prefabFxDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i])) Directory.CreateDirectory(dirs[i]);
            }

            // ---- 1. 地面敌人占位图 ----
            Sprite enemySprite = GenerateSprite("enemy_fog", 32, 32, (x, y) =>
            {
                float dx = x - 15.5f;
                float dy = y - 15.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d > 14f) return new Color32(0, 0, 0, 0);
                if (d > 11.5f) return new Color32(0x46, 0x64, 0x78, 0xFF);
                if ((x * 3 + y * 5) % 11 == 0) return new Color32(0x86, 0xA8, 0xBC, 0xFF);
                return new Color32(0x6B, 0x8C, 0xA0, 0xFF);
            }, enemyDir);

            // ---- 2. 死亡雾团特效 ----
            Sprite burstSprite = GenerateSprite("fx_fog_burst", 16, 16, (x, y) =>
            {
                float dx = x - 7.5f;
                float dy = y - 7.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d > 7.5f) return new Color32(0, 0, 0, 0);
                if (d > 4.5f) return new Color32(0x9A, 0xB6, 0xC8, 0x90);
                return new Color32(0xC8, 0xDC, 0xE8, 0xD0);
            }, fxDir);

            FxPuff deathFx = CreateFxPrefab("FogBurst", burstSprite,
                0.35f, 0.8f, 2.2f,
                new Color(0.85f, 0.93f, 1f, 1f), new Color(0.7f, 0.85f, 1f, 0f),
                prefabFxDir);

            FxPuff hitSpark = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/HitSpark.prefab");

            // ---- 3. 敌人预制体 ----
            string prefabPath = prefabEnemyDir + "/EnemyFog.prefab";

            GameObject temp = new GameObject("EnemyFog");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            temp.layer = enemyLayer >= 0 ? enemyLayer : 0;

            SpriteRenderer renderer = temp.AddComponent<SpriteRenderer>();
            renderer.sprite = enemySprite;
            renderer.sortingOrder = 5;

            Rigidbody2D body = temp.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D box = temp.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.1f, 1.1f);

            PatrolEnemy enemy = temp.AddComponent<PatrolEnemy>();
            SetInt(enemy, "maxHp", 3);
            SetInt(enemy, "contactDamage", 1);
            SetFloat(enemy, "patrolSpeed", 2f);
            SetFloat(enemy, "chaseSpeed", 3.6f);
            SetFloat(enemy, "detectRadius", 7f);
            SetObjectRef(enemy, "hitSparkPrefab", hitSpark);
            SetObjectRef(enemy, "deathFxPrefab", deathFx);

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) SetInt(enemy, "groundLayer", 1 << groundLayer);

            PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);

            // ---- 4. 场景里放两只 ----

            if (GameObject.Find("EnemyFog") == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab != null)
                {
                    GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    a.transform.position = new Vector3(-8f, -10.8f, 0f);

                    GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    b.transform.position = new Vector3(10f, -10.8f, 0f);
                }
            }

            // ---- 5. 玩家血量 ----
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                if (health == null) health = player.AddComponent<PlayerHealth>();
                SetObjectRef(health, "hurtFxPrefab", hitSpark);
            }

            if (scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 敌人已生成，玩家血量已加。按 ▶ 去打两只地面敌人。");
        }

        // ---------------- 第六步：给敌人加枪 ----------------

        [MenuItem("Sujiang/⑦ 给敌人加枪", false, 16)]
        public static void SetupEnemyWeapon()
        {
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";
            const string prefabProjDir = "Assets/Prefabs/Projectiles";
            const string enemyPrefabPath = "Assets/Prefabs/Enemies/EnemyFog.prefab";

            string[] dirs = { fxDir, prefabFxDir, prefabProjDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i])) Directory.CreateDirectory(dirs[i]);
            }

            if (!File.Exists(enemyPrefabPath))
            {
                Debug.LogError("[ProjectBootstrap] 找不到 EnemyFog.prefab，先点「⑥ 生成敌人并给玩家加血」。");
                return;
            }

            // ---- 1. 敌方子弹图 ----
            Sprite bulletSprite = GenerateSprite("bullet_enemy", 8, 4, (x, y) =>
            {
                if (y >= 1 && y <= 2) return new Color32(0xFF, 0x9A, 0x5A, 0xFF);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            FxPuff hitSpark = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/HitSpark.prefab");
            FxPuff muzzleFlash = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/MuzzleFlash.prefab");

            // ---- 2. 敌方子弹预制体（只打玩家和地形，不打自己人）----
            const string enemyBulletPath = prefabProjDir + "/EnemyBullet.prefab";
            Bullet bulletPrefab = AssetDatabase.LoadAssetAtPath<Bullet>(enemyBulletPath);

            if (bulletPrefab == null)
            {
                GameObject tempBullet = new GameObject("EnemyBullet");

                SpriteRenderer renderer = tempBullet.AddComponent<SpriteRenderer>();
                renderer.sprite = bulletSprite;
                renderer.sortingOrder = 15;

                Bullet bullet = tempBullet.AddComponent<Bullet>();
                SetObjectRef(bullet, "hitSparkPrefab", hitSpark);
                SetInt(bullet, "hitLayers", BuildEnemyBulletMask());
                SetFloat(bullet, "lifetime", 3f);
                SetInt(bullet, "maxHits", 1);

                PrefabUtility.SaveAsPrefabAsset(tempBullet, enemyBulletPath);
                Object.DestroyImmediate(tempBullet);

                bulletPrefab = AssetDatabase.LoadAssetAtPath<Bullet>(enemyBulletPath);
            }

            // ---- 3. 给敌人预制体挂武器 ----
            GameObject root = PrefabUtility.LoadPrefabContents(enemyPrefabPath);

            EnemyWeapon weapon = root.GetComponent<EnemyWeapon>();
            if (weapon == null) weapon = root.AddComponent<EnemyWeapon>();

            SetObjectRef(weapon, "bulletPrefab", bulletPrefab);
            SetObjectRef(weapon, "muzzleFlashPrefab", muzzleFlash);
            SetInt(weapon, "damage", 1);
            SetFloat(weapon, "bulletSpeed", 14f);
            SetFloat(weapon, "fireRange", 9f);
            SetFloat(weapon, "fireInterval", 1.5f);
            SetFloat(weapon, "firstShotDelay", 0.9f);

            PrefabUtility.SaveAsPrefabAsset(root, enemyPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 敌人已经会开枪了。按 ▶ 试试。");
        }

        private static int BuildEnemyBulletMask()
        {
            string[] names = { "Ground", "Player", "Destructible", "OneWayPlatform" };
            int mask = 0;

            for (int i = 0; i < names.Length; i++)
            {
                int index = LayerMask.NameToLayer(names[i]);
                if (index >= 0) mask |= 1 << index;
            }

            return mask;
        }

        // ---------------- 第七步：终点与关卡流程 ----------------

        [MenuItem("Sujiang/⑧ 加终点与关卡流程", false, 18)]
        public static void SetupLevelGoal()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.path != TestScenePath)
            {
                if (!File.Exists(TestScenePath))
                {
                    Debug.LogError("[ProjectBootstrap] 找不到测试场景，先点「① 初始化工程」。");
                    return;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                scene = EditorSceneManager.OpenScene(TestScenePath);
            }

            // ---- 关卡流程 ----
            if (GameObject.Find("LevelFlow") == null)
            {
                GameObject flowGo = new GameObject("LevelFlow");
                LevelFlow flow = flowGo.AddComponent<LevelFlow>();
                SetInt(flow, "levelIndex", 1);
            }

            // ---- 终点标记 ----
            if (GameObject.Find("Goal") == null)
            {
                Sprite lantern = GenerateSprite("goal_marker", 16, 16, (x, y) =>
                {
                    float dx = x - 7.5f;
                    float dy = y - 7.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    if (d > 7f) return new Color32(0, 0, 0, 0);
                    if (d > 4.5f) return new Color32(0xC8, 0x7A, 0x2A, 0xFF);
                    if (d > 2.2f) return new Color32(0xFF, 0xC8, 0x5A, 0xFF);
                    return new Color32(0xFF, 0xF0, 0xB0, 0xFF);
                }, "Assets/Resources/Art/FX");

                GameObject goalGo = new GameObject("Goal");
                goalGo.transform.position = new Vector3(34f, -10.4f, 0f);

                SpriteRenderer renderer = goalGo.AddComponent<SpriteRenderer>();
                renderer.sprite = lantern;
                renderer.sortingOrder = 6;

                BoxCollider2D box = goalGo.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.4f, 2.6f);
                box.isTrigger = true;

                goalGo.AddComponent<Goal>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProjectBootstrap] 终点与关卡流程就位。按 ▶ 往右走到终点试试。");
        }

        // ---------------- 第八步：主菜单场景 ----------------

        [MenuItem("Sujiang/⑨ 生成主菜单场景", false, 30)]
        public static void SetupMainMenuScene()
        {
            const string menuScenePath = "Assets/Scenes/MainMenu.unity";

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(menuScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                GameObject cameraGo = new GameObject("Main Camera");
                cameraGo.tag = "MainCamera";

                Camera camera = cameraGo.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(0x0C, 0x12, 0x1A, 0xFF);
                camera.transform.position = new Vector3(0f, 0f, -10f);

                cameraGo.AddComponent<AudioListener>();

                GameObject menuGo = new GameObject("MainMenu");
                menuGo.AddComponent<MainMenuUI>();

                EditorSceneManager.SaveScene(scene, menuScenePath);
            }

            // 主菜单放第一个，进游戏先看到它
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(menuScenePath, true),
                new EditorBuildSettingsScene(TestScenePath, true)
            };

            if (File.Exists(TestScenePath)) EditorSceneManager.OpenScene(TestScenePath);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 主菜单场景已生成，并设为启动场景。");
        }

        // ---------------- 画地图辅助 ----------------

        [MenuItem("Sujiang/⑩ 清空地形（重画前用）", false, 34)]
        public static void ClearGroundTiles()
        {
            GameObject ground = GameObject.Find("Ground");

            if (ground == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 场景里找不到 Ground，先打开 Level01。");
                return;
            }

            Tilemap tilemap = ground.GetComponent<Tilemap>();
            if (tilemap == null)
            {
                Debug.LogWarning("[ProjectBootstrap] Ground 上没有 Tilemap 组件。");
                return;
            }

            if (!EditorUtility.DisplayDialog("清空地形", "确定要删掉 Ground 上的所有瓦片吗？\n（可以先 Ctrl+S 存一份）", "清空", "取消"))
            {
                return;
            }

            tilemap.ClearAllTiles();

            EditorSceneManager.MarkSceneDirty(ground.scene);
            EditorSceneManager.SaveScene(ground.scene);

            Debug.Log("[ProjectBootstrap] Ground 已清空，可以用 Tile Palette 重新画了。");
        }

        [MenuItem("Sujiang/⑪ 铺一条地面（从当前选区左右各 20 格）", false, 35)]
        public static void DrawGroundStrip()
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground == null) return;

            Tilemap tilemap = ground.GetComponent<Tilemap>();
            if (tilemap == null) return;

            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Resources/Art/Tiles/Tile_GroundTop.asset");
            if (tile == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 找不到 Tile_GroundTop，先点「① 初始化工程」。");
                return;
            }

            // 沿玩家当前高度往下铺 3 格厚、左右各 20 格
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Vector3 center = player != null ? player.transform.position : new Vector3(0f, -11f, 0f);
            Vector3Int baseCell = tilemap.WorldToCell(center + Vector3.down * 1.2f);

            for (int x = baseCell.x - 20; x <= baseCell.x + 20; x++)
            {
                for (int y = baseCell.y - 2; y <= baseCell.y; y++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }

            EditorSceneManager.MarkSceneDirty(ground.scene);
            EditorSceneManager.SaveScene(ground.scene);

            Debug.Log("[ProjectBootstrap] 已在玩家下方铺了一条 41 格宽的地面。");
        }

        // ---------------- 第九步：飞行敌人 ----------------

        [MenuItem("Sujiang/⑫ 生成飞行敌人", false, 15)]
        public static void SetupFlyingEnemy()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.path != TestScenePath)
            {
                if (!File.Exists(TestScenePath))
                {
                    Debug.LogError("[ProjectBootstrap] 找不到测试场景，先点「① 初始化工程」。");
                    return;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                scene = EditorSceneManager.OpenScene(TestScenePath);
            }

            const string enemyDir = "Assets/Resources/Art/Enemies";
            const string prefabEnemyDir = "Assets/Prefabs/Enemies";
            const string prefabFxDir = "Assets/Prefabs/FX";

            if (!Directory.Exists(enemyDir)) Directory.CreateDirectory(enemyDir);
            if (!Directory.Exists(prefabEnemyDir)) Directory.CreateDirectory(prefabEnemyDir);

            // 飞行敌人占位图：椭圆身体 + 两侧薄翼，半透明
            Sprite sprite = GenerateSprite("enemy_bird", 32, 32, (x, y) =>
            {
                float dx = (x - 15.5f) / 10f;
                float dy = (y - 16f) / 6.5f;
                float d = dx * dx + dy * dy;

                if (d <= 1f)
                {
                    if ((x + y) % 7 == 0) return new Color32(0xD8, 0xF0, 0xF8, 0xE0);
                    return new Color32(0x8F, 0xC0, 0xD0, 0xD0);
                }

                float wx = Mathf.Abs(x - 15.5f);
                if (y >= 13 && y <= 20 && wx > 9f && wx < 15f)
                {
                    return new Color32(0x9A, 0xC8, 0xD8, 0x99);
                }

                return new Color32(0, 0, 0, 0);
            }, enemyDir);

            FxPuff hitSpark = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/HitSpark.prefab");
            FxPuff deathFx = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/FogBurst.prefab");

            string prefabPath = prefabEnemyDir + "/EnemyBird.prefab";

            GameObject temp = new GameObject("EnemyBird");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            temp.layer = enemyLayer >= 0 ? enemyLayer : 0;

            SpriteRenderer renderer = temp.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 6;

            Rigidbody2D body = temp.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D circle = temp.AddComponent<CircleCollider2D>();
            circle.radius = 0.45f;

            FlyingEnemy enemy = temp.AddComponent<FlyingEnemy>();
            SetInt(enemy, "maxHp", 2);
            SetInt(enemy, "contactDamage", 1);
            SetFloat(enemy, "wanderSpeed", 2.5f);
            SetFloat(enemy, "patrolRadius", 3f);
            SetFloat(enemy, "waveAmplitude", 1.3f);
            SetFloat(enemy, "waveFrequency", 0.7f);
            SetFloat(enemy, "detectRadius", 7f);
            SetFloat(enemy, "diveSpeed", 9f);
            SetFloat(enemy, "stunDuration", 1.2f);
            SetObjectRef(enemy, "hitSparkPrefab", hitSpark);
            SetObjectRef(enemy, "deathFxPrefab", deathFx);

            PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);

            if (GameObject.Find("EnemyBird") == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab != null)
                {
                    GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    a.transform.position = new Vector3(4f, -7.5f, 0f);

                    GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    b.transform.position = new Vector3(16f, -8.5f, 0f);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProjectBootstrap] 飞行敌人已生成：空中两只，会俯冲，撞墙会眩晕。");
        }

        // ---------------- 武器 ----------------

        [MenuItem("Sujiang/⑬ 生成武器（4 种）", false, 17)]
        public static void SetupWeapons()
        {
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";
            const string prefabProjDir = "Assets/Prefabs/Projectiles";
            const string weaponDir = "Assets/Resources/Data/Weapons";

            string[] dirs = { fxDir, prefabFxDir, prefabProjDir, weaponDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i])) Directory.CreateDirectory(dirs[i]);
            }

            FxPuff hitSpark = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/HitSpark.prefab");

            // 爆炸特效
            Sprite boomSprite = GenerateSprite("fx_boom", 24, 24, (x, y) =>
            {
                float dx = x - 11.5f;
                float dy = y - 11.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d > 11f) return new Color32(0, 0, 0, 0);
                if (d > 8f) return new Color32(0xC8, 0x50, 0x20, 0xB0);
                if (d > 4.5f) return new Color32(0xFF, 0x9A, 0x30, 0xE0);
                return new Color32(0xFF, 0xE6, 0x8A, 0xFF);
            }, fxDir);

            FxPuff explosionFx = CreateFxPrefab("Explosion", boomSprite,
                0.28f, 0.5f, 2.6f,
                new Color(1f, 0.95f, 0.8f, 1f), new Color(1f, 0.4f, 0.1f, 0f),
                prefabFxDir);

            // 子弹图
            Sprite sPistol = AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "/bullet.png");
            Sprite sSmg = GenerateSprite("bullet_smg", 6, 3, (x, y) =>
            {
                if (y == 1) return new Color32(0x9A, 0xE0, 0xFF, 0xFF);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            Sprite sPellet = GenerateSprite("bullet_pellet", 4, 3, (x, y) =>
            {
                if (y == 1) return new Color32(0xFF, 0xB0, 0x60, 0xFF);
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            Sprite sRocket = GenerateSprite("bullet_rocket", 12, 6, (x, y) =>
            {
                if (y >= 2 && y <= 3)
                {
                    if (x >= 9) return new Color32(0xFF, 0xF0, 0xA0, 0xFF);
                    return new Color32(0xE0, 0x60, 0x30, 0xFF);
                }
                return new Color32(0, 0, 0, 0);
            }, fxDir);

            // 子弹预制体（每次都重建，保证弹道参数是最新的）
            Bullet bPistol = CreateBulletVariant(prefabProjDir + "/Bullet.prefab", sPistol, hitSpark, explosionFx, 2f, 0.8f, 1.8f, 0.3f, 0f);
            Bullet bSmg = CreateBulletVariant(prefabProjDir + "/Bullet_Smg.prefab", sSmg, hitSpark, explosionFx, 1.6f, 0.9f, 2.1f, 0.4f, 0f);
            Bullet bShotgun = CreateBulletVariant(prefabProjDir + "/Bullet_Shotgun.prefab", sPellet, hitSpark, explosionFx, 0.45f, 0.7f, 2.4f, 0.45f, 0f);
            Bullet bRocket = CreateBulletVariant(prefabProjDir + "/Bullet_Rocket.prefab", sRocket, hitSpark, explosionFx, 3f, 0.15f, 1.2f, 0.05f, 1.6f);

            // 武器资产（枪口高度压到 0.1 格，让子弹从两格方块中间射出）
            WeaponDefinition wPistol = CreateWeapon("Weapon_Pistol", "手枪", bPistol, 1, 0.12f, 26f, 1, 0f, 0.04f, 0.1f);
            WeaponDefinition wSmg = CreateWeapon("Weapon_Smg", "冲锋枪", bSmg, 1, 0.065f, 30f, 1, 4f, 0.025f, 0.1f);
            WeaponDefinition wShotgun = CreateWeapon("Weapon_Shotgun", "霰弹枪", bShotgun, 1, 0.6f, 22f, 5, 24f, 0.12f, 0.1f);
            WeaponDefinition wRocket = CreateWeapon("Weapon_Rocket", "火箭筒", bRocket, 3, 0.95f, 18f, 1, 0f, 0.16f, 0.1f);

            // 挂到玩家身上
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 场景里找不到 Player，武器资产已生成，但没挂上。先把 Level01 打开再点一次。");
                AssetDatabase.SaveAssets();
                return;
            }

            PlayerWeapon weaponComp = player.GetComponent<PlayerWeapon>();
            if (weaponComp == null) weaponComp = player.AddComponent<PlayerWeapon>();

            // 只给初始武器，其余靠掉落 / 要塞 / 商人获得
            SetObjectRef(weaponComp, "startWeapon", wPistol);

            if (player.GetComponent<PlayerInteractor>() == null) player.AddComponent<PlayerInteractor>();

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProjectBootstrap] 4 种武器已生成并挂到玩家：1 手枪 / 2 冲锋枪 / 3 霰弹枪 / 4 火箭筒，Q 或滚轮切换。");
        }

        private static Bullet CreateBulletVariant(string path, Sprite sprite, FxPuff hitSpark, FxPuff explosionFx,
            float lifetime, float waveAmp, float waveFreq, float drift, float explosionRadius)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(path));

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 15;

            Bullet bullet = go.AddComponent<Bullet>();
            SetObjectRef(bullet, "hitSparkPrefab", hitSpark);
            SetInt(bullet, "hitLayers", BuildHitMask());
            SetFloat(bullet, "lifetime", lifetime);
            SetInt(bullet, "maxHits", 1);
            SetFloat(bullet, "waveAmplitude", waveAmp);
            SetFloat(bullet, "waveFrequency", waveFreq);
            SetFloat(bullet, "randomDrift", drift);
            SetFloat(bullet, "explosionRadius", explosionRadius);
            SetObjectRef(bullet, "explosionFxPrefab", explosionFx);

            // 有爆炸的子弹，爆炸范围要把玩家也算进去 —— 贴脸轰自己会死
            if (explosionRadius > 0.01f) SetInt(bullet, "explosionLayers", BuildExplosionMask());

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);

            return AssetDatabase.LoadAssetAtPath<Bullet>(path);
        }

        private static WeaponDefinition CreateWeapon(string assetName, string display, Bullet bullet,
            int damage, float interval, float speed, int pellets, float spread, float shake, float muzzleOffset)
        {
            string path = "Assets/Resources/Data/Weapons/" + assetName + ".asset";

            WeaponDefinition weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (weapon == null)
            {
                weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
                AssetDatabase.CreateAsset(weapon, path);
            }

            SetString(weapon, "displayName", display);
            SetObjectRef(weapon, "bulletPrefab", bullet);
            SetInt(weapon, "damage", damage);
            SetFloat(weapon, "fireInterval", interval);
            SetFloat(weapon, "bulletSpeed", speed);
            SetInt(weapon, "pelletsPerShot", pellets);
            SetFloat(weapon, "spreadAngle", spread);
            SetFloat(weapon, "shakePerShot", shake);
            SetFloat(weapon, "muzzleHeightOffset", muzzleOffset);
            SetString(weapon, "shootSfx", "shoot");

            EditorUtility.SetDirty(weapon);
            return weapon;
        }

        // ---------------- 新敌人 ----------------

        [MenuItem("Sujiang/⑭ 生成新敌人（自爆兵 / 冲锋兵）", false, 19)]
        public static void SetupNewEnemies()
        {
            const string enemyDir = "Assets/Resources/Art/Enemies";
            const string prefabEnemyDir = "Assets/Prefabs/Enemies";
            const string prefabFxDir = "Assets/Prefabs/FX";

            string[] dirs = { enemyDir, prefabEnemyDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i])) Directory.CreateDirectory(dirs[i]);
            }

            FxPuff hitSpark = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/HitSpark.prefab");
            FxPuff deathFx = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/FogBurst.prefab");
            FxPuff explosionFx = AssetDatabase.LoadAssetAtPath<FxPuff>(prefabFxDir + "/Explosion.prefab");

            // ---- 自爆兵 ----
            Sprite bomberSprite = GenerateSprite("enemy_bomber", 32, 32, (x, y) =>
            {
                float dx = x - 15.5f;
                float dy = y - 15.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d > 13f) return new Color32(0, 0, 0, 0);
                if (d > 10f) return new Color32(0x6B, 0x2A, 0x22, 0xFF);
                if (d > 6f) return new Color32(0xA8, 0x3C, 0x2C, 0xFF);
                return new Color32(0xE0, 0x6A, 0x3A, 0xFF);
            }, enemyDir);

            GameObject bomber = new GameObject("EnemyBomber");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            bomber.layer = enemyLayer >= 0 ? enemyLayer : 0;

            SpriteRenderer br = bomber.AddComponent<SpriteRenderer>();
            br.sprite = bomberSprite;
            br.sortingOrder = 5;

            Rigidbody2D bBody = bomber.AddComponent<Rigidbody2D>();
            bBody.gravityScale = 3.5f;
            bBody.freezeRotation = true;

            BoxCollider2D bCol = bomber.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(1f, 1f);

            BomberEnemy bomberComp = bomber.AddComponent<BomberEnemy>();
            SetInt(bomberComp, "maxHp", 2);
            SetInt(bomberComp, "contactDamage", 0);
            SetFloat(bomberComp, "chaseSpeed", 4.5f);
            SetFloat(bomberComp, "detectRadius", 9f);
            SetFloat(bomberComp, "fuseTime", 0.5f);
            SetFloat(bomberComp, "explodeRadius", 2f);
            SetInt(bomberComp, "explodeDamage", 2);
            SetObjectRef(bomberComp, "hitSparkPrefab", hitSpark);
            SetObjectRef(bomberComp, "deathFxPrefab", deathFx);
            SetObjectRef(bomberComp, "explodeFxPrefab", explosionFx);

            string bomberPath = prefabEnemyDir + "/EnemyBomber.prefab";
            PrefabUtility.SaveAsPrefabAsset(bomber, bomberPath);
            Object.DestroyImmediate(bomber);

            // ---- 冲锋兵 ----
            Sprite chargerSprite = GenerateSprite("enemy_charger", 32, 32, (x, y) =>
            {
                if (x < 4 || x > 27 || y < 6 || y > 25) return new Color32(0, 0, 0, 0);

                // 尖头朝右的楔形
                int edge = 27 - (int)((y - 6) * 1.1f);
                if (x > edge) return new Color32(0, 0, 0, 0);

                if (x < 8) return new Color32(0x3E, 0x5A, 0x4A, 0xFF);
                if ((x + y) % 6 == 0) return new Color32(0x8F, 0xC8, 0x9A, 0xFF);
                return new Color32(0x5E, 0x8A, 0x6A, 0xFF);
            }, enemyDir);

            GameObject charger = new GameObject("EnemyCharger");
            charger.layer = enemyLayer >= 0 ? enemyLayer : 0;

            SpriteRenderer cr = charger.AddComponent<SpriteRenderer>();
            cr.sprite = chargerSprite;
            cr.sortingOrder = 5;

            Rigidbody2D cBody = charger.AddComponent<Rigidbody2D>();
            cBody.gravityScale = 3.5f;
            cBody.freezeRotation = true;

            BoxCollider2D cCol = charger.AddComponent<BoxCollider2D>();
            cCol.size = new Vector2(1.1f, 1.1f);

            ChargerEnemy chargerComp = charger.AddComponent<ChargerEnemy>();
            SetInt(chargerComp, "maxHp", 4);
            SetInt(chargerComp, "contactDamage", 1);
            SetFloat(chargerComp, "patrolSpeed", 1.6f);
            SetFloat(chargerComp, "detectRadius", 8f);
            SetFloat(chargerComp, "windupTime", 0.45f);
            SetFloat(chargerComp, "chargeSpeed", 10f);
            SetFloat(chargerComp, "stunTime", 1f);
            SetObjectRef(chargerComp, "hitSparkPrefab", hitSpark);
            SetObjectRef(chargerComp, "deathFxPrefab", deathFx);

            string chargerPath = prefabEnemyDir + "/EnemyCharger.prefab";
            PrefabUtility.SaveAsPrefabAsset(charger, chargerPath);
            Object.DestroyImmediate(charger);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 新敌人预制体已生成：EnemyBomber（自爆）、EnemyCharger（冲锋）。");
        }

        // ---------------- 关卡 2 / 3 ----------------

        [MenuItem("Sujiang/⑮ 生成关卡 2 和 3", false, 21)]
        public static void SetupExtraLevels()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildLevel("Assets/Scenes/Level02.unity", 2, 2);
            BuildLevel("Assets/Scenes/Level03.unity", 3, 3);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene(TestScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/Level02.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Level03.unity", true)
            };

            if (File.Exists(TestScenePath)) EditorSceneManager.OpenScene(TestScenePath);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 关卡 2、3 已生成，并加入 Build Settings。");
        }

        private static void BuildLevel(string scenePath, int levelIndex, int layout)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- 相机 ----
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = (GameConst.InternalHeight * 0.5f) / GameConst.PPU;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x10, 0x16, 0x22, 0xFF);
            camera.transform.position = new Vector3(0f, -4f, -10f);

            cameraGo.AddComponent<AudioListener>();
            CameraRig rig = cameraGo.AddComponent<CameraRig>();

            // ---- 灯光 ----
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;

            // ---- 地形 ----
            GameObject gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            GameObject groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(gridGo.transform, false);

            Tilemap tilemap = groundGo.AddComponent<Tilemap>();
            groundGo.AddComponent<TilemapRenderer>();
            groundGo.AddComponent<TilemapCollider2D>();

            Rigidbody2D groundBody = groundGo.AddComponent<Rigidbody2D>();
            groundBody.bodyType = RigidbodyType2D.Static;

            int groundLayer = LayerMask.NameToLayer("Ground");
            groundGo.layer = groundLayer >= 0 ? groundLayer : 0;

            DestructibleTerrain terrain = groundGo.AddComponent<DestructibleTerrain>();
            SetInt(terrain, "defaultTileHp", 1);
            SetFloat(terrain, "radiusPerDamage", 0.45f);
            SetObjectRef(terrain, "debrisPrefab", AssetDatabase.LoadAssetAtPath<FxPuff>("Assets/Prefabs/FX/Debris.prefab"));

            FillLevelLayout(tilemap, layout);

            // ---- 玩家 ----
            GameObject playerGo = CreatePlayerObject(rig);

            // ---- 关卡流程 ----
            GameObject flowGo = new GameObject("LevelFlow");
            LevelFlow flow = flowGo.AddComponent<LevelFlow>();
            SetInt(flow, "levelIndex", levelIndex);

            // ---- 终点 ----
            Sprite goalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/FX/goal_marker.png");
            GameObject goalGo = new GameObject("Goal");
            goalGo.transform.position = new Vector3(layout == 2 ? 46f : 52f, -6f, 0f);

            SpriteRenderer goalRenderer = goalGo.AddComponent<SpriteRenderer>();
            goalRenderer.sprite = goalSprite;
            goalRenderer.sortingOrder = 6;

            BoxCollider2D goalBox = goalGo.AddComponent<BoxCollider2D>();
            goalBox.size = new Vector2(1.4f, 2.6f);
            goalBox.isTrigger = true;

            goalGo.AddComponent<Goal>();

            // ---- 敌人 ----
            SpawnEnemiesForLevel(layout);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void FillLevelLayout(Tilemap tilemap, int layout)
        {
            Tile top = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Resources/Art/Tiles/Tile_GroundTop.asset");
            Tile fill = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Resources/Art/Tiles/Tile_Ground.asset");

            if (top == null || fill == null)
            {
                Debug.LogError("[ProjectBootstrap] 找不到瓦片资产，先点「① 初始化工程」。");
                return;
            }

            if (layout == 2)
            {
                // 关卡 2：起伏地形 + 两处深坑 + 空中平台
                int[] heights = { -11, -11, -11, -9, -9, -7, -7, -7, -10, -10, -12, -12, -12, -9, -9, -9, -11, -11 };
                int x = -20;

                for (int seg = 0; seg < heights.Length; seg++)
                {
                    int h = heights[seg];
                    int width = 4;

                    for (int i = 0; i < width; i++, x++)
                    {
                        for (int y = h - 2; y <= h; y++)
                        {
                            tilemap.SetTile(new Vector3Int(x, y, 0), y == h ? top : fill);
                        }
                    }

                    // 坑
                    if (seg == 4 || seg == 9) x += 3;
                }

                // 空中平台
                AddPlatform(tilemap, top, 2, -4, 4);
                AddPlatform(tilemap, top, 20, -2, 5);
            }
            else
            {
                // 关卡 3：长平地 + 高台 + 竖井
                for (int x = -20; x < 56; x++)
                {
                    for (int y = -13; y <= -11; y++)
                    {
                        tilemap.SetTile(new Vector3Int(x, y, 0), y == -11 ? top : fill);
                    }
                }

                // 左高台
                for (int x = -6; x < 2; x++)
                {
                    for (int y = -10; y <= -7; y++)
                    {
                        tilemap.SetTile(new Vector3Int(x, y, 0), y == -7 ? top : fill);
                    }
                }

                // 右侧竖井两侧墙
                for (int y = -10; y <= 2; y++)
                {
                    tilemap.SetTile(new Vector3Int(30, y, 0), fill);
                    tilemap.SetTile(new Vector3Int(34, y, 0), fill);
                }

                AddPlatform(tilemap, top, 14, -6, 4);
                AddPlatform(tilemap, top, 40, -4, 4);
            }
        }

        private static GameObject CreatePlayerObject(CameraRig rig)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";

            int playerLayer = LayerMask.NameToLayer("Player");
            playerGo.layer = playerLayer >= 0 ? playerLayer : 0;
            playerGo.transform.position = new Vector3(0f, -9.5f, 0f);

            SpriteRenderer renderer = playerGo.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/Characters/player_idle.png");

            Rigidbody2D body = playerGo.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D box = playerGo.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.75f, 1.5f);

            playerGo.AddComponent<Sujiang.Player.PlayerController>();

            PlayerHealth health = playerGo.AddComponent<PlayerHealth>();
            SetObjectRef(health, "hurtFxPrefab", AssetDatabase.LoadAssetAtPath<FxPuff>("Assets/Prefabs/FX/HitSpark.prefab"));

            GameObject muzzleGo = new GameObject("Muzzle");
            muzzleGo.transform.SetParent(playerGo.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0.55f, 0.15f, 0f);

            PlayerWeapon weapon = playerGo.AddComponent<PlayerWeapon>();
            SetObjectRef(weapon, "muzzle", muzzleGo.transform);
            SetObjectRef(weapon, "startWeapon",
                AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Resources/Data/Weapons/Weapon_Pistol.asset"));

            playerGo.AddComponent<PlayerInteractor>();

            rig.SetTarget(playerGo.transform);
            return playerGo;
        }

        private static void SpawnEnemiesForLevel(int layout)
        {
            GameObject fog = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/EnemyFog.prefab");
            GameObject bomber = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/EnemyBomber.prefab");
            GameObject charger = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/EnemyCharger.prefab");

            if (layout == 2)
            {
                Place(fog, -6f, -8f);
                Place(charger, 12f, -8f);
                Place(bomber, 24f, -9f);
                Place(fog, 34f, -9f);
            }
            else
            {
                Place(fog, -12f, -9f);
                Place(charger, 6f, -9f);
                Place(bomber, 20f, -9f);
                Place(fog, 40f, -9f);
                Place(fog, 46f, -9f);
            }
        }

        private static void Place(GameObject prefab, float x, float y)
        {
            if (prefab == null) return;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = new Vector3(x, y, 0f);
        }

        // ---------------- 武器掉落 ----------------

        [MenuItem("Sujiang/⑯ 配置武器掉落", false, 16)]
        public static void SetupWeaponDrops()
        {
            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";
            const string prefabEnemyDir = "Assets/Prefabs/Enemies";

            if (!Directory.Exists(fxDir)) Directory.CreateDirectory(fxDir);
            if (!Directory.Exists(prefabFxDir)) Directory.CreateDirectory(prefabFxDir);

            // 拾取物图标：一个箱子
            Sprite crateSprite = GenerateSprite("pickup_weapon", 16, 16, (x, y) =>
            {
                if (x < 2 || x > 13 || y < 2 || y > 13) return new Color32(0, 0, 0, 0);
                if (x == 2 || x == 13 || y == 2 || y == 13) return new Color32(0x2A, 0x1E, 0x12, 0xFF);
                if (y >= 7 && y <= 8) return new Color32(0xFF, 0xD0, 0x70, 0xFF);
                return new Color32(0x8A, 0x6A, 0x3A, 0xFF);
            }, fxDir);

            GameObject pickup = new GameObject("WeaponPickup");

            SpriteRenderer renderer = pickup.AddComponent<SpriteRenderer>();
            renderer.sprite = crateSprite;
            renderer.sortingOrder = 8;

            BoxCollider2D box = pickup.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 0.8f);
            box.isTrigger = true;

            pickup.AddComponent<WeaponPickup>();

            string pickupPath = prefabFxDir + "/WeaponPickup.prefab";
            PrefabUtility.SaveAsPrefabAsset(pickup, pickupPath);
            Object.DestroyImmediate(pickup);

            GameObject pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pickupPath);

            WeaponDefinition[] drops =
            {
                AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Resources/Data/Weapons/Weapon_Smg.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Resources/Data/Weapons/Weapon_Shotgun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Resources/Data/Weapons/Weapon_Rocket.asset")
            };

            string[] enemies = { "EnemyFog", "EnemyBird", "EnemyBomber", "EnemyCharger" };

            for (int i = 0; i < enemies.Length; i++)
            {
                string path = prefabEnemyDir + "/" + enemies[i] + ".prefab";
                if (!File.Exists(path)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);

                EnemyBase enemy = root.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    SetObjectArray(enemy, "dropWeapons", drops);
                    SetObjectRef(enemy, "weaponPickupPrefab", pickupPrefab);
                    SetFloat(enemy, "dropChance", 0.25f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBootstrap] 武器掉落已配置：敌人 25% 概率掉一把（冲锋枪 / 霰弹枪 / 火箭筒）。");
        }

        // ---------------- 快速摆敌人 ----------------

        [MenuItem("Sujiang/⑰ 在当前关卡放一批敌人", false, 22)]
        public static void PlaceEnemySample()
        {
            Scene scene = SceneManager.GetActiveScene();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            float baseX = player != null ? player.transform.position.x : 0f;

            int groundMask = LayerMask.GetMask("Ground");
            if (groundMask == 0) groundMask = 1;

            PlaceOnGround("Assets/Prefabs/Enemies/EnemyBomber.prefab", baseX + 8f, 0.8f, groundMask);
            PlaceOnGround("Assets/Prefabs/Enemies/EnemyCharger.prefab", baseX + 15f, 0.8f, groundMask);
            PlaceOnGround("Assets/Prefabs/Enemies/EnemyFog.prefab", baseX + 27f, 0.8f, groundMask);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[ProjectBootstrap] 已在玩家右侧放了 4 个敌人（自爆、冲锋、飞行、地面）。");
        }

        private static void PlaceOnGround(string prefabPath, float x, float heightAboveGround, int groundMask)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[ProjectBootstrap] 找不到预制体：" + prefabPath);
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

            float y = -10f;
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, 30f), Vector2.down, 80f, groundMask);
            if (hit.collider != null) y = hit.point.y + heightAboveGround;

            instance.transform.position = new Vector3(x, y, 0f);
        }

        /// <summary>把场景里所有飞行敌人删掉（飞行敌人不好打，暂时不用）。</summary>
        [MenuItem("Sujiang/⑱ 移除场景里的飞行敌人", false, 23)]
        public static void RemoveFlyingEnemies()
        {
            Scene scene = EditorSceneManager.GetActiveScene();

            if (scene.path != TestScenePath && File.Exists(TestScenePath))
            {
                scene = EditorSceneManager.OpenScene(TestScenePath);
            }

            GameObject[] all = Object.FindObjectsOfType<GameObject>();
            int removed = 0;

            for (int i = 0; i < all.Length; i++)
            {
                GameObject go = all[i];
                if (go == null) continue;
                if (!go.name.StartsWith("EnemyBird")) continue;

                Object.DestroyImmediate(go);
                removed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[ProjectBootstrap] 移除了 " + removed + " 个飞行敌人。");
        }

        // ---------------- 长关卡 ----------------

        [MenuItem("Sujiang/⑲ 生成一张长关卡（覆盖 Level01 地形）", false, 24)]
        public static void BuildLongLevel()
        {
            if (!File.Exists(TestScenePath))
            {
                Debug.LogError("[ProjectBootstrap] 找不到 " + TestScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath);

            GameObject ground = GameObject.Find("Ground");
            if (ground == null)
            {
                Debug.LogError("[ProjectBootstrap] 场景里没有 Ground。");
                return;
            }

            Tilemap tilemap = ground.GetComponent<Tilemap>();
            if (tilemap == null)
            {
                Debug.LogError("[ProjectBootstrap] Ground 上没有 Tilemap。");
                return;
            }

            Tile top = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Resources/Art/Tiles/Tile_GroundTop.asset");
            Tile fill = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Resources/Art/Tiles/Tile_Ground.asset");

            if (top == null || fill == null)
            {
                Debug.LogError("[ProjectBootstrap] 找不到瓦片资产。");
                return;
            }

            tilemap.ClearAllTiles();

            // ===== 地形 =====
            // 1. 起始平地（熟悉操作）
            AddRun(tilemap, top, fill, -20, 12, -11);

            // 2. 四级台阶上升
            AddRun(tilemap, top, fill, 12, 18, -10);
            AddRun(tilemap, top, fill, 18, 24, -9);
            AddRun(tilemap, top, fill, 24, 30, -8);
            AddRun(tilemap, top, fill, 30, 36, -7);

            // 3. 高台（第一批敌人）
            AddRun(tilemap, top, fill, 36, 58, -7);

            // 4. 深坑 + 两块落点
            AddRun(tilemap, top, fill, 60, 66, -8);
            AddRun(tilemap, top, fill, 70, 75, -9);

            // 5. 落脚平台
            AddRun(tilemap, top, fill, 76, 96, -9);

            // 6. 断崖落下（落差 3 格）
            AddRun(tilemap, top, fill, 96, 106, -12);

            // 7. 谷底（自爆兵冲刺区）
            AddRun(tilemap, top, fill, 106, 126, -12);

            // 8. 第二个坑 + 中间踏板
            AddRun(tilemap, top, fill, 130, 137, -10);

            // 9. 爬升
            AddRun(tilemap, top, fill, 140, 152, -10);

            // 10. 突破段：中间一堵 4 格厚的墙，必须炸开
            AddRun(tilemap, top, fill, 152, 176, -10);
            for (int x = 168; x <= 172; x++)
            {
                for (int y = -9; y <= -6; y++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), fill);
                }
            }

            // 11. 再上两级台阶
            AddRun(tilemap, top, fill, 176, 188, -9);
            AddRun(tilemap, top, fill, 188, 200, -8);

            // 12. 终点前的高台
            AddRun(tilemap, top, fill, 200, 228, -8);

            // 13. 下到终点平台
            AddRun(tilemap, top, fill, 228, 240, -10);

            // ===== 清掉旧敌人 =====
            ClearEnemies();

            // ===== 玩家 =====
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) player.transform.position = new Vector3(0f, -9.5f, 0f);

            // ===== 终点 =====
            GameObject goal = GameObject.Find("Goal");
            if (goal != null) goal.transform.position = new Vector3(236f, -8.5f, 0f);

            // ===== 关卡流程 =====
            if (GameObject.Find("LevelFlow") == null)
            {
                GameObject flowGo = new GameObject("LevelFlow");
                LevelFlow flow = flowGo.AddComponent<LevelFlow>();
                SetInt(flow, "levelIndex", 1);
            }

            // ===== 摆敌人 =====
            // 直接用关卡数据算高度，不靠物理射线。
            // 刚改完 Tilemap，碰撞体几何还没刷新，射线会打在旧地形上，
            // 结果就是敌人摆进了地里。
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 20, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 46, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyCharger.prefab", 52, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 86, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyBomber.prefab", 112, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyCharger.prefab", 120, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 148, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyBomber.prefab", 162, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 182, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyCharger.prefab", 206, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyBomber.prefab", 218, 0.7f);
            PlaceAt("Assets/Prefabs/Enemies/EnemyFog.prefab", 226, 0.7f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProjectBootstrap] 长关卡已生成：宽约 260 格（约 8 屏），13 段地形，12 个敌人。");
        }

        /// <summary>铺一段地面：顶面用带草的瓦片，下面垫三层填充。</summary>
        private static void AddRun(Tilemap tilemap, Tile top, Tile fill, int x0, int x1, int y)
        {
            for (int x = x0; x < x1; x++)
            {
                tilemap.SetTile(new Vector3Int(x, y, 0), top);

                for (int k = 1; k <= 3; k++)
                {
                    tilemap.SetTile(new Vector3Int(x, y - k, 0), fill);
                }
            }
        }

        /// <summary>按关卡数据算出某个 x 处的地面高度（瓦片中心 y）。坑里返回 -99。</summary>
        private static int GroundHeightAt(int x)
        {
            if (x < 12) return -11;
            if (x < 18) return -10;
            if (x < 24) return -9;
            if (x < 30) return -8;
            if (x < 58) return -7;
            if (x < 76) return -99;
            if (x < 96) return -9;
            if (x < 126) return -12;
            if (x < 140) return -99;
            if (x < 176) return -10;
            if (x < 188) return -9;
            if (x < 228) return -8;
            if (x < 240) return -10;
            return -99;
        }

        /// <summary>按关卡数据把敌人摆到地面上，不依赖物理射线。</summary>
        private static void PlaceAt(string prefabPath, int x, float heightAboveGround)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            int groundY = GroundHeightAt(x);
            if (groundY <= -50) groundY = -10;

            // 瓦片中心 y 之上半格才是地面表面
            float surface = groundY + 0.5f;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = new Vector3(x, surface + heightAboveGround, 0f);
        }

        /// <summary>删掉场景里所有敌人（名字以 Enemy 开头的物体）。</summary>
        private static void ClearEnemies()
        {
            GameObject[] all = Object.FindObjectsOfType<GameObject>();

            for (int i = 0; i < all.Length; i++)
            {
                GameObject go = all[i];
                if (go == null) continue;
                if (!go.name.StartsWith("Enemy")) continue;

                Object.DestroyImmediate(go);
            }
        }

        // ---------------- 批量入口（命令行用） ----------------

        /// <summary>
        /// 一次性把整套内容重建到 Level01：武器、掉落、敌人、地形破坏、终点、摆敌人。
        /// 命令行调用：
        /// Unity.exe -batchmode -quit -projectPath &lt;工程&gt; -executeMethod Sujiang.EditorTools.ProjectBootstrap.SetupAllBatch
        /// </summary>
        public static void SetupAllBatch()
        {
            if (!File.Exists(TestScenePath))
            {
                Debug.LogError("[ProjectBootstrap] 找不到 " + TestScenePath);
                return;
            }

            EditorSceneManager.OpenScene(TestScenePath);
            Debug.Log("[ProjectBootstrap] 已打开 " + TestScenePath + "，开始批量初始化");

            SetupWeapons();
            SetupWeaponDrops();
            SetupEnemies();
            SetupDestructibleTerrain();
            SetupLevelGoal();
            PlaceEnemySample();
            RemoveFlyingEnemies();

            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.IsValid() && !string.IsNullOrEmpty(scene.path))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ProjectBootstrap] 批量初始化完成。");
        }

        // ---------------- 药水与技能 ----------------

        [MenuItem("Sujiang/⑳ 加入药水与技能（时间减速）", false, 25)]
        public static void SetupPotionSkill()
        {
            if (!File.Exists(TestScenePath))
            {
                Debug.LogError("[ProjectBootstrap] 找不到 " + TestScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath);

            const string fxDir = "Assets/Resources/Art/FX";
            const string prefabFxDir = "Assets/Prefabs/FX";

            if (!Directory.Exists(fxDir)) Directory.CreateDirectory(fxDir);
            if (!Directory.Exists(prefabFxDir)) Directory.CreateDirectory(prefabFxDir);

            // 药水图：一个瓶子
            Sprite potionSprite = GenerateSprite("potion_slow", 16, 16, (x, y) =>
            {
                // 瓶身
                if (x >= 4 && x <= 11 && y >= 1 && y <= 9)
                {
                    if (x == 4 || x == 11 || y == 1) return new Color32(0x20, 0x2A, 0x38, 0xFF);
                    if (y <= 6) return new Color32(0x5C, 0xC8, 0xE0, 0xFF);
                    return new Color32(0x3A, 0x6A, 0x8A, 0xFF);
                }

                // 瓶颈
                if (x >= 6 && x <= 9 && y >= 10 && y <= 12) return new Color32(0x3A, 0x6A, 0x8A, 0xFF);

                // 瓶塞
                if (x >= 6 && x <= 9 && y >= 13 && y <= 14) return new Color32(0xC8, 0xA0, 0x60, 0xFF);

                return new Color32(0, 0, 0, 0);
            }, fxDir);

            // 药水预制体
            GameObject temp = new GameObject("PotionSlow");

            SpriteRenderer renderer = temp.AddComponent<SpriteRenderer>();
            renderer.sprite = potionSprite;
            renderer.sortingOrder = 8;

            CircleCollider2D circle = temp.AddComponent<CircleCollider2D>();
            circle.radius = 0.35f;
            circle.isTrigger = true;

            temp.AddComponent<PotionPickup>();

            string potionPath = prefabFxDir + "/PotionSlow.prefab";
            PrefabUtility.SaveAsPrefabAsset(temp, potionPath);
            Object.DestroyImmediate(temp);

            // 玩家：补技能组件和交互组件
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                if (player.GetComponent<PlayerSkills>() == null) player.AddComponent<PlayerSkills>();
                if (player.GetComponent<PlayerInteractor>() == null) player.AddComponent<PlayerInteractor>();
            }
            else
            {
                Debug.LogWarning("[ProjectBootstrap] 场景里没有 Player，技能组件没挂上。");
            }

            // 摆两瓶药水
            if (GameObject.Find("PotionSlow") == null)
            {
                int groundMask = LayerMask.GetMask("Ground");
                PlaceOnGround(potionPath, 10f, 0.9f, groundMask);
                PlaceOnGround(potionPath, 70f, 0.9f, groundMask);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProjectBootstrap] 药水与技能就位：靠近药水按 K 喝下，按 L 释放时间减速。");
        }

        [MenuItem("Sujiang/② 打开测试场景", false, 20)]
        public static void OpenTestScene()
        {
            if (File.Exists(TestScenePath))
            {
                EditorSceneManager.OpenScene(TestScenePath);
            }
            else
            {
                Debug.LogWarning("[ProjectBootstrap] 还没有测试场景，先点「① 初始化工程」。");
            }
        }
    }
}
