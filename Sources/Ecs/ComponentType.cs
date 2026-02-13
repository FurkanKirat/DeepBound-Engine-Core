/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

namespace Deepbound.Engine.ECS
{
    internal static class ComponentTypeCounter
    {
        internal static int Counter = 0;
    }
    
    // Static generic initialization trick to achieve zero-cost type identification.
    // This replaces expensive Dictionary<Type, int> lookups with direct static field access.
    public static class ComponentType<T> where T : struct
    {
        public static readonly int Id = ComponentTypeCounter.Counter++;
    }
}