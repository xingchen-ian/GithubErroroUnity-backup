using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// 负责全屏视频播放与收尾。
    /// </summary>
    public class VideoPlaybackManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject fullScreenPanel;
        [SerializeField] private RawImage fullScreenImage;

        [Header("Playback Settings")]
        [SerializeField] private bool stopPreviousBeforePlay = true;
        [SerializeField] private Vector2Int renderTextureSize = new Vector2Int(1920, 1080);

        private VideoPlayer videoPlayer;
        private RenderTexture renderTexture;

        public bool IsPlaying => videoPlayer != null && videoPlayer.isPlaying;

        private void Awake()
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

            var audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            videoPlayer.SetTargetAudioSource(0, audioSource);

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
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.loopPointReached += OnVideoFinished;

            if (fullScreenImage != null)
            {
                fullScreenImage.texture = renderTexture;
            }

            if (fullScreenPanel != null)
            {
                fullScreenPanel.SetActive(true);
            }

            videoPlayer.Play();
            return true;
        }

        public void StopPlayback()
        {
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
            }
            HidePanel();
        }

        private void OnVideoFinished(VideoPlayer source)
        {
            HidePanel();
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
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnVideoFinished;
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

