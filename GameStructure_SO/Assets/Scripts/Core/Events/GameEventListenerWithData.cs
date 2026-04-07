using UnityEngine;
using UnityEngine.Events;

namespace GameStructureSO.Core.Events
{
    /// <summary>
    /// 带数据的事件监听器（泛型）
    /// </summary>
    public abstract class GameEventListenerWithData<T> : MonoBehaviour
    {
        [Tooltip("要监听的事件")]
        [SerializeField] protected GameEventWithData<T> gameEvent;

        [Tooltip("事件触发时调用的Unity事件")]
        [SerializeField] protected UnityEvent<T> response;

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
        public void OnEventRaised(T data)
        {
            response?.Invoke(data);
        }
    }
}





