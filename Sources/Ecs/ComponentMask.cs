/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;
using System.Runtime.CompilerServices;

namespace Deepbound.Engine.ECS
{
    public unsafe struct ComponentMask : IEquatable<ComponentMask>
    {
        private fixed ulong _bits[4];
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(int index)
        {
            // Fast index calculation: index >> 6 is equivalent to index / 64
            // index & 63 is equivalent to index % 64
            _bits[index >> 6] |= (1UL << (index & 63));
        }

        // Encourages the JIT compiler to inline this method to eliminate function call overhead 
        // in performance-critical hot paths.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Remove(int index)
        {
            _bits[index >> 6] &= ~(1UL << (index & 63));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool Has(int index)
        {
            return (_bits[index >> 6] & (1UL << (index & 63))) != 0;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool IsEmpty()
        {
            return _bits[0] == 0 && _bits[1] == 0 && _bits[2] == 0 && _bits[3] == 0;
        }
        
        public readonly int GetBitCount()
        {
            // Iterates through fixed blocks to accumulate set bits using the PopCount algorithm.
            ulong count = 0;
            for(int i = 0; i < 4; i++)
            {
                count += PopCount(_bits[i]);
            }
            return (int)count;
        }
        
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong PopCount(ulong i)
        {
            // Highly optimized Hamming Weight (PopCount) algorithm to count set bits in O(1) time.
            // Note: Manual implementation is used instead of .NET's BitOperations.PopCount 
            // to ensure compatibility across all Unity scripting backends (Mono/IL2CPP) 
            // and older .NET Standard versions.
            i = i - ((i >> 1) & 0x5555555555555555UL);
            i = (i & 0x3333333333333333UL) + ((i >> 2) & 0x3333333333333333UL);
            i = (i + (i >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return ((i * 0x0101010101010101UL) >> 56);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool Contains(ref ComponentMask other)
        {
            // Performs a bitwise AND to check if the current mask satisfies all bits of the target mask.
            // This is the core of high-speed entity filtering.
            if ((_bits[0] & other._bits[0]) != other._bits[0]) return false;
            if ((_bits[1] & other._bits[1]) != other._bits[1]) return false;
            if ((_bits[2] & other._bits[2]) != other._bits[2]) return false;
            if ((_bits[3] & other._bits[3]) != other._bits[3]) return false;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            _bits[0] = 0;
            _bits[1] = 0;
            _bits[2] = 0;
            _bits[3] = 0;
        }

        public bool Equals(ComponentMask other)
        {
            return _bits[0] == other._bits[0] &&
                   _bits[1] == other._bits[1] &&
                   _bits[2] == other._bits[2] &&
                   _bits[3] == other._bits[3];
        }

        public override bool Equals(object obj)
        {
            return obj is ComponentMask other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_bits[0], _bits[1], _bits[2], _bits[3]);
        }
        
        public static bool operator ==(ComponentMask left, ComponentMask right) => left.Equals(right);
        public static bool operator !=(ComponentMask left, ComponentMask right) => !left.Equals(right);
    }
}