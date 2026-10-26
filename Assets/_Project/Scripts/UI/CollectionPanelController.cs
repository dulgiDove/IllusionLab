using IllusionGame.Core;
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

            var collection = LocalSaveService.LoadCollection();
            foreach (var definition in catalog.stages)
            {
                var record = collection.GetOrCreate(definition.stageId);
                Instantiate(slotPrefab, gridRoot).GetComponent<CollectionSlotView>().Bind(definition, record);
            }
            LocalSaveService.SaveCollection(collection);
        }
    }
}
