using System;
using System.Collections.Generic;
using UnityEngine;

namespace IllusionGame.Map
{
    [CreateAssetMenu(menuName = "Illusion Game/Map Registry", fileName = "MapRegistry")]
    public sealed class MapRegistry : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public MapId mapId;
            public GameObject prefab;
        }

        [SerializeField] private Entry[] entries;
        private Dictionary<MapId, GameObject> lookup;

        public GameObject GetPrefab(MapId mapId)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<MapId, GameObject>();
                foreach (var entry in entries)
                    if (entry.mapId != MapId.None && entry.prefab != null) lookup[entry.mapId] = entry.prefab;
            }
            return lookup.TryGetValue(mapId, out var prefab) ? prefab : null;
        }

        public int SequenceCount => entries?.Length ?? 0;

        public MapId GetMapAtSequence(int sequence)
        {
            return entries != null && sequence >= 0 && sequence < entries.Length ? entries[sequence].mapId : MapId.None;
        }

        public bool IsFinalSequence(int sequence) => sequence >= 0 && sequence == SequenceCount - 1;
    }
}
