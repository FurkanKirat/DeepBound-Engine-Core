/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for 
 * demonstration purposes. Full source resides in a private commercial repository.
 */

namespace Deepbound.Engine.EventSystem;

/// <summary>
/// Marker interface for all game and engine events. 
/// Events are constrained to 'struct' to promote stack allocation and data locality.
/// </summary>
public interface IEvent
{
    
}