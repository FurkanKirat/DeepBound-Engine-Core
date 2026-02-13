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
    /// Marker interface for all component data.
    /// Components must be 'struct' to ensure cache-friendly SoA/AoS memory layouts
    /// and to support zero-copy 'ref' returns.
    /// </summary>
    public interface IComponent
    {
        
    }
}