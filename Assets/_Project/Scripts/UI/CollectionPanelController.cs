using IllusionGame.Core;
using TMPro;
using UnityEngine;

namespace IllusionGame.UI
{
    public sealed class CollectionPanelController : MonoBehaviour
    {
        [SerializeField] private CollectionCatalog catalog;
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private Transform gridRoot;

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (catalog == null || slotPrefab == null || gridRoot == null)
                return;

            for (var i = gridRoot.childCount - 1; i >= 0; i--)
                Destroy(gridRoot.GetChild(i).gameObject);

            CreateHeader();

            var collection = LocalSaveService.LoadCollection();
            foreach (var definition in catalog.stages)
            {
                var record = collection.GetOrCreate(definition.mapId, definition.stageId);
                Instantiate(slotPrefab, gridRoot).GetComponent<CollectionSlotView>().Bind(definition, record);
            }
            LocalSaveService.SaveCollection(collection);
        }

        private void CreateHeader()
        {
            var header = new GameObject("CollectionHeader", typeof(RectTransform));
            header.transform.SetParent(gridRoot, false);

            var font = TMP_Settings.defaultFontAsset;
            var stageHeader = CollectionRowLayout.CreateText("StageHeader", header.transform,
                "스테이지", font, 24f, TextAlignmentOptions.MidlineLeft);
            var clearHeader = CollectionRowLayout.CreateText("ClearHeader", header.transform,
                "클리어", font, 24f, TextAlignmentOptions.Center);
            CollectionRowLayout.Apply(stageHeader.rectTransform, clearHeader.rectTransform);
        }
    }
}
