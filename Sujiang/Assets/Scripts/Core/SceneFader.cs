using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sujiang.Core
{
    /// <summary>
    /// 全屏黑幕淡入淡出。切换场景、重开关卡都靠它。
    /// 用 CanvasGroup 的 alpha 做渐变，且不受 Time.timeScale 影响（暂停时也能用）。
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static SceneFader Instance { get; private set; }

        [Header("默认时长（秒）")]
        [SerializeField] private float defaultDuration = 0.35f;

        private CanvasGroup _group;

        /// <summary>当前是否正在淡入淡出。</summary>
        public bool IsFading { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            BuildCanvas();
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("FadeCanvas");
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameConst.InternalWidth, GameConst.InternalHeight);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject imageGo = new GameObject("Black");
            imageGo.transform.SetParent(canvasGo.transform, false);

            Image image = imageGo.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            RectTransform rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _group = canvasGo.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        /// <summary>渐隐到全黑，结束后回调。</summary>
        public void FadeOut(float duration, Action onComplete = null)
        {
            StartFade(1f, duration <= 0f ? defaultDuration : duration, onComplete);
        }

        /// <summary>从全黑渐显，结束后回调。</summary>
        public void FadeIn(float duration, Action onComplete = null)
        {
            StartFade(0f, duration <= 0f ? defaultDuration : duration, onComplete);
        }

        private void StartFade(float targetAlpha, float duration, Action onComplete)
        {
            if (_group == null) BuildCanvas();
            StopAllCoroutines();
            StartCoroutine(FadeRoutine(targetAlpha, duration, onComplete));
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration, Action onComplete)
        {
            IsFading = true;

            float startAlpha = _group.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            _group.alpha = targetAlpha;
            IsFading = false;

            onComplete?.Invoke();
        }

        /// <summary>不做动画，直接设成全黑或全透明。</summary>
        public void SetImmediate(float alpha)
        {
            if (_group == null) BuildCanvas();
            _group.alpha = Mathf.Clamp01(alpha);
            IsFading = false;
        }
    }
}
