using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Spatial partitioning system for efficient collision detection and queries.
    /// Uses a grid-based approach to organize objects in 3D space.
    /// </summary>
    public class SpatialGrid
    {
        private readonly float _cellSize;
        private readonly Dictionary<Vector3Int, List<GameObject>> _cells;
        private readonly Dictionary<GameObject, Vector3Int> _objectToCell;
        private readonly Dictionary<GameObject, Vector3> _objectPositions;

        /// <summary>
        /// Initializes a new spatial grid with specified cell size.
        /// </summary>
        /// <param name="cellSize">Size of each grid cell in world units</param>
        public SpatialGrid(float cellSize)
        {
            _cellSize = cellSize;
            _cells = new Dictionary<Vector3Int, List<GameObject>>();
            _objectToCell = new Dictionary<GameObject, Vector3Int>();
            _objectPositions = new Dictionary<GameObject, Vector3>();
        }

        /// <summary>
        /// Registers a game object at a specific position in the spatial grid.
        /// </summary>
        /// <param name="obj">GameObject to register</param>
        /// <param name="position">World position of the object</param>
        public void RegisterObject(GameObject obj, Vector3 position)
        {
            if (obj == null) return;

            Vector3Int cellCoord = WorldToCell(position);

            // Create cell if it doesn't exist
            if (!_cells.ContainsKey(cellCoord))
            {
                _cells[cellCoord] = new List<GameObject>();
            }

            // Add object to cell and store its position
            _cells[cellCoord].Add(obj);
            _objectToCell[obj] = cellCoord;
            _objectPositions[obj] = position;
        }

        /// <summary>
        /// Updates the position of a registered object in the grid.
        /// </summary>
        /// <param name="obj">GameObject to update</param>
        /// <param name="oldPosition">Previous world position</param>
        /// <param name="newPosition">New world position</param>
        public void UpdateObjectPosition(GameObject obj, Vector3 oldPosition, Vector3 newPosition)
        {
            if (obj == null) return;

            // If object is not registered, nothing to update
            if (!_objectToCell.ContainsKey(obj)) return;

            // Use the stored cell coordinate, not the calculated one from oldPosition
            // This ensures we work with the actual current cell
            Vector3Int oldCell = _objectToCell[obj];
            Vector3Int newCell = WorldToCell(newPosition);

            // Update stored position
            _objectPositions[obj] = newPosition;

            // If same cell, no cell reassignment needed
            if (oldCell == newCell) return;

            // Remove from old cell
            if (_cells.ContainsKey(oldCell))
            {
                _cells[oldCell].Remove(obj);

                // Clean up empty cell
                if (_cells[oldCell].Count == 0)
                {
                    _cells.Remove(oldCell);
                }
            }

            // Add to new cell
            if (!_cells.ContainsKey(newCell))
            {
                _cells[newCell] = new List<GameObject>();
            }
            _cells[newCell].Add(obj);
            _objectToCell[obj] = newCell;
        }

        /// <summary>
        /// Unregisters a game object from the spatial grid.
        /// </summary>
        /// <param name="obj">GameObject to unregister</param>
        /// <param name="position">World position of the object</param>
        public void UnregisterObject(GameObject obj, Vector3 position)
        {
            if (obj == null) return;

            if (!_objectToCell.ContainsKey(obj)) return;

            Vector3Int cellCoord = _objectToCell[obj];

            // Remove from cell
            if (_cells.ContainsKey(cellCoord))
            {
                _cells[cellCoord].Remove(obj);

                // Clean up empty cell
                if (_cells[cellCoord].Count == 0)
                {
                    _cells.Remove(cellCoord);
                }
            }

            // Remove from object tracking
            _objectToCell.Remove(obj);
            _objectPositions.Remove(obj);
        }

        /// <summary>
        /// Queries all objects within a specified radius of a center point.
        /// </summary>
        /// <param name="center">Center point of the query sphere</param>
        /// <param name="radius">Radius of the query sphere</param>
        /// <returns>List of GameObjects within the radius</returns>
        public List<GameObject> QueryRadius(Vector3 center, float radius)
        {
            List<GameObject> results = new List<GameObject>();

            // Calculate cell range to check
            Vector3Int centerCell = WorldToCell(center);
            int cellRange = Mathf.CeilToInt(radius / _cellSize);

            float radiusSquared = radius * radius;

            // Check all cells in range
            for (int x = -cellRange; x <= cellRange; x++)
            {
                for (int y = -cellRange; y <= cellRange; y++)
                {
                    for (int z = -cellRange; z <= cellRange; z++)
                    {
                        Vector3Int cellCoord = new Vector3Int(
                            centerCell.x + x,
                            centerCell.y + y,
                            centerCell.z + z
                        );

                        if (!_cells.ContainsKey(cellCoord)) continue;

                        // Check each object in the cell
                        foreach (var obj in _cells[cellCoord])
                        {
                            if (obj == null) continue;

                            // Use stored position for distance calculation
                            if (!_objectPositions.TryGetValue(obj, out Vector3 objPos))
                                continue;

                            // Use square distance to avoid expensive sqrt
                            float distSquared = (objPos - center).sqrMagnitude;
                            if (distSquared <= radiusSquared)
                            {
                                results.Add(obj);
                            }
                        }
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Queries all objects within a rectangular box region.
        /// </summary>
        /// <param name="min">Minimum corner of the box</param>
        /// <param name="max">Maximum corner of the box</param>
        /// <returns>List of GameObjects within the box</returns>
        public List<GameObject> QueryBox(Vector3 min, Vector3 max)
        {
            List<GameObject> results = new List<GameObject>();

            // Calculate cell range
            Vector3Int minCell = WorldToCell(min);
            Vector3Int maxCell = WorldToCell(max);

            // Check all cells in range
            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    for (int z = minCell.z; z <= maxCell.z; z++)
                    {
                        Vector3Int cellCoord = new Vector3Int(x, y, z);

                        if (!_cells.ContainsKey(cellCoord)) continue;

                        // Check each object in the cell
                        foreach (var obj in _cells[cellCoord])
                        {
                            if (obj == null) continue;

                            // Use stored position for bounds check
                            if (!_objectPositions.TryGetValue(obj, out Vector3 pos))
                                continue;

                            if (pos.x >= min.x && pos.x <= max.x &&
                                pos.y >= min.y && pos.y <= max.y &&
                                pos.z >= min.z && pos.z <= max.z)
                            {
                                results.Add(obj);
                            }
                        }
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Gets all objects currently registered in the spatial grid.
        /// </summary>
        /// <returns>List of all registered GameObjects</returns>
        public List<GameObject> GetAllObjects()
        {
            List<GameObject> allObjects = new List<GameObject>();

            foreach (var obj in _objectToCell.Keys)
            {
                if (obj != null)
                {
                    allObjects.Add(obj);
                }
            }

            return allObjects;
        }

        /// <summary>
        /// Gets the number of objects currently registered in the spatial grid.
        /// </summary>
        /// <returns>Count of registered objects</returns>
        public int GetObjectCount()
        {
            return _objectToCell.Count;
        }

        /// <summary>
        /// Clears all objects from the spatial grid.
        /// </summary>
        public void Clear()
        {
            _cells.Clear();
            _objectToCell.Clear();
            _objectPositions.Clear();
        }

        /// <summary>
        /// Gets debug information about the spatial grid state.
        /// </summary>
        /// <returns>Debug string with grid statistics</returns>
        public string GetDebugInfo()
        {
            int totalObjects = GetObjectCount();
            int totalCells = _cells.Count;
            int nonEmptyCells = 0;

            foreach (var cell in _cells.Values)
            {
                if (cell.Count > 0) nonEmptyCells++;
            }

            return $"SpatialGrid: {totalObjects} objects in {totalCells} cells ({nonEmptyCells} non-empty), Cell Size: {_cellSize}";
        }

        /// <summary>
        /// Converts world position to grid cell coordinate.
        /// </summary>
        private Vector3Int WorldToCell(Vector3 worldPosition)
        {
            return new Vector3Int(
                Mathf.FloorToInt(worldPosition.x / _cellSize),
                Mathf.FloorToInt(worldPosition.y / _cellSize),
                Mathf.FloorToInt(worldPosition.z / _cellSize)
            );
        }
    }
}
