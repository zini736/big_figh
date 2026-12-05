using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sujiang.Core
{
    /// <summary>
    /// 游戏总管：单例、暂停、关卡切换（带淡入淡出）、物理层配置。
    /// 用 RuntimeInitializeOnLoadMethod 自动创建，任何场景直接按 ▶ 都能跑，不需要手动摆。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static GameManager Instance { get; private set; }

        [Header("场景切换淡入淡出时长（秒）")]
        [SerializeField] private float fadeDuration = 0.35f;

        /// <summary>当前是否暂停。</summary>
        public bool IsPaused { get; private set; }

        /// <summary>当前玩家。由 PlayerController 在自己启动时注册，敌人靠它找目标。</summary>
        public Transform Player { get; private set; }

        /// <summary>玩家注册自己。</summary>
        public void RegisterPlayer(Transform player)
        {
            Player = player;
        }

        /// <summary>玩家注销（被销毁时）。</summary>
        public void UnregisterPlayer(Transform player)
        {
            if (Player == player) Player = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;

            GameObject go = new GameObject("[Game]");
            go.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureManagers();
            SetupPhysicsLayers();

            Application.targetFrameRate = 60;

            // 关掉垂直同步，否则 targetFrameRate 会被忽略。
            // 开了垂直同步时，一旦某一帧没赶上 16.6ms，就会被锁到 30 帧，体感就是「有点卡」。
            QualitySettings.vSyncCount = 0;

            // 让物理步长和 60 帧同频。Unity 默认是 0.02（每秒 50 次），
            // 和 60 帧的渲染对不齐，角色移动会一抽一抽的。
            Time.fixedDeltaTime = 1f / 60f;

            Time.timeScale = 1f;

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>切场景后切音乐：主菜单静音，关卡里放 BGM。</summary>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (AudioManager.Instance == null) return;

            if (scene.name == GameConst.SceneMainMenu)
            {
                AudioManager.Instance.StopBgm(0.8f);
            }
            else
            {
                AudioManager.Instance.PlayBgm("bgm_level", 1.2f);
            }
        }

        private void EnsureManagers()
        {
            if (GetComponent<PoolManager>() == null) gameObject.AddComponent<PoolManager>();
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            if (GetComponent<SceneFader>() == null) gameObject.AddComponent<SceneFader>();
        }

        private void SetupPhysicsLayers()
        {
            int player = LayerMask.NameToLayer("Player");
            int playerBullet = LayerMask.NameToLayer("PlayerBullet");
            int enemy = LayerMask.NameToLayer("Enemy");
            int enemyBullet = LayerMask.NameToLayer("EnemyBullet");

            if (playerBullet >= 0)
            {
                if (player >= 0) Physics2D.IgnoreLayerCollision(playerBullet, player, true);
                Physics2D.IgnoreLayerCollision(playerBullet, playerBullet, true);
            }

            if (enemyBullet >= 0)
            {
                if (enemy >= 0) Physics2D.IgnoreLayerCollision(enemyBullet, enemy, true);
                Physics2D.IgnoreLayerCollision(enemyBullet, enemyBullet, true);
            }

            if (player >= 0 && enemy >= 0)
            {
                Physics2D.IgnoreLayerCollision(player, enemy, false);
            }
        }

        /// <summary>加载指定关卡（1 起），带淡入淡出。</summary>
        public void LoadLevel(int levelIndex)
        {
            if (levelIndex < 1 || levelIndex > GameConst.LevelCount)
            {
                Debug.LogError("[GameManager] 关卡序号越界：" + levelIndex);
                return;
            }

            StartCoroutine(LoadSceneRoutine(GameConst.LevelSceneName(levelIndex)));
        }

        /// <summary>重开当前关卡。</summary>
        public void ReloadLevel()
        {
            StartCoroutine(LoadSceneRoutine(SceneManager.GetActiveScene().name));
        }

        /// <summary>回主菜单。主菜单场景还没做时退化为重开当前关卡。</summary>
        public void LoadMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameConst.SceneMainMenu))
            {
                Debug.LogWarning("[GameManager] 主菜单场景还不存在，改为重开本关。");
                ReloadLevel();
                return;
            }

            StartCoroutine(LoadSceneRoutine(GameConst.SceneMainMenu));
        }

        /// <summary>退出游戏（编辑器里只是停止播放）。</summary>
        public void QuitGame()
        {
            Debug.Log("[GameManager] 退出游戏");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            Resume();

            if (SceneFader.Instance != null)
            {
                SceneFader.Instance.FadeOut(fadeDuration);
                yield return new WaitForSecondsRealtime(fadeDuration);
            }

            // 注意：不要在这里 EventBus.ClearAll()。
            // UI 这类常驻对象只在 OnEnable 订阅一次，清空后不会再订阅。
            // 各对象靠自己在 OnDisable 里退订即可。

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError("[GameManager] 找不到场景：" + sceneName);
                if (SceneFader.Instance != null) SceneFader.Instance.FadeIn(fadeDuration);
                yield break;
            }

            while (!op.isDone) yield return null;

            // 等一帧，让新场景里的 Awake / OnEnable / Start 跑完
            yield return null;

            if (SceneFader.Instance != null) SceneFader.Instance.FadeIn(fadeDuration);
        }

        /// <summary>暂停：时间缩放归零，音效静音，广播事件。</summary>
        public void Pause()
        {
            if (IsPaused) return;

            IsPaused = true;
            Time.timeScale = GameConst.PausedTimeScale;

            if (AudioManager.Instance != null) AudioManager.Instance.ApplyPauseState(true);
            EventBus.RaiseGamePaused(true);
        }

        /// <summary>恢复游戏。</summary>
        public void Resume()
        {
            if (!IsPaused) return;

            IsPaused = false;
            Time.timeScale = 1f;

            if (AudioManager.Instance != null) AudioManager.Instance.ApplyPauseState(false);
            EventBus.RaiseGamePaused(false);
        }

        /// <summary>切换暂停状态。</summary>
        public void TogglePause()
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }
}
