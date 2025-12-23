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
}