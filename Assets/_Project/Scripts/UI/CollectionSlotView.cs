using IllusionGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    internal static class CollectionRowLayout
    {
        public const float RowHeight = 50f;
        public const float StageLeftPadding = 24f;
        public const float ClearColumnWidth = 200f;

        public static void Apply(RectTransform stageColumn, RectTransform clearColumn)
        {
            stageColumn.anchorMin = Vector2.zero;
            stageColumn.anchorMax = Vector2.one;
            stageColumn.offsetMin = new Vector2(StageLeftPadding, 0f);
            stageColumn.offsetMax = new Vector2(-ClearColumnWidth, 0f);

            clearColumn.anchorMin = new Vector2(1f, 0f);
            clearColumn.anchorMax = Vector2.one;
            clearColumn.offsetMin = new Vector2(-ClearColumnWidth, 0f);
            clearColumn.offsetMax = Vector2.zero;
        }

        public static TMP_Text CreateText(string name, Transform parent, string value, TMP_FontAsset font, float fontSize, TextAlignmentOptions alignment)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            var text = gameObject.GetComponent<TMP_Text>();
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }
    }

    public sealed class CollectionSlotView : MonoBehaviour
    {
        [SerializeField] private Image emptyBackground;
        [SerializeField] private Image thumbnail;
        [SerializeField] private GameObject correctMark;
        [SerializeField] private TMP_Text stageLabel;

        public void Bind(CollectionCatalog.StageDefinition definition, CollectionStageRecord record)
        {
            stageLabel.text = record.discovered ? definition.displayName : "???";
            stageLabel.alignment = TextAlignmentOptions.MidlineLeft;
            stageLabel.enableWordWrapping = false;
            stageLabel.overflowMode = TextOverflowModes.Ellipsis;
            thumbnail.enabled = false;
            emptyBackground.enabled = true;
            correctMark.SetActive(false);

            var label = CollectionRowLayout.CreateText("ClearStatus", transform,
                !record.discovered ? "-" : record.cleared ? "O" : "X",
                stageLabel.font, stageLabel.fontSize, TextAlignmentOptions.Center);
            CollectionRowLayout.Apply(stageLabel.rectTransform, label.rectTransform);
            label.color = record.cleared ? new Color(.35f, 1f, .55f) : record.discovered ? new Color(1f, .45f, .4f) : Color.white;
        }
    }
}
