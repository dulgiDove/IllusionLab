#if UNITY_EDITOR
using System.Linq;
using IllusionGame.Networking;
using IllusionGame.Player;
using IllusionGame.UI;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class Milestone2SceneBuilder
    {
        private const string Root = "Assets/_Project";
        private static TMP_FontAsset font;

        [MenuItem("Tools/Illusion Game/Build Milestone 2")]
        public static void Build()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/TMP/Resources/Fonts & Materials/Inter-Regular SDF.asset");
            var player = BuildNetworkPlayer();
            UpgradeMainMenu(player);
            BuildLobby();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Root + "/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene(Root + "/Scenes/Lobby.unity", true),
                new EditorBuildSettingsScene(Root + "/Scenes/LocalTest.unity", true)
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Root + "/Scenes/MainMenu.unity");
            Debug.Log("Milestone 2 lobby, NetworkPlayer prefab, NGO setup, and build settings created.");
        }

        private static GameObject BuildNetworkPlayer()
        {
            var root = new GameObject("NetworkPlayer");
            root.tag = "Player";
            root.AddComponent<NetworkObject>();
            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.radius = .35f; controller.center = new Vector3(0,.9f,0);
            var input = root.AddComponent<PlayerInput>();
            input.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            input.defaultActionMap = "Player"; input.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            input.enabled = false;
            var nt = root.AddComponent<OwnerNetworkTransform>();
            nt.SyncPositionX = nt.SyncPositionY = nt.SyncPositionZ = true;
            nt.SyncRotAngleX = false; nt.SyncRotAngleY = true; nt.SyncRotAngleZ = false;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false; nt.Interpolate = true;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false); pivot.localPosition = new Vector3(0,1.65f,0);
            var cameraGo = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera"; cameraGo.transform.SetParent(pivot, false);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/Characters/Y Bot.fbx");
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            modelInstance.name = "YBot_Model"; modelInstance.transform.SetParent(visual, false);

            var hud = UI("PlayerHUD", root.transform); var hudCanvas = hud.AddComponent<Canvas>(); hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hud.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; hud.AddComponent<GraphicRaycaster>();
            var cross = Text("Crosshair", hud.transform, "+", 28); Center((RectTransform)cross.transform, new Vector2(.5f,.5f), Vector2.zero, new Vector2(50,50));
            var prompt = Text("InteractionPrompt", hud.transform, "", 25); Stretch((RectTransform)prompt.transform,new Vector2(.25f,.08f),new Vector2(.75f,.15f));

            var movement = root.AddComponent<FirstPersonController>(); Set(movement,"cameraPivot",pivot); movement.enabled = false;
            var interactor = root.AddComponent<GameObjectInteractor>(); Set(interactor,"playerCamera",cameraGo.GetComponent<Camera>()); Set(interactor,"promptLabel",prompt.GetComponent<TMP_Text>()); interactor.enabled = false;
            var networkPlayer = root.AddComponent<NetworkLobbyPlayer>();
            Set(networkPlayer,"movement",movement); Set(networkPlayer,"interactor",interactor); Set(networkPlayer,"playerInput",input); Set(networkPlayer,"playerCamera",cameraGo.GetComponent<Camera>());
            Set(networkPlayer,"audioListener",cameraGo.GetComponent<AudioListener>()); Set(networkPlayer,"playerHud",hudCanvas); Set(networkPlayer,"visualRoot",visual);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Player/NetworkPlayer.prefab");
            Object.DestroyImmediate(root); return prefab;
        }

        private static void UpgradeMainMenu(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/MainMenu.unity");
            var old = GameObject.Find("NetworkSession"); if (old != null) Object.DestroyImmediate(old);
            var net = new GameObject("NetworkSession");
            var manager = net.AddComponent<NetworkManager>(); var transport = net.AddComponent<UnityTransport>(); var session = net.AddComponent<NetworkSessionManager>(); net.AddComponent<MultiplayerPlayModeBootstrap>();
            manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, PlayerPrefab = playerPrefab, EnableSceneManagement = true, ConnectionApproval = true };

            ApplyMainMenuRoomFlow(Object.FindFirstObjectByType<MainMenuController>(), session);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Tools/Illusion Game/Update Milestone 2 Main Menu Room Flow")]
        public static void UpdateMainMenuRoomFlow()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/TMP/Resources/Fonts & Materials/Inter-Regular SDF.asset");
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/MainMenu.unity");
            ApplyMainMenuRoomFlow(Object.FindFirstObjectByType<MainMenuController>(), Object.FindFirstObjectByType<NetworkSessionManager>());
            EditorSceneManager.SaveScene(scene);
        }

        private static void ApplyMainMenuRoomFlow(MainMenuController menu, NetworkSessionManager session)
        {
            var panel = Find("GameStartPanel");
            var oldStatus = panel.transform.Find("PlaceholderMessage");
            if (oldStatus != null) Object.DestroyImmediate(oldStatus.gameObject);
            foreach (var childName in new[] { "PlayerNameInput", "RoomCodeInput", "JoinRoomPanel" })
            {
                foreach (var existing in FindAll(childName)) Object.DestroyImmediate(existing);
            }
            var canvas = panel.transform.parent;
            var joinPanel = Panel("JoinRoomPanel", canvas, new Vector2(700,420), new Vector2(.5f,.5f));
            var heading = Text("Heading",joinPanel.transform,"JOIN ROOM",38);
            Stretch((RectTransform)heading.transform,new Vector2(0,.76f),new Vector2(1,.96f));
            var roomInput = MakeInput("RoomCodeInput",joinPanel.transform,"6-character room code",new Vector2(0,45));
            roomInput.characterLimit = NetworkSessionManager.RoomCodeLength;
            roomInput.contentType = TMP_InputField.ContentType.Alphanumeric;
            var enter = Button("EnterButton",joinPanel.transform,"ENTER",new Vector2(-105,-80),new Vector2(190,60));
            var back = Button("BackButton",joinPanel.transform,"BACK",new Vector2(105,-80),new Vector2(190,60));
            var status = Text("JoinStatusMessage",joinPanel.transform,"",22).GetComponent<TMP_Text>();
            Stretch(status.rectTransform,new Vector2(.08f,.08f),new Vector2(.92f,.22f));
            Set(menu,"joinRoomPanel",joinPanel); Set(menu,"roomCodeInput",roomInput); Set(menu,"placeholderMessage",status); Set(menu,"networkSession",session);
            UnityEventTools.AddPersistentListener(enter.GetComponent<Button>().onClick,menu.SubmitJoinRoom);
            UnityEventTools.AddPersistentListener(back.GetComponent<Button>().onClick,menu.CloseJoinRoom);
            joinPanel.SetActive(false);
        }

        private static void BuildLobby()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Directional Light",typeof(Light)); light.transform.rotation=Quaternion.Euler(50,-30,0); light.GetComponent<Light>().type=LightType.Directional;
            Primitive("Floor",new Vector3(0,-.25f,0),new Vector3(16,.5f,16),new Color(.16f,.18f,.22f));
            Primitive("Wall North",new Vector3(0,2,8),new Vector3(16,4,.4f),new Color(.12f,.15f,.2f));
            Primitive("Wall South",new Vector3(0,2,-8),new Vector3(16,4,.4f),new Color(.12f,.15f,.2f));
            Primitive("Wall East",new Vector3(8,2,0),new Vector3(.4f,4,16),new Color(.12f,.15f,.2f));
            Primitive("Wall West",new Vector3(-8,2,0),new Vector3(.4f,4,16),new Color(.12f,.15f,.2f));
            var door=Primitive("Start Door",new Vector3(0,1.5f,7.7f),new Vector3(3,3,.25f),new Color(.08f,.12f,.16f));
            var stateGo=new GameObject("LobbyNetworkState",typeof(NetworkObject)); var state=stateGo.AddComponent<LobbyNetworkState>();
            var start=Primitive("Host Start Button",new Vector3(2.4f,1.2f,7.35f),new Vector3(.7f,.7f,.3f),new Color(.15f,.75f,.25f));
            var startInt=start.AddComponent<StartGameInteractable>(); Set(startInt,"lobbyState",state);
            var mirror=Primitive("Mirror",new Vector3(-7.7f,1.6f,0),new Vector3(.2f,2.8f,3.5f),new Color(.25f,.65f,.8f)); mirror.AddComponent<MirrorInteractable>();

            var canvas=UI("LobbyCanvas"); canvas.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay; var scaler=canvas.AddComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); canvas.AddComponent<GraphicRaycaster>();
            var room=Text("RoomCode",canvas.transform,"ROOM CODE :",32); Stretch((RectTransform)room.transform,new Vector2(.25f,.91f),new Vector2(.75f,.98f));
            var stateText=Text("GameState",canvas.transform,"WAITING FOR PLAYERS",25); Stretch((RectTransform)stateText.transform,new Vector2(.3f,.84f),new Vector2(.7f,.9f));
            var listPanel=Panel("PlayerListPanel",canvas.transform,new Vector2(390,520),new Vector2(.86f,.62f));
            var count=Text("PlayerCount",listPanel.transform,"Players 0 / 4",30); Stretch((RectTransform)count.transform,new Vector2(.05f,.82f),new Vector2(.95f,.96f));
            var list=Text("PlayerList",listPanel.transform,"",27); Stretch((RectTransform)list.transform,new Vector2(.08f,.18f),new Vector2(.92f,.8f)); list.GetComponent<TMP_Text>().alignment=TextAlignmentOptions.TopLeft;
            var namePanel=Panel("NamePanel",canvas.transform,new Vector2(620,300),new Vector2(.5f,.5f)); Text("Heading",namePanel.transform,"PLAYER NAME",32);
            var nameInput=MakeInput("NameInput",namePanel.transform,"New name",new Vector2(0,5));
            var apply=Button("ApplyName",namePanel.transform,"APPLY",new Vector2(-100,-100),new Vector2(180,55)); var cancel=Button("CancelName",namePanel.transform,"CANCEL",new Vector2(110,-100),new Vector2(180,55));
            var disconnect=Panel("HostDisconnectedPanel",canvas.transform,new Vector2(700,300),new Vector2(.5f,.5f)); var disconnectText=Text("Message",disconnect.transform,"Host connection ended.",30); Stretch((RectTransform)disconnectText.transform,new Vector2(.08f,.52f),new Vector2(.92f,.9f)); var main=Button("MainMenu",disconnect.transform,"MAIN MENU",new Vector2(0,-80),new Vector2(280,60));
            var ui=canvas.AddComponent<LobbyUIController>(); Set(ui,"roomCodeLabel",room.GetComponent<TMP_Text>()); Set(ui,"playerCountLabel",count.GetComponent<TMP_Text>()); Set(ui,"playerListLabel",list.GetComponent<TMP_Text>()); Set(ui,"gameStateLabel",stateText.GetComponent<TMP_Text>()); Set(ui,"playerListPanel",listPanel); Set(ui,"namePanel",namePanel); Set(ui,"nameInput",nameInput); Set(ui,"hostDisconnectedPanel",disconnect); Set(ui,"lobbyState",state);
            UnityEventTools.AddPersistentListener(apply.GetComponent<Button>().onClick,ui.SubmitName); UnityEventTools.AddPersistentListener(cancel.GetComponent<Button>().onClick,ui.CloseNamePanel); UnityEventTools.AddPersistentListener(main.GetComponent<Button>().onClick,ui.ReturnToMainMenu);
            namePanel.SetActive(false); disconnect.SetActive(false);
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene,Root+"/Scenes/Lobby.unity");
        }

        private static GameObject Primitive(string name,Vector3 pos,Vector3 scale,Color color){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};return go;}
        private static GameObject UI(string name,Transform parent=null){var go=new GameObject(name,typeof(RectTransform));if(parent)go.transform.SetParent(parent,false);return go;}
        private static GameObject Text(string name,Transform parent,string value,float size){var go=UI(name,parent);var t=go.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=Color.white;t.alignment=TextAlignmentOptions.Center;return go;}
        private static GameObject Panel(string name,Transform parent,Vector2 size,Vector2 anchor){var go=UI(name,parent);Center((RectTransform)go.transform,anchor,Vector2.zero,size);go.AddComponent<Image>().color=new Color(.03f,.05f,.08f,.94f);return go;}
        private static GameObject Button(string name,Transform parent,string label,Vector2 pos,Vector2 size){var go=UI(name,parent);Center((RectTransform)go.transform,new Vector2(.5f,.5f),pos,size);go.AddComponent<Image>().color=new Color(.12f,.25f,.4f);go.AddComponent<Button>();var text=Text("Label",go.transform,label,24);Stretch((RectTransform)text.transform,Vector2.zero,Vector2.one);return go;}
        private static TMP_InputField MakeInput(string name,Transform parent,string placeholder,Vector2 pos){var go=UI(name,parent);Center((RectTransform)go.transform,new Vector2(.5f,.5f),pos,new Vector2(420,62));go.AddComponent<Image>().color=new Color(.12f,.16f,.22f);var area=UI("Text Area",go.transform);Stretch((RectTransform)area.transform,new Vector2(.04f,.08f),new Vector2(.96f,.92f));area.AddComponent<RectMask2D>();var p=Text("Placeholder",area.transform,placeholder,23).GetComponent<TextMeshProUGUI>();p.color=new Color(1,1,1,.45f);Stretch(p.rectTransform,Vector2.zero,Vector2.one);var text=Text("Text",area.transform,"",23).GetComponent<TextMeshProUGUI>();text.alignment=TextAlignmentOptions.MidlineLeft;Stretch(text.rectTransform,Vector2.zero,Vector2.one);var input=go.AddComponent<TMP_InputField>();input.textViewport=(RectTransform)area.transform;input.textComponent=text;input.placeholder=p;return input;}
        private static GameObject Find(string name){foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>())if(go.scene.IsValid()&&go.name==name)return go;return null;}
        private static GameObject[] FindAll(string name){return Resources.FindObjectsOfTypeAll<GameObject>().Where(go=>go.scene.IsValid()&&go.name==name).ToArray();}
        private static void Center(RectTransform r,Vector2 anchor,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=anchor;r.anchoredPosition=pos;r.sizeDelta=size;}
        private static void Stretch(RectTransform r,Vector2 min,Vector2 max){r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;}
        private static void Set(Object target,string property,Object value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif
