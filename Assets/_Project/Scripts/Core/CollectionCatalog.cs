using System;
using System.Collections.Generic;
using IllusionGame.Map;
using UnityEngine;

namespace IllusionGame.Core
{
    [CreateAssetMenu(menuName = "Illusion Game/Collection Catalog", fileName = "CollectionCatalog")]
    public sealed class CollectionCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class StageDefinition
        {
            public MapId mapId;
            public string stageId;
            public string displayName;
            public Sprite thumbnail;
            public bool unscored;
        }

        public List<StageDefinition> stages = new();
    }
}
