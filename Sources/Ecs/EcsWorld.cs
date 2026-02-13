/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;
using System.Collections.Generic;
using Deepbound.Engine.ECS;

namespace Deepbound.Engine.Ecs
{
    /// <summary>
    /// [TECHNICAL SHOWCASE] - Deepbound Engine Core
    /// This class demonstrates the high-performance Entity Registry and Lifecycle management.
    /// Internal component storage (ComponentPools) utilizes a cache-friendly SoA layout 
    /// and is managed in the private repository.
    /// </summary>
    public sealed class EcsWorld
    {
        private ComponentMask[] _entityMasks;
        private readonly Dictionary<Type, object> _pools = new(); // Abstracted for showcase
        
        private int _nextEntityId = 0;
        private readonly Stack<int> _recycledIds = new();
        private int _capacity;
        
        public int EntityCount { get; private set; } = 0;
        /// <summary>
        /// Returns the highest entity ID currently assigned. 
        /// Used for efficient linear iteration across component pools.
        /// </summary>
        public int MaxId => _nextEntityId;

        public EcsWorld(int initialCapacity = 1024)
        {
            _capacity = initialCapacity;
            _entityMasks = new ComponentMask[_capacity];
        }

        /// <summary>
        /// Implementing ID recycling via a stack to maintain high memory density 
        /// and avoid entity ID fragmentation over time.
        /// </summary>
        public int CreateEntity()
        {
            int id = _recycledIds.Count > 0 ? _recycledIds.Pop() : _nextEntityId++;
            EnsureCapacity(id);
            _entityMasks[id].Clear();
            EntityCount++;
            return id;
        }

        public void DeleteEntity(int entityId)
        {
            _entityMasks[entityId].Clear();
            _recycledIds.Push(entityId);
            EntityCount--;
        }

        /// <summary>
        /// Adds a component to an entity. Uses Static Type Indexing for O(1) performance.
        /// </summary>
        public ref T AddComponent<T>(int entityId) where T : struct, IComponent
        {
            int typeId = ComponentType<T>.Id; // Static Generic Type Indexing
            _entityMasks[entityId].Add(typeId);
            
            // Returns a reference to avoid memory copying of large component structs.
            return ref GetPool<T>().Add(entityId);
        }

        public void RemoveComponent<T>(int entityId) where T : struct, IComponent
        {
            int typeId = ComponentType<T>.Id;
            _entityMasks[entityId].Remove(typeId);
            GetPool<T>().Remove(entityId);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool HasComponent<T>(int entityId) where T : struct, IComponent
        {
            int typeId = ComponentType<T>.Id;
            return _entityMasks[entityId].Has(typeId);
        }

        /// <summary>
        /// Returns a reference to the component, avoiding unnecessary memory copying.
        /// </summary>
        public ref T GetComponent<T>(int entityId) where T : struct, IComponent
        {
            return ref GetPool<T>().Get(entityId);
        }

        public FilterBuilder Filter<T>() where T : struct, IComponent
        {
            return new FilterBuilder(this).With<T>();
        }

        /// <summary>
        /// Internal pool retrieval logic. 
        /// Implementations of IComponentPool are handled in the core engine.
        /// </summary>
        private dynamic GetPool<T>() where T : struct, IComponent
        {
            var type = typeof(T);
            if (!_pools.TryGetValue(type, out var pool))
            {
                // Pool creation logic is internal to the engine core.
                throw new NotImplementedException("ComponentPool implementation is internal.");
            }
            return pool;
        }

        private void EnsureCapacity(int id)
        {
            if (id >= _capacity)
            {
                _capacity *= 2;
                // Resizing the core mask array to accommodate new entities
                Array.Resize(ref _entityMasks, _capacity);
                // In full implementation, this triggers Resize on all registered pools.
            }
        }

        public ref ComponentMask GetEntityMask(int entityId)
        {
            return ref _entityMasks[entityId];
        }
    }
}