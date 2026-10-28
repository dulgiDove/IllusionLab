#if UNITY_EDITOR
using IllusionGame.Map;
using IllusionGame.Networking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class Milestone3SceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string MapFolder = Root + "/Prefabs/Maps";
        private const string MaterialFolder = Root + "/Materials";

        [MenuItem("Tools/Illusion Game/Build Milestone 3")]
        public static void Build()
        {
            EnsureFolder(MapFolder);
            var floor = Material("M3_Floor", new Color(.12f, .15f, .19f));
            var wall = Material("M3_Wall", new Color(.18f, .23f, .31f));
            var accent1 = Material("M3_Ebbinghaus", new Color(.18f, .55f, .78f));
            var accent2 = Material("M3_Jastrow", new Color(.66f, .35f, .75f));
            var accent3 = Material("M3_MullerLyer", new Color(.82f, .55f, .2f));
            var dark = Material("M3_Door", new Color(.04f, .07f, .1f));
            var indicator = Material("M3_Indicator", Color.red);

            var registry = ScriptableObject.CreateInstance<MapRegistry>();
            var prefabs = new[]
            {
                BuildModule(MapId.EbbinghausStub, 40f, accent1, floor, wall, dark, indicator),
                BuildModule(MapId.JastrowStub, 44f, accent2, floor, wall, dark, indicator),
                BuildModule(MapId.MullerLyerStub, 36f, accent3, floor, wall, dark, indicator)
            };
            var registryPath = Root + "/Data/MapRegistry.asset";
            AssetDatabase.DeleteAsset(registryPath);
            AssetDatabase.CreateAsset(registry, registryPath);
            var registrySo = new SerializedObject(registry);
            var entries = registrySo.FindProperty("entries");
            entries.arraySize = prefabs.Length;
            for (var i = 0; i < prefabs.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("mapId").enumValueIndex = i + 1;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefabs[i];
            }
            registrySo.ApplyModifiedPropertiesWithoutUndo();
            ConfigureLobby(registry);
            AssetDatabase.SaveAssets();
            Debug.Log("[M3] Built three modular stub map prefabs, MapRegistry, and Lobby transition setup.");
        }

        private static GameObject BuildModule(MapId id, float moduleLength, Material accent, Material floor, Material wall, Material doorMaterial, Material indicatorMaterial)
        {
            var root = new GameObject(id.ToString());
            const float entranceLength = 8f;
            const float exitLength = 8f;
            var stageLength = moduleLength - entranceLength - exitLength;
            var stageCenter = entranceLength + stageLength * .5f;
            var exitStart = entranceLength + stageLength;

            var enter = Marker("EnterPoint", root.transform, Vector3.zero);
            var corridor = new GameObject("Entrance Corridor").transform; corridor.SetParent(root.transform, false);
            Cube("Corridor Floor", corridor, new Vector3(0, -.25f, entranceLength * .5f), new Vector3(6, .5f, entranceLength), floor);
            Cube("Corridor Left", corridor, new Vector3(-3, 1.5f, entranceLength * .5f), new Vector3(.3f, 3.5f, entranceLength), wall);
            Cube("Corridor Right", corridor, new Vector3(3, 1.5f, entranceLength * .5f), new Vector3(.3f, 3.5f, entranceLength), wall);

            var line = Cube("StageEntryLine", root.transform, new Vector3(0, .05f, 7f), new Vector3(5.6f, .1f, .2f), accent);
            var lineCollider = line.GetComponent<BoxCollider>(); lineCollider.isTrigger = true;
            var rigidbody = line.AddComponent<Rigidbody>(); rigidbody.isKinematic = true; rigidbody.useGravity = false;
            line.AddComponent<StageEntryLine>();
            var force = Marker("ForceMovePoint", root.transform, new Vector3(0, .1f, 9f));

            var stage = new GameObject("Stage Area").transform; stage.SetParent(root.transform, false);
            Cube("Stage Floor", stage, new Vector3(0, -.25f, stageCenter), new Vector3(12, .5f, stageLength), floor);
            Cube("Stage Left Wall", stage, new Vector3(-6, 1.5f, stageCenter), new Vector3(.35f, 3.5f, stageLength), wall);
            Cube("Stage Right Wall", stage, new Vector3(6, 1.5f, stageCenter), new Vector3(.35f, 3.5f, stageLength), wall);
            Cube("Entrance Shoulder Left", stage, new Vector3(-4.5f, 1.5f, entranceLength), new Vector3(3, 3.5f, .3f), wall);
            Cube("Entrance Shoulder Right", stage, new Vector3(4.5f, 1.5f, entranceLength), new Vector3(3, 3.5f, .3f), wall);
            Cube("Exit Shoulder Left", stage, new Vector3(-4.5f, 1.5f, exitStart), new Vector3(3, 3.5f, .3f), wall);
            Cube("Exit Shoulder Right", stage, new Vector3(4.5f, 1.5f, exitStart), new Vector3(3, 3.5f, .3f), wall);
            Cube("Stage Accent", stage, new Vector3(0, .02f, stageCenter), new Vector3(5, .04f, Mathf.Min(10f, stageLength - 2f)), accent);

            var exitCorridor = new GameObject("Exit Corridor").transform; exitCorridor.SetParent(root.transform, false);
            Cube("Exit Floor", exitCorridor, new Vector3(0, -.25f, exitStart + exitLength * .5f), new Vector3(6, .5f, exitLength), floor);
            Cube("Exit Left", exitCorridor, new Vector3(-3, 1.5f, exitStart + exitLength * .5f), new Vector3(.3f, 3.5f, exitLength), wall);
            Cube("Exit Right", exitCorridor, new Vector3(3, 1.5f, exitStart + exitLength * .5f), new Vector3(.3f, 3.5f, exitLength), wall);
            var exit = Marker("ExitPoint", root.transform, new Vector3(0, 0, moduleLength));

            var doorRoot = new GameObject("NextStage Door").transform; doorRoot.SetParent(root.transform, false); doorRoot.localPosition = new Vector3(0, 0, moduleLength);
            Cube("Door Frame Left", doorRoot, new Vector3(-2, 1.6f, -.15f), new Vector3(1, 3.2f, .3f), wall);
            Cube("Door Frame Right", doorRoot, new Vector3(2, 1.6f, -.15f), new Vector3(1, 3.2f, .3f), wall);
            var panel = Cube("Door Panel", doorRoot, new Vector3(0, 1.5f, -.1f), new Vector3(3, 3, .2f), doorMaterial).transform;
            var lamp = Cube("Loading Indicator", doorRoot, new Vector3(2.65f, 2.1f, -.2f), new Vector3(.35f, .35f, .25f), indicatorMaterial);
            var door = doorRoot.gameObject.AddComponent<NetworkDoorView>();
            Set(door, "doorPanel", panel); Set(door, "indicatorRenderer", lamp.GetComponent<Renderer>());
            var button = Cube("NextStage Button", doorRoot, new Vector3(2.65f, 1.25f, -.35f), new Vector3(.55f, .55f, .25f), accent);
            var next = button.AddComponent<NextStageInteractable>();

            var module = root.AddComponent<MapModule>();
            Set(module, "mapId", id); Set(module, "enterPoint", enter); Set(module, "entranceCorridor", corridor);
            Set(module, "stageEntryLine", line.transform); Set(module, "forceMovePoint", force); Set(module, "stageArea", stage);
            Set(module, "exitPoint", exit); Set(module, "nextStageDoor", door); Set(module, "nextStageButton", next);

            var path = $"{MapFolder}/{id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ConfigureLobby(MapRegistry registry)
        {
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Lobby.unity");
            var stateObject = GameObject.Find("LobbyNetworkState");
            var lobbyState = stateObject.GetComponent<LobbyNetworkState>();
            var transition = stateObject.GetComponent<MapTransitionNetworkState>() ?? stateObject.AddComponent<MapTransitionNetworkState>();
            Set(lobbyState, "mapTransition", transition);
            Set(transition, "registry", registry);

            var oldWall = GameObject.Find("Wall North");
            if (oldWall != null) Object.DestroyImmediate(oldWall);
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M3_Wall.mat");
            Cube("Wall North Left", null, new Vector3(-4.75f, 2, 8), new Vector3(6.5f, 4, .4f), wallMat);
            Cube("Wall North Right", null, new Vector3(4.75f, 2, 8), new Vector3(6.5f, 4, .4f), wallMat);
            Cube("Wall North Header", null, new Vector3(0, 3.65f, 8), new Vector3(3, .7f, .4f), wallMat);

            var doorObject = GameObject.Find("Start Door");
            var doorView = doorObject.GetComponent<NetworkDoorView>() ?? doorObject.AddComponent<NetworkDoorView>();
            var indicator = GameObject.Find("Lobby Door Indicator") ?? Cube("Lobby Door Indicator", null, new Vector3(2.25f, 2.1f, 7.4f), new Vector3(.35f, .35f, .25f), AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M3_Indicator.mat"));
            Set(doorView, "doorPanel", doorObject.transform); Set(doorView, "indicatorRenderer", indicator.GetComponent<Renderer>());
            var doorSo = new SerializedObject(doorView);
            doorSo.FindProperty("closedLocalPosition").vector3Value = doorObject.transform.localPosition;
            doorSo.FindProperty("openLocalPosition").vector3Value = doorObject.transform.localPosition + Vector3.up * 3.4f;
            doorSo.ApplyModifiedPropertiesWithoutUndo();
            Set(transition, "lobbyDoor", doorView);
            var connection = GameObject.Find("Lobby Map Connection") ?? new GameObject("Lobby Map Connection");
            connection.transform.SetPositionAndRotation(new Vector3(0, 0, 8f), Quaternion.identity);
            Set(transition, "lobbyConnectionPoint", connection.transform);
            EditorSceneManager.SaveScene(scene);
        }

        private static Transform Marker(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPosition; return go.transform;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }

        private static Material Material(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.color = color; EditorUtility.SetDirty(material); return material;
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/'); var current = parts[0];
            for (var i = 1; i < parts.Length; i++) { var next = current + "/" + parts[i]; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]); current = next; }
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(property);
            if (p == null) throw new System.Exception($"Missing {property} on {target}"); p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, MapId value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(property);
            if (p == null) throw new System.Exception($"Missing {property} on {target}"); p.enumValueIndex = (int)value; so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
