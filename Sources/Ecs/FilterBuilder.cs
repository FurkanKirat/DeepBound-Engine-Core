/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

namespace Deepbound.Engine.ECS
{
    /// <summary>
    /// Provides a Fluent API to construct entity filters based on component requirements.
    /// Used by systems to query specific groups of entities efficiently.
    /// </summary>
    public sealed class FilterBuilder
    {
        private readonly EcsWorld _world;
        private ComponentMask _mask;

        public FilterBuilder(EcsWorld world)
        {
            _world = world;
            _mask = new ComponentMask();
        }

        /// <summary>
        /// Includes entities that possess the specified component.
        /// </summary>
        public FilterBuilder With<T>() where T : struct
        {
            int typeId = ComponentType<T>.Id;
            _mask.Add(typeId);
            return this;
        }
        
        /// <summary>
        /// Excludes entities that possess the specified component.
        /// </summary>
        public FilterBuilder Without<T>() where T : struct
        {
            int typeId = ComponentType<T>.Id;
            _mask.Remove(typeId);
            return this;
        }
        
        /// <summary>
        /// Returns an enumerator to iterate over entities matching the built mask.
        /// Enables the use of 'foreach' on the FilterBuilder.
        /// </summary>
        public EntityEnumerator GetEnumerator() => new(_world, _mask);
    }
}