/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System.Runtime.CompilerServices;

namespace Deepbound.Engine.ECS
{
    /// <summary>
    /// A stack-allocated enumerator for iterating through entities that match a specific ComponentMask.
    /// Designed as a 'struct' to ensure zero heap allocation during iteration.
    /// </summary>
    public struct EntityEnumerator
    {
        private readonly EcsWorld  _world;
        private ComponentMask _targetMask;
        private int _currentId;
        private readonly int _maxId;

        public EntityEnumerator(EcsWorld world, ComponentMask targetMask)
        {
            _world = world;
            _targetMask = targetMask;
            _currentId = -1;
            _maxId = _world.MaxId;
        }
        
        public int Current
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _currentId;
        }

        /// <summary>
        /// Advances to the next entity that contains the target component mask.
        /// Performs bitwise mask comparison for maximum performance.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            while (++_currentId < _maxId)
            {
                ref var entityMask = ref _world.GetEntityMask(_currentId);

                if (entityMask.Contains(ref _targetMask))
                {
                    return true;
                }
            }
            
            return false;
        }
    }
}