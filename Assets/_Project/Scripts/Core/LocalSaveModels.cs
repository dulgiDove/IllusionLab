using System;
using System.Collections.Generic;
using IllusionGame.Map;

namespace IllusionGame.Core
{
    [Serializable]
    public sealed class SettingsData
    {
        public bool fullscreen = true;
        public int resolutionIndex = 1;
        public float bgmVolume = 1f;
        public float sfxVolume = 1f;
    }

    [Serializable]
    public sealed class CollectionStageRecord
    {
        public int mapId;
        public bool discovered;
        public bool cleared;

        // Version 1 compatibility. Remove after old collection saves have migrated.
        public string stageId;
        public bool played;
        public bool correct;
        public bool unscored;

        public CollectionStageRecord(string id)
        {
            stageId = id;
        }

        public CollectionStageRecord(MapId id, string legacyStageId)
        {
            mapId = (int)id;
            stageId = legacyStageId;
        }

        public void Normalize(MapId id)
        {
            mapId = (int)id;
            discovered |= played || correct || cleared;
            cleared |= correct;
            played = discovered;
            correct = cleared;
        }
    }

    [Serializable]
    public sealed class CollectionData
    {
        public int version = 2;
        public List<CollectionStageRecord> stages = new();

        public CollectionStageRecord GetOrCreate(string stageId)
        {
            var record = stages.Find(entry => entry.stageId == stageId);
            if (record != null)
                return record;

            record = new CollectionStageRecord(stageId);
            stages.Add(record);
            return record;
        }

        public CollectionStageRecord GetOrCreate(MapId mapId, string legacyStageId = null)
        {
            stages ??= new List<CollectionStageRecord>();
            stages.RemoveAll(entry => entry == null);
            var record = stages.Find(entry => entry.mapId == (int)mapId);
            if (record == null && !string.IsNullOrEmpty(legacyStageId))
                record = stages.Find(entry => entry.mapId == 0 && entry.stageId == legacyStageId);
            if (record == null)
            {
                record = new CollectionStageRecord(mapId, legacyStageId);
                stages.Add(record);
            }

            record.Normalize(mapId);
            version = 2;
            return record;
        }
    }
}
