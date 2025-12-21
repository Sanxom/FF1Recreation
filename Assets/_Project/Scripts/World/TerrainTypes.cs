using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Defines all terrain types in the world map
    /// </summary>
    public enum TerrainType
    {
        Plains,
        Forest,
        Desert,
        Water,
        Mountain,
        Town,
        Castle
    }

    /// <summary>
    /// Defines available movement modes for the player
    /// </summary>
    public enum MovementMode
    {
        OnFoot,
        Canoe,
        Ship,
        Airship
    }

    /// <summary>
    /// Properties and rules for each terrain type
    /// </summary>
    [System.Serializable]
    public class TerrainProperties
    {
        [Header("Basic Properties")]
        public TerrainType terrainType;
        public string displayName;

        [Header("Movement Rules")]
        public bool walkable = true;
        public bool canoeAccessible = false;
        public bool shipAccessible = false;
        public bool airshipAccessible = true; // Airship can go anywhere

        [Header("Encounter Properties")]
        [Tooltip("Multiplier for encounter rate. 1.0 = normal, higher = more encounters")]
        [Range(0f, 3f)]
        public float encounterRateModifier = 1f;

        [Tooltip("Can random encounters happen on this terrain?")]
        public bool encountersEnabled = true;

        [Header("Movement Speed")]
        [Tooltip("Speed modifier when traversing this terrain. 1.0 = normal")]
        [Range(0.1f, 2f)]
        public float speedModifier = 1f;
    }

    /// <summary>
    /// Centralized configuration for terrain properties
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainConfig", menuName = "FF1/World/Terrain Configuration")]
    public class TerrainConfiguration : ScriptableObject
    {
        [SerializeField]
        private TerrainProperties[] _terrainProperties = new TerrainProperties[]
        {
            new TerrainProperties
            {
                terrainType = TerrainType.Plains,
                displayName = "Plains",
                walkable = true,
                encounterRateModifier = 1f,
                speedModifier = 1f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Forest,
                displayName = "Forest",
                walkable = true,
                encounterRateModifier = 1.2f,
                speedModifier = 0.9f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Desert,
                displayName = "Desert",
                walkable = true,
                encounterRateModifier = 1.5f,
                speedModifier = 0.8f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Water,
                displayName = "Water",
                walkable = false,
                canoeAccessible = true,
                shipAccessible = true,
                encounterRateModifier = 0.7f,
                speedModifier = 1.2f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Mountain,
                displayName = "Mountain",
                walkable = false,
                encounterRateModifier = 0.8f,
                speedModifier = 1f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Town,
                displayName = "Town",
                walkable = true,
                encountersEnabled = false,
                speedModifier = 1f
            },
            new TerrainProperties
            {
                terrainType = TerrainType.Castle,
                displayName = "Castle",
                walkable = true,
                encountersEnabled = false,
                speedModifier = 1f
            }
        };

        /// <summary>
        /// Gets terrain properties for a specific terrain type
        /// </summary>
        public TerrainProperties GetProperties(TerrainType terrainType)
        {
            foreach (var props in _terrainProperties)
            {
                if (props.terrainType == terrainType)
                    return props;
            }

            Debug.LogWarning($"No terrain properties found for {terrainType}, returning Plains defaults");
            return _terrainProperties[0]; // Return Plains as default
        }

        /// <summary>
        /// Checks if a terrain is accessible with the given movement mode
        /// </summary>
        public bool IsAccessible(TerrainType terrain, MovementMode mode)
        {
            TerrainProperties props = GetProperties(terrain);

            return mode switch
            {
                MovementMode.OnFoot => props.walkable,
                MovementMode.Canoe => props.canoeAccessible,
                MovementMode.Ship => props.shipAccessible,
                MovementMode.Airship => props.airshipAccessible,
                _ => false
            };
        }

        /// <summary>
        /// Gets the encounter rate modifier for a terrain type
        /// </summary>
        public float GetEncounterRate(TerrainType terrain)
        {
            return GetProperties(terrain).encounterRateModifier;
        }

        /// <summary>
        /// Checks if encounters are enabled on a terrain type
        /// </summary>
        public bool AreEncountersEnabled(TerrainType terrain)
        {
            return GetProperties(terrain).encountersEnabled;
        }

        /// <summary>
        /// Gets the movement speed modifier for a terrain type
        /// </summary>
        public float GetSpeedModifier(TerrainType terrain)
        {
            return GetProperties(terrain).speedModifier;
        }
    }
}