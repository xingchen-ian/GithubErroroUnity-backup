using UnityEngine;
using UnityEngine.UI;
using GameStructureSO.Game.Escape.Controllers;
using GameStructureSO.Game.Escape.Data;

namespace GameStructureSO.Game.Escape.UI
{
    /// <summary>
    /// 无人机摄影机UI
    /// 管理无人机摄影机画面的显示
    /// </summary>
    public class DroneCameraUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("无人机摄影机画面面板")]
        [SerializeField] private GameObject cameraPanel;

        [Tooltip("无人机摄影机画面RawImage")]
        [SerializeField] private RawImage cameraImage;

        [Tooltip("无人机摄影机画面标题")]
        [SerializeField] private UnityEngine.UI.Text cameraTitleText;

        [Header("Settings")]
        [Tooltip("画面大小（屏幕宽度的百分比）")]
        [Range(0.1f, 0.5f)]
        public float cameraSize = 0.25f;

        [Tooltip("画面位置偏移（从右上角）")]
        public Vector2 positionOffset = new Vector2(10f, 10f);

        private Camera droneCamera;
        private RenderTexture renderTexture;
        private DroneController activeDrone;

        private void Awake()
        {
            InitializeUI();
        }

        private void Update()
        {
            UpdateCameraLook();
        }

        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            if (cameraPanel != null)
            {
                cameraPanel.SetActive(false);
            }

            // 设置画面位置和大小
            if (cameraPanel != null)
            {
                RectTransform rectTransform = cameraPanel.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    // 设置锚点到右上角
                    rectTransform.anchorMin = new Vector2(1f, 1f);
                    rectTransform.anchorMax = new Vector2(1f, 1f);
                    rectTransform.pivot = new Vector2(1f, 1f);

                    // 设置位置和大小
                    float screenWidth = Screen.width;
                    float screenHeight = Screen.height;
                    float width = screenWidth * cameraSize;
                    float height = width * (9f / 16f); // 16:9 比例

                    rectTransform.anchoredPosition = new Vector2(-positionOffset.x, -positionOffset.y);
                    rectTransform.sizeDelta = new Vector2(width, height);
                }
            }
        }

        /// <summary>
        /// 显示无人机摄影机画面
        /// </summary>
        public void ShowDroneCamera(DroneController drone, Camera camera)
        {
            if (drone == null || camera == null) return;

            activeDrone = drone;
            droneCamera = camera;

            // 创建RenderTexture
            if (renderTexture == null)
            {
                renderTexture = new RenderTexture(512, 288, 16); // 16:9 比例
            }

            // 设置摄影机
            droneCamera.targetTexture = renderTexture;
            droneCamera.enabled = true;

            // 设置UI
            if (cameraImage != null)
            {
                cameraImage.texture = renderTexture;
            }

            if (cameraTitleText != null && drone.DroneData != null)
            {
                cameraTitleText.text = $"{drone.DroneData.droneName} - 已发现目标";
            }

            if (cameraPanel != null)
            {
                cameraPanel.SetActive(true);
            }

            Debug.Log("[DroneCameraUI] Drone camera activated");
        }

        /// <summary>
        /// 隐藏无人机摄影机画面
        /// </summary>
        public void HideDroneCamera()
        {
            if (droneCamera != null)
            {
                droneCamera.enabled = false;
                droneCamera.targetTexture = null;
            }

            if (cameraPanel != null)
            {
                cameraPanel.SetActive(false);
            }

            activeDrone = null;
            droneCamera = null;

            Debug.Log("[DroneCameraUI] Drone camera deactivated");
        }

        /// <summary>
        /// 更新摄影机朝向（始终看向士兵）
        /// </summary>
        private void UpdateCameraLook()
        {
            if (droneCamera == null || activeDrone == null || !droneCamera.enabled) return;

            // 查找士兵
            SoldierController soldier = FindFirstObjectByType<SoldierController>();
            if (soldier != null)
            {
                // 让摄影机看向士兵
                Vector3 direction = (soldier.transform.position - droneCamera.transform.position).normalized;
                
                // 使用平滑旋转，避免抖动
                if (direction != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction);
                    droneCamera.transform.rotation = Quaternion.Slerp(
                        droneCamera.transform.rotation, 
                        targetRotation, 
                        Time.deltaTime * 5f
                    );
                }
            }
        }

        private void OnDestroy()
        {
            // 清理RenderTexture
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
        }
    }
}

