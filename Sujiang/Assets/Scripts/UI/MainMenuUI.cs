using Sujiang.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sujiang.UI
{
    /// <summary>
    /// 主菜单：标题 + 开始游戏 + 退出。界面全部代码搭建。
    /// 只在主菜单场景里存在。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("文字")]
        [SerializeField] private string title = "未命名";
        [SerializeField] private string subtitle = "像素横版射击";
        [SerializeField] private string startLabel = "开始游戏";
        [SerializeField] private string quitLabel = "退出游戏";

        [Header("字号")]
        [SerializeField] private int titleFontSize = 56;
        [SerializeField] private int subtitleFontSize = 16;
        [SerializeField] private int buttonFontSize = 20;

        [Header("配色")]
        [SerializeField] private Color backgroundColor = new Color(0.05f, 0.08f, 0.12f, 1f);
        [SerializeField] private Color buttonColor = new Color(0.12f, 0.18f, 0.24f, 1f);
        [SerializeField] private Color textColor = new Color(0.92f, 0.95f, 0.98f, 1f);
        [SerializeField] private Color accentColor = new Color(0.96f, 0.82f, 0.45f, 1f);

        private Font _font;

        private void Start()
        {
            EnsureEventSystem();
            Build();
        }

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
        }

        private void Build()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameConst.InternalWidth, GameConst.InternalHeight);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 背景
            GameObject bgGo = new GameObject("Background", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColor;

            // 标题
            Text titleText = CreateText(canvasGo.transform, "Title", titleFontSize, accentColor);
            titleText.text = title;
            titleText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            titleText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            titleText.rectTransform.sizeDelta = new Vector2(460f, 80f);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, 62f);

            // 副标题
            Text subtitleText = CreateText(canvasGo.transform, "Subtitle", subtitleFontSize, textColor);
            subtitleText.text = subtitle;
            subtitleText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleText.rectTransform.sizeDelta = new Vector2(460f, 30f);
            subtitleText.rectTransform.anchoredPosition = new Vector2(0f, 20f);

            // 按钮
            CreateButton(canvasGo.transform, startLabel, new Vector2(0f, -40f), OnStartClicked);
            CreateButton(canvasGo.transform, quitLabel, new Vector2(0f, -92f), OnQuitClicked);
        }

        private Text CreateText(Transform parent, string name, int fontSize, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Text text = go.AddComponent<Text>();
            text.font = GetFont();
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }

        private void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Button_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(200f, 42f);
            rt.anchoredPosition = position;

            Image image = go.AddComponent<Image>();
            image.color = buttonColor;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("button");
            });

            Text text = CreateText(go.transform, "Label", buttonFontSize, textColor);
            RectTransform textRt = text.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            text.text = label;
        }

        private void OnStartClicked()
        {
            if (GameManager.Instance == null) return;

            if (Application.CanStreamedLevelBeLoaded(GameConst.LevelSceneName(1)))
            {
                GameManager.Instance.LoadLevel(1);
            }
            else
            {
                Debug.LogError("[MainMenuUI] 关卡场景 " + GameConst.LevelSceneName(1) + " 不在 Build Settings 里。");
            }
        }

        private void OnQuitClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }
    }
}
