using FF1.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FF1.World
{
    /// <summary>
    /// Manages the world tilemap, terrain types, and location placement
    /// </summary>
    public class WorldMap : MonoBehaviour
    {
        [Header("Tilemaps")]
        [SerializeField] private Tilemap _waterLayer;
        [SerializeField] private Tilemap _groundLayer;
        [SerializeField] private Tilemap _detailsLayer;
        [SerializeField] private Tilemap _collisionLayer;
        [SerializeField] private Tilemap _objectsLayer;

        [Header("Configuration")]
        [SerializeField] private TerrainConfiguration _terrainConfig;
        [SerializeField] private Vector2Int _mapSize = new Vector2Int(256, 256);

        [Header("Terrain Mapping")]
        [Tooltip("Maps tile types to terrain types for gameplay logic")]
        [SerializeField] private TerrainTileMapping[] _terrainMappings;

        // Cached data
        private Dictionary<Vector3Int, TerrainType> _terrainCache = new Dictionary<Vector3Int, TerrainType>();
        private Dictionary<Vector2Int, Location> _locationMap = new Dictionary<Vector2Int, Location>();

        #region Properties
        public Vector2Int MapSize => _mapSize;
        public Bounds WorldBounds => new Bounds(
            new Vector3(_mapSize.x / 2f, _mapSize.y / 2f, 0f),
            new Vector3(_mapSize.x, _mapSize.y, 1f)
        );
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            ValidateTilemaps();
            BuildTerrainCache();
            RegisterLocations();
        }

        private void Start()
        {
            // Set up camera bounds if camera controller exists
            CameraController camera = FindFirstObjectByType<CameraController>();
            if (camera != null)
            {
                camera.SetBoundsFromWorldMap(_mapSize);
            }
        }
        #endregion

        #region Initialization
        private void ValidateTilemaps()
        {
            if (_groundLayer == null)
                Debug.LogError("Ground layer tilemap not assigned on WorldMap!");

            if (_collisionLayer == null)
                Debug.LogWarning("Collision layer not assigned - collision detection may not work properly");

            if (_terrainConfig == null)
                Debug.LogError("TerrainConfiguration not assigned on WorldMap!");
        }

        private void BuildTerrainCache()
        {
            if (_groundLayer == null) return;

            Debug.Log("Building terrain cache...");

            // Iterate through all tiles in ground layer
            BoundsInt bounds = _groundLayer.cellBounds;
            int tileCount = 0;

            foreach (Vector3Int pos in bounds.allPositionsWithin)
            {
                TileBase tile = _groundLayer.GetTile(pos);
                if (tile != null)
                {
                    TerrainType terrain = GetTerrainTypeFromTile(tile);
                    _terrainCache[pos] = terrain;
                    tileCount++;
                }
            }

            Debug.Log($"Terrain cache built: {tileCount} tiles processed");
        }

        private void RegisterLocations()
        {
            // Find all Location components in the scene
            Location[] locations = FindObjectsByType<Location>(FindObjectsSortMode.None);

            foreach (Location location in locations)
            {
                Vector2Int gridPos = WorldToGrid(location.transform.position);
                _locationMap[gridPos] = location;
            }

            Debug.Log($"Registered {locations.Length} locations");
        }
        #endregion

        #region Terrain Queries
        /// <summary>
        /// Gets the terrain type at a world position
        /// </summary>
        public TerrainType GetTerrainAtWorld(Vector3 worldPosition)
        {
            Vector3Int cellPos = _groundLayer.WorldToCell(worldPosition);
            return GetTerrainAtCell(cellPos);
        }

        /// <summary>
        /// Gets the terrain type at a grid position
        /// </summary>
        public TerrainType GetTerrainAtGrid(Vector2Int gridPosition)
        {
            Vector3Int cellPos = new Vector3Int(gridPosition.x, gridPosition.y, 0);
            return GetTerrainAtCell(cellPos);
        }

        /// <summary>
        /// Gets the terrain type at a cell position
        /// </summary>
        public TerrainType GetTerrainAtCell(Vector3Int cellPosition)
        {
            // Check cache first
            if (_terrainCache.TryGetValue(cellPosition, out TerrainType cachedTerrain))
                return cachedTerrain;

            // Cache miss - determine terrain type
            if (_groundLayer == null)
                return TerrainType.Plains;

            TileBase tile = _groundLayer.GetTile(cellPosition);
            if (tile == null)
                return TerrainType.Plains;

            TerrainType terrain = GetTerrainTypeFromTile(tile);
            _terrainCache[cellPosition] = terrain; // Cache for future queries
            return terrain;
        }

        private TerrainType GetTerrainTypeFromTile(TileBase tile)
        {
            if (_terrainMappings == null || _terrainMappings.Length == 0)
                return TerrainType.Plains;

            // Check mappings
            foreach (var mapping in _terrainMappings)
            {
                if (mapping.tile == tile)
                    return mapping.terrainType;
            }

            // Check tile name as fallback
            string tileName = tile.name.ToLower();
            if (tileName.Contains("water")) return TerrainType.Water;
            if (tileName.Contains("forest")) return TerrainType.Forest;
            if (tileName.Contains("desert")) return TerrainType.Desert;
            if (tileName.Contains("mountain")) return TerrainType.Mountain;
            if (tileName.Contains("town")) return TerrainType.Town;
            if (tileName.Contains("castle")) return TerrainType.Castle;

            return TerrainType.Plains; // Default
        }

        /// <summary>
        /// Checks if a position is walkable (no collision)
        /// </summary>
        public bool IsWalkable(Vector3 worldPosition)
        {
            if (_collisionLayer == null)
                return true;

            Vector3Int cellPos = _collisionLayer.WorldToCell(worldPosition);
            return _collisionLayer.GetTile(cellPos) == null;
        }

        /// <summary>
        /// Checks if a position is within map bounds
        /// </summary>
        public bool IsInBounds(Vector2Int gridPosition)
        {
            return gridPosition.x >= 0 && gridPosition.x < _mapSize.x &&
                   gridPosition.y >= 0 && gridPosition.y < _mapSize.y;
        }
        #endregion

        #region Location Queries
        /// <summary>
        /// Gets the location at a specific grid position
        /// </summary>
        public Location GetLocationAtGrid(Vector2Int gridPosition)
        {
            _locationMap.TryGetValue(gridPosition, out Location location);
            return location;
        }

        /// <summary>
        /// Gets the location at a world position
        /// </summary>
        public Location GetLocationAtWorld(Vector3 worldPosition)
        {
            Vector2Int gridPos = WorldToGrid(worldPosition);
            return GetLocationAtGrid(gridPos);
        }

        /// <summary>
        /// Checks if there's a location at a position
        /// </summary>
        public bool HasLocationAt(Vector2Int gridPosition)
        {
            return _locationMap.ContainsKey(gridPosition);
        }

        /// <summary>
        /// Gets all registered locations
        /// </summary>
        public IEnumerable<Location> GetAllLocations()
        {
            return _locationMap.Values;
        }
        #endregion

        #region Grid Conversion
        /// <summary>
        /// Converts world position to grid coordinates
        /// </summary>
        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            if (_groundLayer != null)
            {
                Vector3Int cellPos = _groundLayer.WorldToCell(worldPosition);
                return new Vector2Int(cellPos.x, cellPos.y);
            }

            // Fallback if no tilemap
            return new Vector2Int(
                Mathf.RoundToInt(worldPosition.x),
                Mathf.RoundToInt(worldPosition.y)
            );
        }

        /// <summary>
        /// Converts grid coordinates to world position (cell center)
        /// </summary>
        public Vector3 GridToWorld(Vector2Int gridPosition)
        {
            if (_groundLayer != null)
            {
                Vector3Int cellPos = new Vector3Int(gridPosition.x, gridPosition.y, 0);
                return _groundLayer.GetCellCenterWorld(cellPos);
            }

            // Fallback if no tilemap
            return new Vector3(gridPosition.x, gridPosition.y, 0f);
        }
        #endregion

        #region Pathfinding Support
        /// <summary>
        /// Gets neighboring walkable positions (for pathfinding)
        /// </summary>
        public List<Vector2Int> GetWalkableNeighbors(Vector2Int gridPosition, MovementMode mode)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>(4);

            Vector2Int[] directions = {
                Vector2Int.up,
                Vector2Int.down,
                Vector2Int.left,
                Vector2Int.right
            };

            foreach (Vector2Int dir in directions)
            {
                Vector2Int neighborPos = gridPosition + dir;

                if (!IsInBounds(neighborPos))
                    continue;

                TerrainType terrain = GetTerrainAtGrid(neighborPos);

                if (_terrainConfig != null && _terrainConfig.IsAccessible(terrain, mode))
                {
                    Vector3 worldPos = GridToWorld(neighborPos);
                    if (IsWalkable(worldPos))
                    {
                        neighbors.Add(neighborPos);
                    }
                }
            }

            return neighbors;
        }
        #endregion

        #region Encounter Support
        /// <summary>
        /// Gets the encounter rate modifier for a position
        /// </summary>
        public float GetEncounterRateAt(Vector3 worldPosition)
        {
            TerrainType terrain = GetTerrainAtWorld(worldPosition);

            if (_terrainConfig != null)
                return _terrainConfig.GetEncounterRate(terrain);

            return 1f;
        }

        /// <summary>
        /// Checks if encounters are enabled at a position
        /// </summary>
        public bool AreEncountersEnabledAt(Vector3 worldPosition)
        {
            TerrainType terrain = GetTerrainAtWorld(worldPosition);

            if (_terrainConfig != null)
                return _terrainConfig.AreEncountersEnabled(terrain);

            return true; // Default to enabled
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            // Draw world bounds
            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(WorldBounds.center, WorldBounds.size);

            // Draw locations
            Gizmos.color = Color.green;
            foreach (var kvp in _locationMap)
            {
                Vector3 worldPos = GridToWorld(kvp.Key);
                Gizmos.DrawWireSphere(worldPos, 0.5f);
            }
        }
        #endregion
    }

    /// <summary>
    /// Maps a tile to a terrain type
    /// </summary>
    [System.Serializable]
    public struct TerrainTileMapping
    {
        public TileBase tile;
        public TerrainType terrainType;
    }
}