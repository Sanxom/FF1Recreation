using UnityEngine;

namespace FF1.World
{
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