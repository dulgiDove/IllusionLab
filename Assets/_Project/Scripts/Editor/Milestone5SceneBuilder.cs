#if UNITY_EDITOR
using IllusionGame.Map;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class Milestone5SceneBuilder
    {
        private const string Root = "Assets/_Project";

        [MenuItem("Tools/Illusion Game/Build Milestone 5")]
        public static void Build()
        {
            foreach (var id in new[] { MapId.EbbinghausStub, MapId.JastrowStub, MapId.MullerLyerStub }) Configure(id);
            AssetDatabase.SaveAssets();
            Debug.Log("[M5] Configured final-stage EndGame portal path and sequence-aware module references.");
        }

        private static void Configure(MapId id)
        {
            var path = $"{Root}/Prefabs/Maps/{id}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var module = root.GetComponent<MapModule>();
                var moduleSo = new SerializedObject(module);
                var nextDoor = root.transform.Find("Stage Area/Exit Corridor/NextStage Door") ?? Find(root.transform, "NextStage Door");
                if (nextDoor != null) nextDoor.gameObject.SetActive(true);
                moduleSo.FindProperty("nextStagePath").objectReferenceValue = nextDoor == null ? null : nextDoor.gameObject;
                var old = root.transform.Find("Stage Area/EndGame Path");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                if (id == MapId.MullerLyerStub)
                {
                    var stage = root.transform.Find("Stage Area");
                    var pathRoot = new GameObject("EndGame Path").transform; pathRoot.SetParent(stage, false);
                    var z = module.ForceMovePoint.localPosition.z + 2f;
                    Cube("Portal Floor", pathRoot, new Vector3(2f, -.45f, z), new Vector3(3.6f,.2f,7f), new Color(.05f,.18f,.22f));
                    Cube("Portal Frame Left", pathRoot, new Vector3(.4f,1.8f,z+2.4f), new Vector3(.35f,4.5f,.5f), new Color(.1f,.8f,.9f));
                    Cube("Portal Frame Right", pathRoot, new Vector3(3.6f,1.8f,z+2.4f), new Vector3(.35f,4.5f,.5f), new Color(.1f,.8f,.9f));
                    Cube("Portal Frame Top", pathRoot, new Vector3(2f,3.9f,z+2.4f), new Vector3(3.55f,.35f,.5f), new Color(.1f,.8f,.9f));
                    var visual = Cube("EXIT PORTAL", pathRoot, new Vector3(2f,1.8f,z+2.4f), new Vector3(2.9f,3.8f,.18f), new Color(.1f,.85f,1f,.55f));
                    visual.GetComponent<Collider>().enabled = false;
                    var trigger = new GameObject("EndGame Trigger", typeof(BoxCollider), typeof(EndGamePortalTrigger)); trigger.transform.SetParent(pathRoot,false); trigger.transform.localPosition = new Vector3(2f,1.5f,z+2.8f);
                    var collider = trigger.GetComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(3.2f,3.5f,1.5f);
                    var triggerSo = new SerializedObject(trigger.GetComponent<EndGamePortalTrigger>()); triggerSo.FindProperty("portalVisual").objectReferenceValue = visual; triggerSo.ApplyModifiedPropertiesWithoutUndo();
                    var button = Cube("EndGame Button", pathRoot, new Vector3(-1f,.65f,z), new Vector3(.7f,1.3f,.7f), new Color(.1f,.75f,.85f));
                    var interactable = button.AddComponent<EndGameInteractable>();
                    moduleSo.FindProperty("endGamePath").objectReferenceValue = pathRoot.gameObject;
                    moduleSo.FindProperty("endGameButton").objectReferenceValue = interactable;
                    moduleSo.FindProperty("endGameTrigger").objectReferenceValue = trigger.GetComponent<EndGamePortalTrigger>();
                }
                else
                {
                    moduleSo.FindProperty("endGamePath").objectReferenceValue = null;
                    moduleSo.FindProperty("endGameButton").objectReferenceValue = null;
                    moduleSo.FindProperty("endGameTrigger").objectReferenceValue = null;
                }
                moduleSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true)) if (child.name == name) return child;
            return null;
        }
        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=scale;
            var materialPath=$"{Root}/Materials/M5_{name.Replace(" ",string.Empty)}.mat"; var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);} material.color=color; EditorUtility.SetDirty(material); go.GetComponent<Renderer>().sharedMaterial=material; return go;
        }
    }
}
#endif
