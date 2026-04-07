using UnityEngine;
using GameStructureSO.Core.Data;
using GameStructureSO.Core.Managers;

namespace GameStructureSO.Examples
{
    /// <summary>
    /// 玩家控制器示例
    /// 展示如何使用PlayerData ScriptableObject
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Data Reference")]
        [Tooltip("玩家数据引用")]
        [SerializeField] private PlayerData playerData;

        private Rigidbody rb;
        private Vector3 moveDirection;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            
            // 如果没有指定playerData，尝试从DataManager获取
            if (playerData == null && DataManager.Instance != null)
            {
                playerData = DataManager.Instance.PlayerData;
            }
        }

        private void Update()
        {
            HandleInput();
        }

        private void FixedUpdate()
        {
            Move();
        }

        /// <summary>
        /// 处理输入
        /// </summary>
        private void HandleInput()
        {
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            
            moveDirection = new Vector3(horizontal, 0f, vertical).normalized;

            if (Input.GetButtonDown("Jump") && IsGrounded())
            {
                Jump();
            }
        }

        /// <summary>
        /// 移动
        /// </summary>
        private void Move()
        {
            if (playerData != null)
            {
                Vector3 movement = moveDirection * playerData.moveSpeed;
                rb.linearVelocity = new Vector3(movement.x, rb.linearVelocity.y, movement.z);
            }
        }

        /// <summary>
        /// 跳跃
        /// </summary>
        private void Jump()
        {
            if (playerData != null)
            {
                rb.AddForce(Vector3.up * playerData.jumpForce, ForceMode.Impulse);
            }
        }

        /// <summary>
        /// 检查是否在地面上
        /// </summary>
        private bool IsGrounded()
        {
            return Physics.Raycast(transform.position, Vector3.down, 1.1f);
        }

        /// <summary>
        /// 受到伤害
        /// </summary>
        public void TakeDamage(float damage)
        {
            if (playerData != null)
            {
                playerData.TakeDamage(damage);
                Debug.Log($"[PlayerController] Player took {damage} damage. Health: {playerData.health}");
            }
        }
    }
}





