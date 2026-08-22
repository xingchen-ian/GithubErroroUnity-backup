using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// 负责全屏视频播放与收尾。播放期间暂停游戏并静音游戏音效。
    /// </summary>
    public class VideoPlaybackManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject fullScreenPanel;
        [SerializeField] private RawImage fullScreenImage;

        [Header("Playback Settings")]
        [SerializeField] private bool stopPreviousBeforePlay = true;
        [SerializeField] private Vector2Int renderTextureSize = new Vector2Int(1920, 1080);
        [SerializeField] private float extraEndPaddingSeconds = 0.35f;

        private VideoPlayer videoPlayer;
        private AudioSource videoAudioSource;
        private RenderTexture renderTexture;
        private bool playbackFinished = true;
        private bool gamePausedForVideo;
        private double activeClipLength;
        private Coroutine endRoutine;
        private Behaviour[] pausedBehaviours;

        public bool IsPlaying => videoPlayer != null && videoPlayer.isPlaying;
        public bool IsPlaybackActive => !playbackFinished;

        private void Awake()
        {
            EnsurePlayer();
            if (fullScreenPanel != null)
            {
                fullScreenPanel.SetActive(false);
            }
        }

        public bool PlayClip(VideoClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("[VideoPlaybackManager] Clip is null.");
                return false;
            }

            EnsurePlayer();
            EnsureOverlay();
            gameObject.SetActive(true);

            if (videoPlayer == null)
            {
                Debug.LogWarning("[VideoPlaybackManager] VideoPlayer is missing.");
                return false;
            }

            if (stopPreviousBeforePlay && videoPlayer.isPlaying)
            {
                videoPlayer.Stop();
            }

            EnsureRenderTexture();
            if (renderTexture == null)
            {
                Debug.LogWarning("[VideoPlaybackManager] RenderTexture is missing.");
                return false;
            }

            videoPlayer.targetTexture = renderTexture;
            videoPlayer.clip = clip;
            videoPlayer.isLooping = false;
            videoPlayer.time = 0;
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.errorReceived += OnVideoError;

            if (fullScreenImage != null)
            {
                fullScreenImage.texture = renderTexture;
                fullScreenImage.color = Color.white;
            }

            activeClipLength = clip.length > 0.05 ? clip.length : 0;
            ActivateOverlay();
            playbackFinished = false;
            PauseGameForVideo();
            videoPlayer.Play();
            if (endRoutine != null)
            {
                StopCoroutine(endRoutine);
            }
            endRoutine = StartCoroutine(WaitForPlayback());
            return true;
        }

        public IEnumerator WaitForPlayback()
        {
            float safety = activeClipLength > 0.05
                ? (float)activeClipLength + extraEndPaddingSeconds + 1f
                : 180f;
            float elapsed = 0f;

            while (!playbackFinished && elapsed < safety)
            {
                if (videoPlayer != null && videoPlayer.isPlaying && activeClipLength > 0.05)
                {
                    if (videoPlayer.time >= activeClipLength - 0.05)
                    {
                        break;
                    }
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            StopPlayback();
        }

        public void StopPlayback()
        {
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
            }

            playbackFinished = true;
            HidePanel();
            ResumeGameAfterVideo();
        }

        private void EnsurePlayer()
        {
            videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }

            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.skipOnDrop = true;

            videoAudioSource = GetComponent<AudioSource>();
            if (videoAudioSource == null)
            {
                videoAudioSource = gameObject.AddComponent<AudioSource>();
            }
            videoAudioSource.playOnAwake = false;
            videoAudioSource.ignoreListenerPause = true;
            videoAudioSource.spatialBlend = 0f;
            videoPlayer.SetTargetAudioSource(0, videoAudioSource);
        }

        private void EnsureOverlay()
        {
            if (fullScreenImage != null && fullScreenPanel != null) return;

            var canvasGo = new GameObject("FinalAttackVideoCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            var panelGo = new GameObject("FinalAttackVideoPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var rect = panelGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fullScreenPanel = panelGo;
            fullScreenImage = panelGo.GetComponent<RawImage>();
            fullScreenImage.color = Color.black;
            fullScreenPanel.SetActive(false);
        }

        private void ActivateOverlay()
        {
            if (fullScreenPanel == null) return;

            Transform current = fullScreenPanel.transform;
            while (current != null)
            {
                current.gameObject.SetActive(true);
                current = current.parent;
            }
        }

        private void PauseGameForVideo()
        {
            if (gamePausedForVideo) return;

            AudioListener.pause = true;

            var drones = FindObjectsByType<GameStructureSO.Game.Escape.Controllers.DroneController>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            pausedBehaviours = drones;
            for (int i = 0; i < drones.Length; i++)
            {
                if (drones[i] != null)
                {
                    drones[i].enabled = false;
                }
            }

            gamePausedForVideo = true;
        }

        private void ResumeGameAfterVideo()
        {
            if (!gamePausedForVideo) return;

            AudioListener.pause = false;
            if (pausedBehaviours != null)
            {
                for (int i = 0; i < pausedBehaviours.Length; i++)
                {
                    if (pausedBehaviours[i] != null)
                    {
                        pausedBehaviours[i].enabled = true;
                    }
                }
            }
            pausedBehaviours = null;
            gamePausedForVideo = false;
        }

        private void OnVideoFinished(VideoPlayer source)
        {
            playbackFinished = true;
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[VideoPlaybackManager] Playback error: {message}");
            playbackFinished = true;
        }

        private void HidePanel()
        {
            if (fullScreenPanel != null)
            {
                fullScreenPanel.SetActive(false);
            }
        }

        private void EnsureRenderTexture()
        {
            if (renderTexture != null &&
                renderTexture.width == renderTextureSize.x &&
                renderTexture.height == renderTextureSize.y)
            {
                return;
            }

            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }

            renderTexture = new RenderTexture(renderTextureSize.x, renderTextureSize.y, 16);
            renderTexture.Create();
        }

        private void OnDestroy()
        {
            ResumeGameAfterVideo();

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnVideoFinished;
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.targetTexture = null;
            }

            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
        }
    }
}
