using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Kênh chung để các hệ thống báo tin cho nhau mà không cần biết nhau.
    // Người nghe được gọi theo đúng thứ tự đăng ký.
    public class EventBus
    {
        readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler)
        {
            Delegate current;
            handlers.TryGetValue(typeof(T), out current);
            handlers[typeof(T)] = Delegate.Combine(current, handler);
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            Delegate current;
            if (handlers.TryGetValue(typeof(T), out current)) handlers[typeof(T)] = Delegate.Remove(current, handler);
        }

        public void Publish<T>(T message)
        {
            Delegate current;
            if (handlers.TryGetValue(typeof(T), out current) && current != null) ((Action<T>)current)(message);
        }
    }
}
