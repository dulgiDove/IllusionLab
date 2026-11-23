using IllusionGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    public sealed class CollectionSlotView : MonoBehaviour
    {
        [SerializeField] private Image emptyBackground;
        [SerializeField] private Image thumbnail;
        [SerializeField] private GameObject correctMark;
        [SerializeField] private TMP_Text stageLabel;

        public void Bind(CollectionCatalog.StageDefinition definition, CollectionStageRecord record)
        {
            stageLabel.text = definition.displayName;
            thumbnail.sprite = definition.thumbnail;
            thumbnail.enabled = record.played;
            emptyBackground.enabled = !record.played;
            correctMark.SetActive(record.played && record.correct);
            if (record.played && definition.unscored)
                stageLabel.text += "  ·  PLAYED";
        }
    }
}
