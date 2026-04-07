using UnityEngine;
using GameStructureSO.Game.Escape.Data;

namespace GameStructureSO.Game.Escape.Controllers
{
    /// <summary>
    /// 掩体控制器
    /// 管理掩体的区域和交互
    /// </summary>
    public class CoverController : MonoBehaviour
    {
        [Header("Data References")]
        [Tooltip("掩体数据")]
        [SerializeField] private CoverData coverData;

        [Header("Settings")]
        [Tooltip("掩体范围（如果为0，则使用CoverData中的范围）")]
        [SerializeField] private float coverRadius = 0f;

        [Tooltip("检测中心点（如果为空，使用transform.position）")]
        [SerializeField] private Transform detectionCenter;

        [Tooltip("使用碰撞体检测（对于Building等大型掩体更准确）")]
        [SerializeField] private bool useColliderDetection = false;

        [Tooltip("碰撞体（如果使用碰撞体检测）")]
        [SerializeField] private Collider coverCollider;

        [Tooltip("是否显示范围")]
        [SerializeField] private bool showGizmos = true;

        private SoldierController playerInCover = null;

        private void Start()
        {
            // 初始化检测中心点
            if (detectionCenter == null)
            {
                detectionCenter = transform;
            }

            // 初始化范围（如果未设置，使用CoverData中的范围）
            if (coverRadius <= 0f && coverData != null)
            {
                coverRadius = coverData.coverRadius;
            }

            // 如果使用碰撞体检测，尝试自动查找碰撞体
            if (useColliderDetection && coverCollider == null)
            {
                coverCollider = GetComponent<Collider>();
                if (coverCollider == null)
                {
                    coverCollider = GetComponentInChildren<Collider>();
                }
            }
        }

        private void Update()
        {
            CheckPlayerInCover();
        }

        /// <summary>
        /// 检查玩家是否在掩体内
        /// </summary>
        private void CheckPlayerInCover()
        {
            SoldierController player = FindFirstObjectByType<SoldierController>();
            if (player == null) return;

            bool isInRange = false;

            // 使用碰撞体检测（更准确，适合Building等大型掩体）
            if (useColliderDetection && coverCollider != null)
            {
                // 检查玩家的位置是否在碰撞体内
                Vector3 playerPos = player.transform.position;
                Vector3 closestPoint = coverCollider.ClosestPoint(playerPos);
                isInRange = Vector3.Distance(playerPos, closestPoint) < 0.1f;
            }
            else
            {
                // 使用距离检测
                Vector3 detectionPos = detectionCenter != null ? detectionCenter.position : transform.position;
                float distance = Vector3.Distance(detectionPos, player.transform.position);
                isInRange = distance <= coverRadius;
            }

            if (isInRange && playerInCover == null)
            {
                // 玩家进入掩体
                playerInCover = player;
                player.EnterCover(this);
                Debug.Log($"[CoverController] Player entered cover: {coverData?.coverName ?? "Unknown"}");
            }
            else if (!isInRange && playerInCover == player)
            {
                // 玩家离开掩体
                player.ExitCover();
                playerInCover = null;
                Debug.Log($"[CoverController] Player exited cover: {coverData?.coverName ?? "Unknown"}");
            }
        }

        /// <summary>
        /// 检查位置是否在掩体内
        /// </summary>
        public bool IsPositionInCover(Vector3 position)
        {
            if (useColliderDetection && coverCollider != null)
            {
                Vector3 closestPoint = coverCollider.ClosestPoint(position);
                return Vector3.Distance(position, closestPoint) < 0.1f;
            }
            else
            {
                Vector3 detectionPos = detectionCenter != null ? detectionCenter.position : transform.position;
                float distance = Vector3.Distance(detectionPos, position);
                return distance <= coverRadius;
            }
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            // 绘制掩体范围
            if (coverData != null)
            {
                Gizmos.color = GetCoverColor(coverData.coverType);
            }
            else
            {
                Gizmos.color = Color.green;
            }

            Vector3 detectionPos = detectionCenter != null ? detectionCenter.position : transform.position;
            float radius = coverRadius > 0f ? coverRadius : (coverData != null ? coverData.coverRadius : 5f);

            // 如果使用碰撞体检测，绘制碰撞体边界
            if (useColliderDetection && coverCollider != null)
            {
                if (coverCollider is BoxCollider boxCollider)
                {
                    Gizmos.matrix = coverCollider.transform.localToWorldMatrix;
                    Gizmos.DrawWireCube(boxCollider.center, boxCollider.size);
                }
                else if (coverCollider is SphereCollider sphereCollider)
                {
                    Gizmos.matrix = Matrix4x4.identity;
                    Gizmos.DrawWireSphere(
                        coverCollider.transform.TransformPoint(sphereCollider.center),
                        sphereCollider.radius * coverCollider.transform.lossyScale.x
                    );
                }
                else if (coverCollider is CapsuleCollider capsuleCollider)
                {
                    // DrawWireCapsule 在旧版本Unity中不存在，使用替代方法
                    Gizmos.matrix = coverCollider.transform.localToWorldMatrix;
                    Vector3 center = capsuleCollider.center;
                    float height = capsuleCollider.height;
                    float capsuleRadius = capsuleCollider.radius;
                    
                    // 绘制胶囊体的两个半球和中间的圆柱
                    // 上半球
                    Gizmos.DrawWireSphere(center + Vector3.up * (height / 2f - capsuleRadius), capsuleRadius);
                    // 下半球
                    Gizmos.DrawWireSphere(center - Vector3.up * (height / 2f - capsuleRadius), capsuleRadius);
                    // 中间的圆柱（用线框表示）
                    Vector3 top = center + Vector3.up * (height / 2f - capsuleRadius);
                    Vector3 bottom = center - Vector3.up * (height / 2f - capsuleRadius);
                    Gizmos.DrawLine(top + Vector3.right * capsuleRadius, bottom + Vector3.right * capsuleRadius);
                    Gizmos.DrawLine(top - Vector3.right * capsuleRadius, bottom - Vector3.right * capsuleRadius);
                    Gizmos.DrawLine(top + Vector3.forward * capsuleRadius, bottom + Vector3.forward * capsuleRadius);
                    Gizmos.DrawLine(top - Vector3.forward * capsuleRadius, bottom - Vector3.forward * capsuleRadius);
                }
            }
            else
            {
                // 绘制球形范围
                Gizmos.DrawWireSphere(detectionPos, radius);
            }
        }

        /// <summary>
        /// 根据掩体类型获取颜色
        /// </summary>
        private Color GetCoverColor(CoverType coverType)
        {
            switch (coverType)
            {
                case CoverType.Grass:
                    return Color.green;
                case CoverType.Rocks:
                    return Color.grey;
                case CoverType.Bush:
                    return new Color(0f, 0.5f, 0f); // 深绿色
                case CoverType.Forest:
                    return new Color(0f, 0.3f, 0f); // 更深绿色
                case CoverType.Cave:
                    return Color.black;
                case CoverType.Building:
                    return Color.blue;
                case CoverType.Debris:
                    return Color.red;
                default:
                    return Color.white;
            }
        }

        // Getters
        public CoverData CoverData => coverData;
        public float CoverRadius => coverRadius;
    }
}

