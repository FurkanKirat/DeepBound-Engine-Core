/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;

namespace Deepbound.Engine.EventSystem
{
    /// <summary>
    /// Defines a type-safe, performance-oriented messaging contract.
    /// Supports high-frequency event broadcasting with minimal memory overhead.
    /// </summary>
    public interface IEventBus
    {
        // 'in' modifier is used here to pass structs by reference to avoid copying overhead.
        public void Publish<T>(in T evt) where T : struct, IEvent;
        public void Subscribe<T>(Action<T> handler) where T : struct, IEvent;
        public void Unsubscribe<T>(Action<T> handler) where T : struct, IEvent;
    }
}