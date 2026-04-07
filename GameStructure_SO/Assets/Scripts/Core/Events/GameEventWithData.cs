using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Core.Events
{
    /// <summary>
    /// 带数据的事件系统（泛型）
    /// 用于传递数据的事件通信
    /// </summary>
    public abstract class GameEventWithData<T> : ScriptableObject
    {
        private readonly List<GameEventListenerWithData<T>> listeners = new List<GameEventListenerWithData<T>>();

        /// <summary>
        /// 触发事件，通知所有监听者
        /// </summary>
        public void Raise(T data)
        {
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                listeners[i].OnEventRaised(data);
            }
        }

        /// <summary>
        /// 注册监听者
        /// </summary>
        public void RegisterListener(GameEventListenerWithData<T> listener)
        {
            if (!listeners.Contains(listener))
            {
                listeners.Add(listener);
            }
        }

        /// <summary>
        /// 取消注册监听者
        /// </summary>
        public void UnregisterListener(GameEventListenerWithData<T> listener)
        {
            if (listeners.Contains(listener))
            {
                listeners.Remove(listener);
            }
        }
    }
}





