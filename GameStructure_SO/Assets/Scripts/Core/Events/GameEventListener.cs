using UnityEngine;
using UnityEngine.Events;

namespace GameStructureSO.Core.Events
{
    /// <summary>
    /// 游戏事件监听器组件
    /// 可以附加到GameObject上监听GameEvent
    /// </summary>
    public class GameEventListener : MonoBehaviour
    {
        [Tooltip("要监听的事件")]
        [SerializeField] private GameEvent gameEvent;

        [Tooltip("事件触发时调用的Unity事件")]
        [SerializeField] private UnityEvent response;

        private void OnEnable()
        {
            if (gameEvent != null)
            {
                gameEvent.RegisterListener(this);
            }
        }

        private void OnDisable()
        {
            if (gameEvent != null)
            {
                gameEvent.UnregisterListener(this);
            }
        }

        /// <summary>
        /// 当事件被触发时调用
        /// </summary>
        public void OnEventRaised()
        {
            response?.Invoke();
        }
    }
}





