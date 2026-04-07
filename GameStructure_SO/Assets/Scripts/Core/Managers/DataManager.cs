using UnityEngine;
using GameStructureSO.Core.Data;

namespace GameStructureSO.Core.Managers
{
    /// <summary>
    /// 数据管理器
    /// 管理所有ScriptableObject数据的加载和保存
    /// </summary>
    public class DataManager : MonoBehaviour
    {
        private static DataManager instance;
        public static DataManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<DataManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("DataManager");
                        instance = go.AddComponent<DataManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        [Header("Data References")]
        [Tooltip("玩家数据引用")]
        [SerializeField] private PlayerData playerData;

        public PlayerData PlayerData => playerData;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// 重置玩家数据
        /// </summary>
        public void ResetPlayerData()
        {
            if (playerData != null)
            {
                playerData.Reset();
                Debug.Log("[DataManager] Player data reset");
            }
        }

        /// <summary>
        /// 保存数据（如果需要持久化，可以扩展为使用PlayerPrefs或JSON）
        /// </summary>
        public void SaveData()
        {
            // 这里可以扩展为保存到PlayerPrefs或文件系统
            Debug.Log("[DataManager] Data saved");
        }

        /// <summary>
        /// 加载数据
        /// </summary>
        public void LoadData()
        {
            // 这里可以扩展为从PlayerPrefs或文件系统加载
            Debug.Log("[DataManager] Data loaded");
        }
    }
}





