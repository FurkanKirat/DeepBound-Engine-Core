using System;
using System.Runtime.CompilerServices;

namespace Deepbound.Engine.Physics.
{

    /// <summary>
    /// High-performance spatial partitioning using a linked list on arrays.
    /// Provides O(1) insertion/removal and zero-allocation queries.
    /// </summary>
    public sealed class SpatialGrid
    {
        private readonly int[] _cellHeads;      // Points to the first entity in each cell
        private readonly int[] _prevChain;      // Doubly-linked list 'previous' pointers
        private readonly int[] _nextChain;      // Doubly-linked list 'next' pointers
        
        private readonly int[] _entityCellIndices;
        
        private readonly int _width;
        private readonly int _height;

        public SpatialGrid(int width, int height, int maxEntityCount)
        {
            _width = width;
            _height = height;
            _cellHeads = new int[width * height];
            
            _prevChain = new int[maxEntityCount];
            _nextChain = new int[maxEntityCount];
            _entityCellIndices = new int[maxEntityCount];
            
            Array.Fill(_cellHeads, -1);
            Array.Fill(_prevChain, -1);
            Array.Fill(_nextChain, -1);
            Array.Fill(_entityCellIndices, -1);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int GetCellIndex(int x, int y)
        {
            if (x < 0 || x >= _width || y < 0 || y >= _height) return -1;
            return y * _width + x;
        }
        
        public void Add(int entityId, TilePosition tilePosition)
        {
            if (_entityCellIndices[entityId] != -1)
            {
                Remove(entityId); 
            }
            
            int cellIndex = GetCellIndex(tilePosition.X, tilePosition.Y);
            if (cellIndex == -1) return;

            int currentHead = _cellHeads[cellIndex];

            // Push to front of the linked list for the target cell
            _nextChain[entityId] = currentHead;
            _prevChain[entityId] = -1;

            if (currentHead != -1)
            {
                _prevChain[currentHead] = entityId;
            }

            _cellHeads[cellIndex] = entityId;
            _entityCellIndices[entityId] = cellIndex;
        }

        public void Remove(int entityId)
        {
            int cellIndex = _entityCellIndices[entityId];
            if (cellIndex == -1) return;

            // Update neighbors to maintain list integrity
            int prev = _prevChain[entityId];
            int next = _nextChain[entityId];

            if (prev != -1)
            {
                _nextChain[prev] = next;
            }
            else
            {
                _cellHeads[cellIndex] = next;
            }

            if (next != -1)
            {
                _prevChain[next] = prev;
            }

            _nextChain[entityId] = -1;
            _prevChain[entityId] = -1;
            _entityCellIndices[entityId] = -1;
        }


        public void Move(int entityId, TilePosition newTilePos)
        {
            int newCellIndex = GetCellIndex(newTilePos.X, newTilePos.Y);
            if (_entityCellIndices[entityId] == newCellIndex && newCellIndex != -1) return;
            Remove(entityId);
            Add(entityId, newTilePos);
        }
        
        public EntityEnumerable GetEntities(int x, int y)
        {
            return new EntityEnumerable(this, x, y);
        }
        
        public int GetFirstEntityInCell(int x, int y)
        {
            int idx = GetCellIndex(x, y);
            if (idx == -1) return -1;
            return _cellHeads[idx];
        }

        public int GetNextEntity(int currentEntityId)
        {
            return _nextChain[currentEntityId];
        }
    }

    /// <summary>
    /// Stack-allocated enumerator to avoid GC pressure during physics/query loops.
    /// </summary>
    public ref struct GridEntityEnumerator
    {
        private readonly SpatialGrid _grid;
        private int _currentId;
        private int _nextId;
        
        public GridEntityEnumerator(SpatialGrid grid, int x, int y)
        {
            _grid = grid;
            _currentId = -1;
            _nextId = grid.GetFirstEntityInCell(x, y);
        }
        
        public int Current => _currentId;
        
        public bool MoveNext()
        {
            if (_nextId == -1) return false;

            _currentId = _nextId;
            _nextId = _grid.GetNextEntity(_currentId);
        
            return true;
        }
    }
    
    public readonly ref struct EntityEnumerable
    {
        private readonly SpatialGrid _grid;
        private readonly int _x;
        private readonly int _y;

        public EntityEnumerable(SpatialGrid grid, int x, int y)
        {
            _grid = grid;
            _x = x;
            _y = y;
        }

        public GridEntityEnumerator GetEnumerator()
        {
            return new GridEntityEnumerator(_grid, _x, _y);
        }
    }
    
}