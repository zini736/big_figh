using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Sujiang.Core
{
    /// <summary>
    /// 音频总管：BGM 淡入淡出 + 音效并发播放 + 三组音量。
    /// 音频文件从 Resources/Audio/BGM 和 Resources/Audio/SFX 按文件名加载，调用时只传名字。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        /// <summary>全局单例。</summary>
        public static AudioManager Instance { get; private set; }

        [Header("并发音效数")]
        [SerializeField] private int sfxSourceCount = 8;

        [Header("默认淡入淡出时长（秒）")]
        [SerializeField] private float defaultFade = 0.6f;

        private AudioSource _bgmSource;
        private readonly List<AudioSource> _sfxSources = new List<AudioSource>();
        private int _nextSfx;

        private float _master = 1f;
        private float _bgmVolume = 1f;
        private float _sfxVolume = 1f;

        private Coroutine _bgmFadeRoutine;
        private bool _paused;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            _bgmSource = CreateSource("BGM", true);
            for (int i = 0; i < sfxSourceCount; i++)
            {
                _sfxSources.Add(CreateSource("SFX" + i, false));
            }

            LoadVolumes();
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);

            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private void LoadVolumes()
        {
            _master = SaveSystem.GetVolume("Master");
            _bgmVolume = SaveSystem.GetVolume("Bgm");
            _sfxVolume = SaveSystem.GetVolume("Sfx");
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_bgmSource != null) _bgmSource.volume = _master * _bgmVolume;

            for (int i = 0; i < _sfxSources.Count; i++)
            {
                _sfxSources[i].volume = _master * _sfxVolume;
            }
        }

        /// <summary>播一个带空间位置的音效（2D 世界里用线性衰减）。</summary>
        public void PlaySfx(string clipName, Vector3 worldPos)
        {
            AudioSource source = NextSfxSource();
            AudioClip clip = LoadSfx(clipName);
            if (clip == null || source == null) return;

            source.transform.position = worldPos;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 20f;
            source.PlayOneShot(clip);
        }

        /// <summary>播一个无位置音效（界面、按钮）。</summary>
        public void PlaySfx(string clipName)
        {
            AudioSource source = NextSfxSource();
            AudioClip clip = LoadSfx(clipName);
            if (clip == null || source == null) return;

            source.spatialBlend = 0f;
            source.PlayOneShot(clip);
        }

        private AudioSource NextSfxSource()
        {
            if (_sfxSources.Count == 0) return null;

            // 先找空闲的，找不到就轮流覆盖
            for (int i = 0; i < _sfxSources.Count; i++)
            {
                AudioSource candidate = _sfxSources[(_nextSfx + i) % _sfxSources.Count];
                if (!candidate.isPlaying)
                {
                    _nextSfx = (_nextSfx + i + 1) % _sfxSources.Count;
                    return candidate;
                }
            }

            AudioSource fallback = _sfxSources[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfxSources.Count;
            return fallback;
        }

        private AudioClip LoadSfx(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;

            AudioClip clip = Resources.Load<AudioClip>("Audio/SFX/" + clipName);
            if (clip == null) Debug.LogWarning("[AudioManager] 找不到音效：" + clipName);
            return clip;
        }

        /// <summary>切 BGM，带淡入淡出。clipName 传空表示只淡出停止。</summary>
        public void PlayBgm(string clipName, float fadeSec = -1f)
        {
            if (fadeSec < 0f) fadeSec = defaultFade;

            AudioClip clip = string.IsNullOrEmpty(clipName) ? null : Resources.Load<AudioClip>("Audio/BGM/" + clipName);
            if (!string.IsNullOrEmpty(clipName) && clip == null)
            {
                Debug.LogWarning("[AudioManager] 找不到 BGM：" + clipName);
                return;
            }

            if (_bgmFadeRoutine != null) StopCoroutine(_bgmFadeRoutine);
            _bgmFadeRoutine = StartCoroutine(BgmRoutine(clip, fadeSec));
        }

        private IEnumerator BgmRoutine(AudioClip clip, float fadeSec)
        {
            float targetMaster = _master * _bgmVolume;

            if (_bgmSource.isPlaying && fadeSec > 0f)
            {
                float start = _bgmSource.volume;
                for (float t = 0f; t < fadeSec; t += Time.unscaledDeltaTime)
                {
                    _bgmSource.volume = Mathf.Lerp(start, 0f, t / fadeSec);
                    yield return null;
                }
            }

            _bgmSource.Stop();
            _bgmSource.volume = 0f;

            if (clip == null)
            {
                _bgmSource.clip = null;
                yield break;
            }

            _bgmSource.clip = clip;
            _bgmSource.Play();

            for (float t = 0f; t < fadeSec; t += Time.unscaledDeltaTime)
            {
                _bgmSource.volume = Mathf.Lerp(0f, targetMaster, t / fadeSec);
                yield return null;
            }

            _bgmSource.volume = targetMaster;
            _bgmFadeRoutine = null;
        }

        /// <summary>停止 BGM。</summary>
        public void StopBgm(float fadeSec = -1f)
        {
            PlayBgm(null, fadeSec);
        }

        /// <summary>设置某组音量，立即生效并存档。group：Master / Bgm / Sfx。</summary>
        public void SetGroupVolume(string group, float volume01)
        {
            volume01 = Mathf.Clamp01(volume01);
            SaveSystem.SetVolume(group, volume01);

            switch (group)
            {
                case "Master": _master = volume01; break;
                case "Bgm": _bgmVolume = volume01; break;
                case "Sfx": _sfxVolume = volume01; break;
                default:
                    Debug.LogWarning("[AudioManager] 未知分组：" + group);
                    return;
            }

            ApplyVolumes();
        }

        /// <summary>暂停时把所有音效压掉，恢复时还原。</summary>
        public void ApplyPauseState(bool paused)
        {
            _paused = paused;

            for (int i = 0; i < _sfxSources.Count; i++)
            {
                _sfxSources[i].mute = paused;
            }

            if (_bgmSource != null) _bgmSource.mute = paused;
        }

        /// <summary>当前是否处于暂停静音状态。</summary>
        public bool IsPaused => _paused;
    }
}
