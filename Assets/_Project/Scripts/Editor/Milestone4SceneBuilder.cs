#if UNITY_EDITOR
using IllusionGame.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class Milestone4SceneBuilder
    {
        private const string Root = "Assets/_Project";

        [MenuItem("Tools/Illusion Game/Build Milestone 4")]
        public static void Build()
        {
            ConfigurePrefab(MapId.EbbinghausStub, "ebbinghaus", "Ebbinghaus", "Compare the two center circles. Which is actually larger?", "Left is larger", "They are equal", "Right is larger", "The surrounding circles change perceived scale; the two center circles are identical.");
            ConfigurePrefab(MapId.JastrowStub, "jastrow", "Jastrow", "Compare the two curved shapes. Which is actually larger?", "Top is larger", "They are equal", "Bottom is larger", "Offset edges make identical shapes appear different; alignment reveals the match.");
            ConfigurePrefab(MapId.MullerLyerStub, "muller-lyer", "Müller-Lyer", "Compare the two main lines. Which is actually longer?", "Top is longer", "They are equal", "Bottom is longer", "Arrow-end context changes perceived length; the two main lines are identical.");
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Lobby.unity");
            var state = GameObject.Find("LobbyNetworkState");
            if (state.GetComponent<StageQuestionNetworkState>() == null) state.AddComponent<StageQuestionNetworkState>();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[M4] Configured stage question data, illusion/reveal objects, and StageQuestionNetworkState.");
        }

        private static void ConfigurePrefab(MapId id, string stageId, string stageName, string question, string first, string equal, string second, string explanation)
        {
            var path = $"{Root}/Prefabs/Maps/{id}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var module = root.GetComponent<MapModule>();
                var stage = root.transform.Find("Stage Area");
                var old = stage.Find("Illusion Display"); if (old != null) Object.DestroyImmediate(old.gameObject);
                var display = new GameObject("Illusion Display").transform; display.SetParent(stage, false);
                var centerZ = module.ForceMovePoint.localPosition.z + 8f;
                display.localPosition = new Vector3(0, 1.6f, centerZ);
                var reveal = display.gameObject.AddComponent<StageRevealView>();
                GameObject[] context;
                Transform movable = null, pose = null;
                if (id == MapId.EbbinghausStub) context = BuildEbbinghaus(display);
                else if (id == MapId.JastrowStub) context = BuildJastrow(display, out movable, out pose);
                else context = BuildMullerLyer(display);
                var so = new SerializedObject(reveal); SetArray(so.FindProperty("contextObjects"), context); so.FindProperty("movableObject").objectReferenceValue = movable; so.FindProperty("revealPose").objectReferenceValue = pose; so.ApplyModifiedPropertiesWithoutUndo();
                var moduleSo = new SerializedObject(module); var data = moduleSo.FindProperty("questionData");
                data.FindPropertyRelative("stageId").stringValue = stageId; data.FindPropertyRelative("stageName").stringValue = stageName; data.FindPropertyRelative("question").stringValue = question;
                data.FindPropertyRelative("firstLabel").stringValue = first; data.FindPropertyRelative("equalLabel").stringValue = equal; data.FindPropertyRelative("secondLabel").stringValue = second;
                data.FindPropertyRelative("correctAnswer").enumValueIndex = (int)AnswerType.Equal; data.FindPropertyRelative("questionTimeLimit").floatValue = 20f; data.FindPropertyRelative("explanation").stringValue = explanation;
                moduleSo.FindProperty("revealView").objectReferenceValue = reveal; moduleSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static GameObject[] BuildEbbinghaus(Transform root)
        {
            var context = new GameObject[12];
            Sphere("Center Left", root, new Vector3(-2, 0, 0), .8f, Color.white); Sphere("Center Right", root, new Vector3(2, 0, 0), .8f, Color.white);
            for (var i = 0; i < 6; i++) { var angle = i * Mathf.PI / 3; context[i] = Sphere("Large Context", root, new Vector3(-2 + Mathf.Cos(angle) * 2, Mathf.Sin(angle) * 2, 0), 1.1f, new Color(.2f,.65f,.9f)); context[i+6] = Sphere("Small Context", root, new Vector3(2 + Mathf.Cos(angle) * 1.3f, Mathf.Sin(angle) * 1.3f, 0), .38f, new Color(.9f,.5f,.2f)); }
            return context;
        }

        private static GameObject[] BuildJastrow(Transform root, out Transform movable, out Transform pose)
        {
            var top = Bar("Top Shape", root, new Vector3(-.7f, .7f, 0), new Vector3(4.5f, .75f, .3f), new Color(.65f,.35f,.8f)); top.transform.localRotation = Quaternion.Euler(0,0,8);
            var bottom = Bar("Bottom Shape", root, new Vector3(.7f, -.7f, 0), new Vector3(4.5f, .75f, .3f), new Color(.25f,.7f,.85f)); bottom.transform.localRotation = Quaternion.Euler(0,0,8);
            movable = bottom.transform; pose = new GameObject("Reveal Alignment Pose").transform; pose.SetParent(root,false); pose.localPosition = top.transform.localPosition + new Vector3(0,-1.05f,0); pose.localRotation = top.transform.localRotation;
            return System.Array.Empty<GameObject>();
        }

        private static GameObject[] BuildMullerLyer(Transform root)
        {
            Bar("Top Main Line", root, new Vector3(0,.7f,0), new Vector3(4.5f,.12f,.12f), Color.white); Bar("Bottom Main Line", root, new Vector3(0,-.7f,0), new Vector3(4.5f,.12f,.12f), Color.white);
            var context = new GameObject[8]; var index = 0;
            foreach (var y in new[]{.7f,-.7f}) foreach (var x in new[]{-2.25f,2.25f}) foreach (var sign in new[]{-1,1}) { var wing=Bar("Arrow Context",root,new Vector3(x,y+sign*.32f,0),new Vector3(.8f,.1f,.1f),new Color(.9f,.55f,.2f)); wing.transform.localRotation=Quaternion.Euler(0,0,(x<0?1:-1)*sign*40); context[index++]=wing; }
            return context;
        }

        private static GameObject Sphere(string name, Transform parent, Vector3 pos, float scale, Color color) { var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=Vector3.one*scale; go.GetComponent<Renderer>().sharedMaterial=Material(name,color); return go; }
        private static GameObject Bar(string name, Transform parent, Vector3 pos, Vector3 scale, Color color) { var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=Material(name,color); return go; }
        private static Material Material(string name, Color color) { var safe=name.Replace(" ",""); var path=$"{Root}/Materials/M4_{safe}.mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);} m.color=color; EditorUtility.SetDirty(m); return m; }
        private static void SetArray(SerializedProperty property, GameObject[] values) { property.arraySize=values.Length; for(var i=0;i<values.Length;i++) property.GetArrayElementAtIndex(i).objectReferenceValue=values[i]; }
    }
}
#endif
