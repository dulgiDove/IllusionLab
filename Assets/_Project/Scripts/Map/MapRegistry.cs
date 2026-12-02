using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IllusionGame.Map
{
    [CreateAssetMenu(menuName = "Illusion Game/Map Registry", fileName = "MapRegistry")]
    public sealed class MapRegistry : ScriptableObject
    {
        private static readonly HashSet<MapId> RequiredPlayableMapIds = new()
        {
            MapId.GreyStrawberries,
            MapId.CafeWall,
            MapId.Ebbinghaus,
            MapId.VerticalHorizontal,
            MapId.Hering,
            MapId.Poggendorff,
            MapId.ShepardTables,
            MapId.SteppingFeet
        };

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

        public MapId[] GetPlayableMapIds() => entries == null
            ? Array.Empty<MapId>()
            : entries.Where(entry => entry.mapId != MapId.None && entry.prefab != null).Select(entry => entry.mapId).ToArray();

        public static bool IsCompletePlayableSet(IEnumerable<MapId> mapIds)
        {
            if (mapIds == null) return false;
            var values = mapIds.ToArray();
            return values.Length == RequiredPlayableMapIds.Count && values.Distinct().Count() == RequiredPlayableMapIds.Count &&
                   RequiredPlayableMapIds.SetEquals(values);
        }

        public MapId GetMapAtSequence(int sequence)
        {
            return entries != null && sequence >= 0 && sequence < entries.Length ? entries[sequence].mapId : MapId.None;
        }

        public bool IsFinalSequence(int sequence) => sequence >= 0 && sequence == SequenceCount - 1;
    }
}
