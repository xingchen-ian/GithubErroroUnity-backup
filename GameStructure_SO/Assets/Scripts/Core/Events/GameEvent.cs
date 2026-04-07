using System.Collections.Generic;
using UnityEngine;

namespace GameStructureSO.Core.Events
{
    /// <summary>
    /// 基于ScriptableObject的事件系统
    /// 用于解耦游戏中的事件通信
    /// </summary>
    [CreateAssetMenu(fileName = "New Game Event", menuName = "Game Structure SO/Events/Game Event")]
    public class GameEvent : ScriptableObject
    {
        private readonly List<GameEventListener> listeners = new List<GameEventListener>();

        /// <summary>
        /// 触发事件，通知所有监听者
        /// </summary>
        public void Raise()
        {
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                listeners[i].OnEventRaised();
            }
        }

        /// <summary>
        /// 注册监听者
        /// </summary>
        public void RegisterListener(GameEventListener listener)
        {
            if (!listeners.Contains(listener))
            {
                listeners.Add(listener);
            }
        }

        /// <summary>
        /// 取消注册监听者
        /// </summary>
        public void UnregisterListener(GameEventListener listener)
        {
            if (listeners.Contains(listener))
            {
                listeners.Remove(listener);
            }
        }
    }
}





