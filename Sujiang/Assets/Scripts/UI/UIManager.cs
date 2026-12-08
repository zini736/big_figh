using Sujiang.Core;
using Sujiang.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sujiang.UI
{
    /// <summary>
    /// 界面总管：HUD、暂停菜单、结算面板。
    /// 全部用代码搭出来，不依赖场景里预先摆好的 Canvas，换场景也不会丢。
    /// 界面只订阅 EventBus，不认识玩家/敌人的具体类型。
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static UIManager Instance { get; private set; }

        [Header("字号")]
        [SerializeField] private int hudFontSize = 16;
        [SerializeField] private int titleFontSize = 34;
        [SerializeField] private int bodyFontSize = 18;
        [SerializeField] private int buttonFontSize = 18;

        [Header("配色")]
        [SerializeField] private Color panelColor = new Color(0.03f, 0.05f, 0.08f, 0.92f);
        [SerializeField] private Color buttonColor = new Color(0.12f, 0.18f, 0.24f, 1f);
        [SerializeField] private Color textColor = new Color(0.92f, 0.95f, 0.98f, 1f);
        [SerializeField] private Color accentColor = new Color(0.96f, 0.82f, 0.45f, 1f);

        private Font _font;

        private GameObject _hudRoot;
        private GameObject _pauseRoot;
        private GameObject _resultRoot;

        private Text _hpText;
        private Text _timeText;
        private Text _weaponText;
        private Text _hintText;
        private Text _skillText;
        private Text _resultTitle;
        private Text _resultBody;
        private GameObject _nextLevelButton;

        private bool _paused;
        private bool _resultShown;
        private bool _isMenuScene;
        private LevelResult _lastResult;
        private int _hp = 3;
        private int _maxHp = 3;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureEventSystem();
            BuildUi();
            ApplySceneMode(SceneManager.GetActiveScene().name);
        }

        private void OnEnable()
        {
            EventBus.OnPlayerHealthChanged += HandleHealthChanged;
            EventBus.OnLevelCompleted += HandleLevelCompleted;
            EventBus.OnWeaponChanged += HandleWeaponChanged;
            EventBus.OnInteractHintChanged += HandleInteractHint;
            EventBus.OnSkillChanged += HandleSkillChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            EventBus.OnPlayerHealthChanged -= HandleHealthChanged;
            EventBus.OnLevelCompleted -= HandleLevelCompleted;
            EventBus.OnWeaponChanged -= HandleWeaponChanged;
            EventBus.OnInteractHintChanged -= HandleInteractHint;
            EventBus.OnSkillChanged -= HandleSkillChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleWeaponChanged(string weaponName)
        {
            if (_weaponText != null) _weaponText.text = "武器  " + weaponName;
        }

        private void HandleInteractHint(string hint)
        {
            if (_hintText == null) return;

            _hintText.text = hint;
            _hintText.gameObject.SetActive(!string.IsNullOrEmpty(hint));
        }

        private void HandleSkillChanged(string text)
        {
            if (_skillText == null) return;

            _skillText.text = text;
            _skillText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplySceneMode(scene.name);
        }

        /// <summary>按场景决定界面状态：主菜单不显示 HUD，也不响应暂停。</summary>
        private void ApplySceneMode(string sceneName)
        {
            _isMenuScene = sceneName == GameConst.SceneMainMenu;

            _paused = false;
            _resultShown = false;
            Time.timeScale = 1f;

            if (_pauseRoot != null) _pauseRoot.SetActive(false);
            if (_resultRoot != null) _resultRoot.SetActive(false);
            if (_hudRoot != null) _hudRoot.SetActive(!_isMenuScene);
        }

        private void HandleHealthChanged(int current, int max)
        {
            _hp = current;
            _maxHp = max;
        }

        private void HandleLevelCompleted(LevelResult result)
        {
            _resultShown = true;
            _lastResult = result;

            if (_pauseRoot != null) _pauseRoot.SetActive(false);
            if (_hudRoot != null) _hudRoot.SetActive(false);

            if (_resultTitle != null)
            {
                _resultTitle.text = "通 关";
                _resultTitle.color = accentColor;
            }

            if (_resultBody != null)
            {
                _resultBody.text =
                    "用时       " + result.TimeUsed.ToString("0.0") + " 秒\n" +
                    "受伤       " + result.DamageTaken + " 次\n" +
                    "评级       " + StarText(result.Stars);
            }

            if (_nextLevelButton != null)
            {
                _nextLevelButton.SetActive(result.LevelIndex < GameConst.LevelCount);
            }

            if (_resultRoot != null) _resultRoot.SetActive(true);

            Time.timeScale = 0f;
        }

        private static string StarText(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 3);

            string text = "";
            for (int i = 0; i < 3; i++) text += i < stars ? "★" : "☆";
            return text;
        }

        private void Update()
        {
            if (_isMenuScene || _resultShown) return;

            if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!_paused);

            if (_paused) return;

            if (_hpText != null) _hpText.text = "生命  " + _hp + " / " + _maxHp;

            if (_timeText != null && LevelFlow.Instance != null)
            {
                _timeText.text = "用时  " + LevelFlow.Instance.Elapsed.ToString("0.0");
            }
        }

        /// <summary>暂停 / 继续。</summary>
        public void SetPaused(bool paused)
        {
            _paused = paused;

            if (_pauseRoot != null) _pauseRoot.SetActive(paused);
            if (_hudRoot != null) _hudRoot.SetActive(!paused);

            if (paused)
            {
                if (GameManager.Instance != null) GameManager.Instance.Pause();
                else Time.timeScale = 0f;
            }
            else
            {
                if (GameManager.Instance != null) GameManager.Instance.Resume();
                else Time.timeScale = 1f;
            }
        }

        private void OnRetryClicked()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.ReloadLevel();
        }

        private void OnMenuClicked()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        private void OnResumeClicked()
        {
            SetPaused(false);
        }

        private void PlayButtonSound()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("button");
        }

        // ---------------- 界面搭建 ----------------

        private Font GetFont()
        {
            if (_font != null) return _font;

            string[] names = { "Microsoft YaHei", "SimHei", "SimSun", "Arial" };
            _font = Font.CreateDynamicFontFromOSFont(names, 24);

            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            return _font;
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;

            GameObject go = new GameObject("[EventSystem]");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            DontDestroyOnLoad(go);
        }

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameConst.InternalWidth, GameConst.InternalHeight);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHud(canvasGo.transform);
            BuildPause(canvasGo.transform);
            BuildResult(canvasGo.transform);
        }

        private RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Image CreateBackground(RectTransform parent)
        {
            RectTransform rt = CreateRect(parent, "Background");
            Stretch(rt);

            Image image = rt.gameObject.AddComponent<Image>();
            image.color = panelColor;
            return image;
        }

        private Text CreateText(Transform parent, string name, int fontSize, TextAnchor anchor, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Text text = go.AddComponent<Text>();
            text.font = GetFont();
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }

        private Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Button_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(190f, 42f);
            rt.anchoredPosition = position;

            Image image = go.AddComponent<Image>();
            image.color = buttonColor;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            button.onClick.AddListener(PlayButtonSound);

            Text text = CreateText(go.transform, "Label", buttonFontSize, TextAnchor.MiddleCenter, textColor);
            Stretch(text.rectTransform);
            text.text = label;

            return button;
        }

        private void BuildHud(Transform parent)
        {
            RectTransform root = CreateRect(parent, "HUD");
            Stretch(root);
            _hudRoot = root.gameObject;

            _hpText = CreateText(root, "HpText", hudFontSize, TextAnchor.UpperLeft, textColor);
            RectTransform hpRt = _hpText.rectTransform;
            hpRt.anchorMin = new Vector2(0f, 1f);
            hpRt.anchorMax = new Vector2(0f, 1f);
            hpRt.pivot = new Vector2(0f, 1f);
            hpRt.anchoredPosition = new Vector2(14f, -12f);
            hpRt.sizeDelta = new Vector2(300f, 30f);

            _timeText = CreateText(root, "TimeText", hudFontSize, TextAnchor.UpperRight, textColor);
            RectTransform timeRt = _timeText.rectTransform;
            timeRt.anchorMin = new Vector2(1f, 1f);
            timeRt.anchorMax = new Vector2(1f, 1f);
            timeRt.pivot = new Vector2(1f, 1f);
            timeRt.anchoredPosition = new Vector2(-14f, -12f);
            timeRt.sizeDelta = new Vector2(300f, 30f);

            _weaponText = CreateText(root, "WeaponText", hudFontSize, TextAnchor.LowerLeft, textColor);
            RectTransform weaponRt = _weaponText.rectTransform;
            weaponRt.anchorMin = new Vector2(0f, 0f);
            weaponRt.anchorMax = new Vector2(0f, 0f);
            weaponRt.pivot = new Vector2(0f, 0f);
            weaponRt.anchoredPosition = new Vector2(14f, 12f);
            weaponRt.sizeDelta = new Vector2(300f, 30f);
            _weaponText.text = "武器  ";

            _hintText = CreateText(root, "HintText", bodyFontSize, TextAnchor.MiddleCenter, accentColor);
            RectTransform hintRt = _hintText.rectTransform;
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 46f);
            hintRt.sizeDelta = new Vector2(420f, 32f);
            _hintText.gameObject.SetActive(false);

            _skillText = CreateText(root, "SkillText", hudFontSize, TextAnchor.LowerRight, accentColor);
            RectTransform skillRt = _skillText.rectTransform;
            skillRt.anchorMin = new Vector2(1f, 0f);
            skillRt.anchorMax = new Vector2(1f, 0f);
            skillRt.pivot = new Vector2(1f, 0f);
            skillRt.anchoredPosition = new Vector2(-14f, 12f);
            skillRt.sizeDelta = new Vector2(320f, 30f);
            _skillText.gameObject.SetActive(false);
        }

        private void BuildPause(Transform parent)
        {
            RectTransform root = CreateRect(parent, "PauseMenu");
            Stretch(root);
            _pauseRoot = root.gameObject;

            CreateBackground(root);

            Text title = CreateText(root, "Title", titleFontSize, TextAnchor.MiddleCenter, accentColor);
            RectTransform titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(400f, 60f);
            titleRt.anchoredPosition = new Vector2(0f, 70f);
            title.text = "暂停";

            CreateButton(root, "继续", new Vector2(0f, 0f), OnResumeClicked);
            CreateButton(root, "重开本关", new Vector2(0f, -52f), OnRetryClicked);
            CreateButton(root, "回主菜单", new Vector2(0f, -104f), OnMenuClicked);

            _pauseRoot.SetActive(false);
        }

        private void BuildResult(Transform parent)
        {
            RectTransform root = CreateRect(parent, "ResultPanel");
            Stretch(root);
            _resultRoot = root.gameObject;

            CreateBackground(root);

            _resultTitle = CreateText(root, "Title", titleFontSize, TextAnchor.MiddleCenter, accentColor);
            RectTransform titleRt = _resultTitle.rectTransform;
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(420f, 60f);
            titleRt.anchoredPosition = new Vector2(0f, 96f);
            _resultTitle.text = "通 关";

            _resultBody = CreateText(root, "Body", bodyFontSize, TextAnchor.MiddleCenter, textColor);
            RectTransform bodyRt = _resultBody.rectTransform;
            bodyRt.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRt.sizeDelta = new Vector2(420f, 120f);
            bodyRt.anchoredPosition = new Vector2(0f, 20f);
            _resultBody.text = "";

            CreateButton(root, "重试", new Vector2(0f, -82f), OnRetryClicked);
            CreateButton(root, "回主菜单", new Vector2(0f, -134f), OnMenuClicked);

            _nextLevelButton = CreateButton(root, "下一关", new Vector2(0f, -30f), OnNextLevelClicked).gameObject;
            _nextLevelButton.SetActive(false);

            _resultRoot.SetActive(false);
        }

        private void OnNextLevelClicked()
        {
            if (_lastResult.LevelIndex >= GameConst.LevelCount) return;

            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.LoadLevel(_lastResult.LevelIndex + 1);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;

            GameObject go = new GameObject("[UI]");
            go.AddComponent<UIManager>();
        }
    }
}
