using System;
using System.Collections.Generic;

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
        public string stageId;
        public bool played;
        public bool correct;
        public bool unscored;

        public CollectionStageRecord(string id)
        {
            stageId = id;
        }
    }

    [Serializable]
    public sealed class CollectionData
    {
        public int version = 1;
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
    }
}
