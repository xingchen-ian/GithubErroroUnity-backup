using UnityEngine;
using Cinemachine;
using UnityEngine.InputSystem;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// 死亡观察摄影机控制器
    /// 在士兵死亡后，切换到观察尸体的摄影机
    /// </summary>
    public class DeathCameraController : MonoBehaviour
    {
        [Header("Camera Settings")]
        [Tooltip("观察摄影机（Cinemachine Virtual Camera）")]
        [SerializeField] private CinemachineVirtualCamera deathCamera;

        [Tooltip("观察目标（士兵的头颅或尸体位置）")]
        [SerializeField] private Transform lookAtTarget;

        [Tooltip("摄影机距离目标的距离")]
        [Range(1f, 10f)]
        [SerializeField] private float cameraDistance = 3f;

        [Tooltip("摄影机相对于目标的角度（水平角度，0-360）")]
        [Range(0f, 360f)]
        [SerializeField] private float cameraAngle = 45f;

        [Tooltip("摄影机高度偏移")]
        [Range(-2f, 2f)]
        [SerializeField] private float cameraHeightOffset = 0.5f;

        [Tooltip("观察时间（秒，之后允许按键跳过）")]
        [Range(0f, 10f)]
        [SerializeField] private float observationTime = 3f;

        [Header("Auto Rotation Settings")]
        [Tooltip("是否自动围绕目标旋转")]
        [SerializeField] private bool autoRotate = true;

        [Tooltip("旋转速度（度/秒）")]
        [Range(0f, 90f)]
        [SerializeField] private float rotationSpeed = 15f;

        [Tooltip("旋转方向（1=顺时针，-1=逆时针）")]
        [Range(-1f, 1f)]
        [SerializeField] private float rotationDirection = 1f;

        [Header("References")]
        [Tooltip("主摄影机（第三人称摄影机，用于禁用）")]
        [SerializeField] private CinemachineVirtualCamera mainCamera;

        private bool isActive = false;
        private float observationTimer = 0f;
        private bool canSkip = false;
        private float currentAngle = 0f;

        private void Update()
        {
            if (!isActive) return;

            // 更新观察计时器
            observationTimer += Time.deltaTime;

            // 自动旋转摄影机
            if (autoRotate && lookAtTarget != null)
            {
                UpdateCameraRotation();
            }

            // 达到观察时间后，允许跳过
            if (!canSkip && observationTimer >= observationTime)
            {
                canSkip = true;
                Debug.Log("[DeathCameraController] Observation complete, waiting for input to continue...");
            }

            // 检查输入（任何按键或鼠标点击）
            if (canSkip && HasAnyInput())
            {
                OnInputReceived();
            }
        }

        /// <summary>
        /// 更新摄影机旋转（围绕目标）
        /// </summary>
        private void UpdateCameraRotation()
        {
            if (lookAtTarget == null) return;

            // 更新角度
            currentAngle += rotationSpeed * rotationDirection * Time.deltaTime;
            
            // 确保角度在0-360范围内
            if (currentAngle >= 360f) currentAngle -= 360f;
            if (currentAngle < 0f) currentAngle += 360f;

            // 计算新的摄影机位置
            float angleRad = currentAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Sin(angleRad) * cameraDistance,
                cameraHeightOffset,
                Mathf.Cos(angleRad) * cameraDistance
            );

            Vector3 cameraPos = lookAtTarget.position + offset;
            transform.position = cameraPos;
            transform.LookAt(lookAtTarget.position);

            // 如果使用Cinemachine，更新Virtual Camera的位置
            if (deathCamera != null)
            {
                deathCamera.transform.position = cameraPos;
            }
        }

        /// <summary>
        /// 检查是否有任何输入
        /// </summary>
        private bool HasAnyInput()
        {
            // 检查键盘输入
            if (Keyboard.current != null)
            {
                if (Keyboard.current.anyKey.isPressed)
                {
                    return true;
                }
            }

            // 检查鼠标输入
            if (Mouse.current != null)
            {
                if (Mouse.current.leftButton.isPressed ||
                    Mouse.current.rightButton.isPressed ||
                    Mouse.current.middleButton.isPressed)
                {
                    return true;
                }
            }

            // 检查游戏手柄输入（可选）
            if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonSouth.isPressed ||
                    Gamepad.current.buttonEast.isPressed ||
                    Gamepad.current.buttonWest.isPressed ||
                    Gamepad.current.buttonNorth.isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 激活死亡观察摄影机
        /// </summary>
        public void Activate(Transform soldierTransform, Transform headTransform = null)
        {
            if (deathCamera == null)
            {
                Debug.LogError("[DeathCameraController] Death camera is not assigned!");
                return;
            }

            // 确定观察目标（优先使用头颅，否则使用士兵位置）
            Transform target = headTransform != null ? headTransform : soldierTransform;
            
            if (lookAtTarget == null)
            {
                // 如果没有指定观察目标，创建一个临时目标
                GameObject tempTarget = new GameObject("DeathCameraLookAt");
                tempTarget.transform.position = target.position;
                lookAtTarget = tempTarget.transform;
            }
            else
            {
                lookAtTarget.position = target.position;
            }

            // 设置摄影机位置
            SetupCameraPosition();

            // 禁用主摄影机
            if (mainCamera != null)
            {
                mainCamera.Priority = 0;
            }

            // 启用死亡观察摄影机
            deathCamera.Priority = 100;
            deathCamera.LookAt = lookAtTarget;
            deathCamera.Follow = lookAtTarget;

            isActive = true;
            observationTimer = 0f;
            canSkip = false;

            Debug.Log("[DeathCameraController] Death camera activated");
        }

        /// <summary>
        /// 设置摄影机位置
        /// </summary>
        private void SetupCameraPosition()
        {
            if (lookAtTarget == null) return;

            // 初始化当前角度
            currentAngle = cameraAngle;

            // 计算摄影机位置（基于角度和距离）
            float angleRad = currentAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Sin(angleRad) * cameraDistance,
                cameraHeightOffset,
                Mathf.Cos(angleRad) * cameraDistance
            );

            Vector3 cameraPos = lookAtTarget.position + offset;
            transform.position = cameraPos;
            transform.LookAt(lookAtTarget.position);

            // 如果使用Cinemachine，更新Virtual Camera的位置
            if (deathCamera != null)
            {
                deathCamera.transform.position = cameraPos;
            }
        }

        /// <summary>
        /// 输入接收（玩家按键后）
        /// </summary>
        private void OnInputReceived()
        {
            Debug.Log("[DeathCameraController] Input received, loading game over scene...");
            isActive = false;

            // 通知EscapeManager加载失败场景
            if (Managers.EscapeManager.Instance != null)
            {
                Managers.EscapeManager.Instance.LoadGameOverScene();
            }
        }

        /// <summary>
        /// 停用死亡观察摄影机
        /// </summary>
        public void Deactivate()
        {
            if (deathCamera != null)
            {
                deathCamera.Priority = 0;
            }

            if (mainCamera != null)
            {
                mainCamera.Priority = 10;
            }

            isActive = false;
        }
    }
}

