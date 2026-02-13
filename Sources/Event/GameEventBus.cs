/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for 
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace Deepbound.Engine.EventSystem
{
    public sealed class GameEventBus : IEventBus
    {
        private readonly Dictionary<Type, List<object>> _listeners = new();

        public void Subscribe<T>(Action<T> listener) where T : struct, IEvent
        {
            var list = GetListeners<T>();
            list.Add(listener);
        }

        public void Unsubscribe<T>(Action<T> listener) where T : struct, IEvent
        {
            var list = GetListeners<T>();
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if ((Action<T>)list[i] == listener)
                {
                    list.RemoveAt(i);
                    break;
                }
            }
        }

        public void Publish<T>(in T evt) where T : struct, IEvent
        {
            var listeners = GetListeners<T>();
            var count = listeners.Count;
            
            if (count == 0)
                return;

			// Using ArrayPool to prevent garbage collection during high-frequency event broadcasting.
			// This ensures stable frame times even under heavy messaging load.
            var pool = ArrayPool<object>.Shared;
            var listenersCopy = pool.Rent(count);
            
            try
            {
                listeners.CopyTo(listenersCopy, 0);
                
                for (int i = 0; i < count; i++)
                {
                    var listener = (Action<T>)listenersCopy[i];
                    listener.Invoke(evt);
                }
            }
            finally
            {
                pool.Return(listenersCopy, clearArray: true);
            }
        }

        public void ClearListeners()
        {
            _listeners.Clear();
        }
        
        private List<object> GetListeners<T>() where T : struct, IEvent
        {
            var type = typeof(T);

            if (!_listeners.TryGetValue(type, out var list))
            {
                list = new List<object>();
                _listeners[type] = list;
            }
            return list;
        }
    }

}