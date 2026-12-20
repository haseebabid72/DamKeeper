using System;
using System.Collections.Generic;
using UnityEngine;

namespace DamKeeper.Core
{
    /// <summary>
    /// Reusable generic object pool that activates/deactivates existing instances instead of Instantiate/Destroy.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly Func<T> _createFunc;
        private readonly Transform _parent;
        private readonly Stack<T> _available = new Stack<T>();
        private readonly List<T> _active = new List<T>();

        public int TotalCreated { get; private set; }
        public int AvailableCount => _available.Count;
        public int ActiveCount => _active.Count;

        public ObjectPool(Func<T> createFunc, Transform parent = null, int initialCapacity = 0)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _parent = parent;
            Prewarm(initialCapacity);
        }

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = CreateInstance();
                item.gameObject.SetActive(false);
                _available.Push(item);
            }
        }

        public T Get()
        {
            T item = _available.Count > 0 ? _available.Pop() : CreateInstance();
            item.gameObject.SetActive(true);
            _active.Add(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            _active.Remove(item);
            item.gameObject.SetActive(false);
            if (_parent != null && item.transform.parent != _parent)
            {
                item.transform.SetParent(_parent, false);
            }
            _available.Push(item);
        }

        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                T item = _active[i];
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    _available.Push(item);
                }
            }
            _active.Clear();
        }

        public IReadOnlyList<T> ActiveItems => _active;

        private T CreateInstance()
        {
            T item = _createFunc();
            TotalCreated++;
            if (_parent != null && item.transform.parent != _parent)
            {
                item.transform.SetParent(_parent, false);
            }
            return item;
        }
    }
}
