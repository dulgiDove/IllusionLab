#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using IllusionGame.Core;
using IllusionGame.Player;
using IllusionGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class Milestone1SceneBuilder
    {
        private const string Root = "Assets/_Project";
        private static TMP_FontAsset uiFont;

        [MenuItem("Tools/Illusion Game/Build Milestone 1")]
        public static void Build()
        {
            EnsureFolders();
            uiFont = BuildUIFont();
            var catalog = BuildCatalog();
            var slotPrefab = BuildCollectionSlotPrefab();
            var playerPrefab = BuildPlayerPrefab();
            var interactablePrefab = BuildInteractablePrefab();
            var mixer = BuildAudioMixer();
            BuildMainMenu(catalog, slotPrefab, mixer);
            BuildLocalTest(playerPrefab, interactablePrefab);
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Root + "/Scenes/MainMenu.unity");
            Debug.Log("Milestone 1 scenes, prefabs, data, AudioMixer, and Build Settings created through Unity MCP.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/Prefabs/UI");
            EnsureFolder(Root + "/Prefabs/Player");
            EnsureFolder(Root + "/Data");
            EnsureFolder(Root + "/Audio");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)?.Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static CollectionCatalog BuildCatalog()
        {
            const string path = Root + "/Data/CollectionCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CollectionCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CollectionCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var ids = new[] { "stage_01_ebbinghaus", "stage_02_jastrow", "stage_03_muller_lyer" };
            var names = new[] { "Stage 01 - Ebbinghaus", "Stage 02 - Jastrow", "Stage 03 - Muller-Lyer" };
            var colors = new[]
            {
                new Color(0.22f, 0.55f, 0.9f), new Color(0.75f, 0.38f, 0.82f),
                new Color(0.95f, 0.58f, 0.2f)
            };

            catalog.stages.Clear();
            for (var i = 0; i < ids.Length; i++)
            {
                var texturePath = $"{Root}/Data/Thumbnail_{i + 1}.asset";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null)
                {
                    texture = new Texture2D(8, 8);
                    texture.SetPixels(Enumerable.Repeat(colors[i], 64).ToArray());
                    texture.Apply();
                    AssetDatabase.CreateAsset(texture, texturePath);
                    var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
                    sprite.name = $"ThumbnailSprite_{i + 1}";
                    AssetDatabase.AddObjectToAsset(sprite, texture);
                }

                var thumbnail = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().FirstOrDefault();
                catalog.stages.Add(new CollectionCatalog.StageDefinition
                {
                    stageId = ids[i], displayName = names[i], thumbnail = thumbnail
                });
            }
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static TMP_FontAsset BuildUIFont()
        {
            const string targetResources = Root + "/TMP/Resources";
            const string targetFont = targetResources + "/Fonts & Materials/Inter-Regular SDF.asset";
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetFont);
            if (fontAsset == null)
            {
                var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                    .First(info => info.name == "com.unity.render-pipelines.core");
                var sourceResources = System.IO.Path.Combine(package.resolvedPath,
                    "Samples~", "Common", "TextMesh Pro", "Resources");
                CopyDirectory(sourceResources, targetResources);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetFont);
            }
            if (fontAsset == null)
                throw new InvalidOperationException("Could not import the bundled Inter TMP font asset.");
            var materialPath = targetResources + "/Fonts & Materials/Inter-Regular SDF UI.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("TextMeshPro/Distance Field"))
                {
                    name = "Inter-Regular SDF UI"
                };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = fontAsset.atlasTexture;
            if (material.HasProperty("_TextureWidth")) material.SetFloat("_TextureWidth", fontAsset.atlasTexture.width);
            if (material.HasProperty("_TextureHeight")) material.SetFloat("_TextureHeight", fontAsset.atlasTexture.height);
            if (material.HasProperty("_GradientScale")) material.SetFloat("_GradientScale", fontAsset.atlasPadding + 1f);
            fontAsset.material = material;
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        private static void CopyDirectory(string source, string destination)
        {
            System.IO.Directory.CreateDirectory(destination);
            foreach (var file in System.IO.Directory.GetFiles(source))
                System.IO.File.Copy(file, System.IO.Path.Combine(destination, System.IO.Path.GetFileName(file)), true);
            foreach (var directory in System.IO.Directory.GetDirectories(source))
                CopyDirectory(directory, System.IO.Path.Combine(destination, System.IO.Path.GetFileName(directory)));
        }

        private static GameObject BuildCollectionSlotPrefab()
        {
            var root = MakeUI("CollectionSlot");
            Rect(root).sizeDelta = new Vector2(420, 250);
            var empty = root.AddComponent<Image>();
            empty.color = new Color(0.08f, 0.1f, 0.14f);

            var thumbnailObject = MakeUI("Thumbnail", root.transform);
            var thumbnail = thumbnailObject.AddComponent<Image>();
            thumbnail.color = Color.white;
            Stretch(Rect(thumbnailObject), new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.96f));

            var label = MakeText("StageLabel", root.transform, "Stage", 24);
            Stretch(Rect(label), new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.2f));

            var check = MakeUI("CorrectMark", root.transform);
            SetCentered(Rect(check), new Vector2(0.9f, 0.15f), Vector2.zero, new Vector2(62, 62));
            check.AddComponent<Image>().color = new Color(0.1f, 0.8f, 0.25f);
            MakeText("CheckLabel", check.transform, "OK", 22);

            var view = root.AddComponent<CollectionSlotView>();
            SetObject(view, "emptyBackground", empty);
            SetObject(view, "thumbnail", thumbnail);
            SetObject(view, "correctMark", check);
            SetObject(view, "stageLabel", label.GetComponent<TMP_Text>());
            thumbnail.enabled = false;
            check.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/UI/CollectionSlot.prefab");
            Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/UI/CollectionSlot.prefab");
        }

        private static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("LocalPlayer");
            root.tag = "Player";
            var characterController = root.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.35f;
            characterController.center = new Vector3(0, 0.9f, 0);

            var input = root.AddComponent<PlayerInput>();
            input.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            input.defaultActionMap = "Player";
            input.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, 1.65f, 0);
            var cameraObject = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(pivot, false);

            var hud = MakeUI("PlayerHUD", root.transform);
            hud.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            hud.AddComponent<GraphicRaycaster>();
            var crosshair = MakeText("Crosshair", hud.transform, "+", 28);
            SetCentered(Rect(crosshair), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
            var prompt = MakeText("InteractionPrompt", hud.transform, string.Empty, 26);
            Stretch(Rect(prompt), new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.16f));

            var movement = root.AddComponent<FirstPersonController>();
            SetObject(movement, "cameraPivot", pivot);
            SetFloat(movement, "walkSpeed", 5f);
            SetFloat(movement, "lookSensitivity", 0.12f);
            var interactor = root.AddComponent<GameObjectInteractor>();
            SetObject(interactor, "playerCamera", cameraObject.GetComponent<Camera>());
            SetObject(interactor, "promptLabel", prompt.GetComponent<TMP_Text>());
            SetFloat(interactor, "interactionRange", 3f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Player/LocalPlayer.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildInteractablePrefab()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "TestInteractable";
            root.transform.localScale = Vector3.one * 1.5f;
            var interaction = root.AddComponent<TestInteractable>();
            SetObject(interaction, "targetRenderer", root.GetComponent<Renderer>());
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/TestInteractable.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static AudioMixer BuildAudioMixer()
        {
            const string path = Root + "/Audio/MainAudioMixer.mixer";
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (mixer != null)
            {
                ConfigureMixer(path);
                return mixer;
            }

            var controllerType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController"))
                .FirstOrDefault(type => type != null);
            var createMethod = controllerType?.GetMethod("CreateMixerControllerAtPath",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            createMethod?.Invoke(null, new object[] { path });
            AssetDatabase.ImportAsset(path);
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);

            if (mixer != null && controllerType != null)
            {
                var controller = AssetDatabase.LoadAssetAtPath(path, controllerType);
                var groupMethod = controllerType.GetMethod("CreateNewGroup",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (groupMethod != null)
                {
                    var parameters = groupMethod.GetParameters();
                    foreach (var groupName in new[] { "BGM", "SFX" })
                    {
                        try
                        {
                            var args = parameters.Select(parameter =>
                                parameter.ParameterType == typeof(string) ? (object)groupName :
                                parameter.ParameterType == typeof(bool) ? false : null).ToArray();
                            groupMethod.Invoke(controller, args);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogWarning($"AudioMixer group '{groupName}' could not be created automatically: {exception.Message}");
                        }
                    }
                    EditorUtility.SetDirty(controller);
                }
            }
            ConfigureMixer(path);
            return mixer;
        }

        private static void ConfigureMixer(string path)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var controller = assets.FirstOrDefault(asset => asset.GetType().FullName == "UnityEditor.Audio.AudioMixerController");
            var master = assets.OfType<AudioMixerGroup>().FirstOrDefault(group => group.name == "Master");
            var children = assets.OfType<AudioMixerGroup>()
                .Where(group => group.name == "BGM" || group.name == "SFX").ToArray();
            if (controller == null || master == null || children.Length != 2) return;

            var masterSerialized = new SerializedObject(master);
            var childProperty = masterSerialized.FindProperty("m_Children");
            childProperty.arraySize = children.Length;
            for (var i = 0; i < children.Length; i++)
                childProperty.GetArrayElementAtIndex(i).objectReferenceValue = children[i];
            masterSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            AssetDatabase.SaveAssets();

            var fullPath = System.IO.Path.GetFullPath(path);
            var yaml = System.IO.File.ReadAllText(fullPath);
            var bgm = System.Text.RegularExpressions.Regex.Match(yaml,
                @"m_Name: BGM[\s\S]*?m_Volume: ([0-9a-f]{32})");
            var sfx = System.Text.RegularExpressions.Regex.Match(yaml,
                @"m_Name: SFX[\s\S]*?m_Volume: ([0-9a-f]{32})");
            if (bgm.Success && sfx.Success)
            {
                var replacement = "m_ExposedParameters:\n" +
                    "  - guid: " + bgm.Groups[1].Value + "\n    name: BGMVolume\n" +
                    "  - guid: " + sfx.Groups[1].Value + "\n    name: SFXVolume";
                yaml = System.Text.RegularExpressions.Regex.Replace(yaml,
                    @"m_ExposedParameters:(?: \[\]|[\s\S]*?)(?=\n  m_AudioMixerGroupViews:)", replacement);
                System.IO.File.WriteAllText(fullPath, yaml);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static void BuildMainMenu(CollectionCatalog catalog, GameObject slotPrefab, AudioMixer mixer)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.025f, 0.05f);

            var canvasObject = MakeUI("MainMenuCanvas");
            canvasObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var background = MakeUI("Background", canvasObject.transform);
            background.AddComponent<Image>().color = new Color(0.02f, 0.035f, 0.07f);
            Stretch(Rect(background), Vector2.zero, Vector2.one);
            var title = MakeText("Title", canvasObject.transform, "PERCEPTION", 72);
            SetCentered(Rect(title), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(900, 120));

            var controllerObject = new GameObject("MenuController");
            var stack = controllerObject.AddComponent<PanelStackController>();
            var menu = controllerObject.AddComponent<MainMenuController>();
            var startButton = MakeButton("GameStartButton", canvasObject.transform, "Game Start", new Vector2(0, 120), new Vector2(420, 86));
            var collectionButton = MakeButton("CollectionButton", canvasObject.transform, "Collection", new Vector2(0, 10), new Vector2(420, 86));
            var settingsButton = MakeButton("SettingsButton", canvasObject.transform, "Settings", new Vector2(0, -100), new Vector2(420, 86));
            var exitButton = MakeButton("ExitButton", canvasObject.transform, "EXIT", Vector2.zero, new Vector2(150, 64));
            SetCentered(Rect(exitButton), new Vector2(0.94f, 0.94f), Vector2.zero, new Vector2(150, 64));

            var gameStartPanel = MakePanel("GameStartPanel", canvasObject.transform, new Vector2(820, 500));
            var gameHeading = MakeText("Heading", gameStartPanel.transform, "Game Start", 44);
            Stretch(Rect(gameHeading), new Vector2(0, 0.78f), new Vector2(1, 0.96f));
            var createButton = MakeButton("CreateRoomButton", gameStartPanel.transform, "Create Room", new Vector2(0, 70), new Vector2(440, 82));
            var joinButton = MakeButton("JoinRoomButton", gameStartPanel.transform, "Join Room", new Vector2(0, -35), new Vector2(440, 82));
            var placeholder = MakeText("PlaceholderMessage", gameStartPanel.transform, "Networking is available in Milestone 2.", 24, new Color(0.65f, 0.75f, 0.9f));
            Stretch(Rect(placeholder), new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.2f));
            var closeStart = MakeButton("CloseButton", gameStartPanel.transform, "X", new Vector2(365, 210), new Vector2(54, 54));

            var collectionPanel = MakePanel("CollectionPanel", canvasObject.transform, new Vector2(1500, 720));
            var collectionHeading = MakeText("Heading", collectionPanel.transform, "Collection", 44);
            Stretch(Rect(collectionHeading), new Vector2(0, 0.86f), new Vector2(1, 1));
            var closeCollection = MakeButton("CloseButton", collectionPanel.transform, "X", new Vector2(705, 315), new Vector2(54, 54));
            var grid = MakeUI("StageGrid", collectionPanel.transform);
            Stretch(Rect(grid), new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.8f));
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(420, 250);
            layout.spacing = new Vector2(40, 30);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            var collection = collectionPanel.AddComponent<CollectionPanelController>();
            SetObject(collection, "catalog", catalog);
            SetObject(collection, "slotPrefab", slotPrefab);
            SetObject(collection, "gridRoot", grid.transform);

            var settingsPanel = MakePanel("SettingsPanel", canvasObject.transform, new Vector2(980, 760));
            var settingsHeading = MakeText("Heading", settingsPanel.transform, "Settings", 44);
            Stretch(Rect(settingsHeading), new Vector2(0, 0.86f), new Vector2(1, 1));
            var closeSettings = MakeButton("CloseButton", settingsPanel.transform, "X", new Vector2(445, 335), new Vector2(54, 54));
            MakeTextAt("FullscreenLabel", settingsPanel.transform, "Fullscreen", 28, new Vector2(0.32f, 0.7f), new Vector2(300, 60));
            var toggle = MakeToggle("FullscreenToggle", settingsPanel.transform, new Vector2(0.68f, 0.7f));
            MakeTextAt("ResolutionLabel", settingsPanel.transform, "Resolution", 28, new Vector2(0.32f, 0.56f), new Vector2(300, 60));
            var dropdown = MakeDropdown("ResolutionDropdown", settingsPanel.transform, new Vector2(0.68f, 0.56f));
            MakeTextAt("BGMLabel", settingsPanel.transform, "BGM Volume", 28, new Vector2(0.27f, 0.4f), new Vector2(260, 60));
            MakeTextAt("SFXLabel", settingsPanel.transform, "SFX Volume", 28, new Vector2(0.27f, 0.25f), new Vector2(260, 60));
            var bgmSlider = MakeSlider("BGMSlider", settingsPanel.transform, 0.4f);
            var sfxSlider = MakeSlider("SFXSlider", settingsPanel.transform, 0.25f);
            var bgmValue = MakeTextAt("BGMValue", settingsPanel.transform, "100%", 24, new Vector2(0.84f, 0.4f), new Vector2(100, 50));
            var sfxValue = MakeTextAt("SFXValue", settingsPanel.transform, "100%", 24, new Vector2(0.84f, 0.25f), new Vector2(100, 50));
            var settings = settingsPanel.AddComponent<SettingsPanelController>();
            SetObject(settings, "fullscreenToggle", toggle);
            SetObject(settings, "resolutionDropdown", dropdown);
            SetObject(settings, "bgmSlider", bgmSlider);
            SetObject(settings, "sfxSlider", sfxSlider);
            SetObject(settings, "bgmValueLabel", bgmValue.GetComponent<TMP_Text>());
            SetObject(settings, "sfxValueLabel", sfxValue.GetComponent<TMP_Text>());
            SetObject(settings, "audioMixer", mixer);

            var exitPanel = MakePanel("ExitConfirmationPanel", canvasObject.transform, new Vector2(760, 360));
            var message = MakeText("Message", exitPanel.transform, "Are you sure you want to quit?", 36);
            Stretch(Rect(message), new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.9f));
            var confirmExit = MakeButton("ConfirmButton", exitPanel.transform, "OK", new Vector2(-120, -80), new Vector2(180, 72));
            var cancelExit = MakeButton("CancelButton", exitPanel.transform, "X", new Vector2(120, -80), new Vector2(180, 72));

            SetObject(menu, "panelStack", stack);
            SetObject(menu, "gameStartPanel", gameStartPanel);
            SetObject(menu, "collectionPanel", collectionPanel);
            SetObject(menu, "settingsPanel", settingsPanel);
            SetObject(menu, "exitPanel", exitPanel);
            SetObject(menu, "placeholderMessage", placeholder.GetComponent<TMP_Text>());
            UnityEventTools.AddPersistentListener(startButton.GetComponent<Button>().onClick, menu.OpenGameStart);
            UnityEventTools.AddPersistentListener(collectionButton.GetComponent<Button>().onClick, menu.OpenCollection);
            UnityEventTools.AddPersistentListener(settingsButton.GetComponent<Button>().onClick, menu.OpenSettings);
            UnityEventTools.AddPersistentListener(exitButton.GetComponent<Button>().onClick, menu.OpenExitConfirmation);
            UnityEventTools.AddPersistentListener(createButton.GetComponent<Button>().onClick, menu.ShowCreateRoomPlaceholder);
            UnityEventTools.AddPersistentListener(joinButton.GetComponent<Button>().onClick, menu.ShowJoinRoomPlaceholder);
            UnityEventTools.AddPersistentListener(closeStart.GetComponent<Button>().onClick, menu.CloseGameStart);
            UnityEventTools.AddPersistentListener(closeCollection.GetComponent<Button>().onClick, menu.CloseCollection);
            UnityEventTools.AddPersistentListener(closeSettings.GetComponent<Button>().onClick, menu.CloseSettings);
            UnityEventTools.AddPersistentListener(confirmExit.GetComponent<Button>().onClick, menu.ConfirmExit);
            UnityEventTools.AddPersistentListener(cancelExit.GetComponent<Button>().onClick, menu.CloseExitConfirmation);
            gameStartPanel.SetActive(false);
            collectionPanel.SetActive(false);
            settingsPanel.SetActive(false);
            exitPanel.SetActive(false);
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/MainMenu.unity");
        }

        private static void BuildLocalTest(GameObject playerPrefab, GameObject interactablePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);
            lightObject.GetComponent<Light>().type = LightType.Directional;
            lightObject.GetComponent<Light>().intensity = 1.2f;
            MakePrimitive("Floor", PrimitiveType.Cube, new Vector3(0, -0.25f, 3), new Vector3(14, 0.5f, 18));
            MakePrimitive("Wall_Left", PrimitiveType.Cube, new Vector3(-7, 2, 3), new Vector3(0.5f, 4, 18));
            MakePrimitive("Wall_Right", PrimitiveType.Cube, new Vector3(7, 2, 3), new Vector3(0.5f, 4, 18));
            MakePrimitive("Wall_Back", PrimitiveType.Cube, new Vector3(0, 2, 12), new Vector3(14, 4, 0.5f));
            MakePrimitive("Wall_Front", PrimitiveType.Cube, new Vector3(0, 2, -6), new Vector3(14, 4, 0.5f));
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0, 0, -2);
            var target = (GameObject)PrefabUtility.InstantiatePrefab(interactablePrefab);
            target.transform.position = new Vector3(0, 1.25f, 1.5f);
            var instructionCanvas = MakeUI("InstructionCanvas");
            instructionCanvas.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = instructionCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            instructionCanvas.AddComponent<GraphicRaycaster>();
            var instruction = MakeText("Instructions", instructionCanvas.transform,
                "WASD: Move   Mouse: Look   E: Interact", 24);
            Stretch(Rect(instruction), new Vector2(0.2f, 0.9f), new Vector2(0.8f, 0.98f));
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/LocalTest.unity");
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Root + "/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene(Root + "/Scenes/LocalTest.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
            };
        }

        private static GameObject MakePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale)
        {
            var value = GameObject.CreatePrimitive(type);
            value.name = name;
            value.transform.position = position;
            value.transform.localScale = scale;
            return value;
        }

        private static GameObject MakeUI(string name, Transform parent = null)
        {
            var value = new GameObject(name, typeof(RectTransform));
            if (parent != null) value.transform.SetParent(parent, false);
            return value;
        }

        private static GameObject MakeText(string name, Transform parent, string value, float size, Color? color = null)
        {
            var textObject = MakeUI(name, parent);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = uiFont;
            text.text = value;
            text.fontSize = size;
            text.color = color ?? Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            Stretch(Rect(textObject), Vector2.zero, Vector2.one);
            return textObject;
        }

        private static GameObject MakeTextAt(string name, Transform parent, string value, float size, Vector2 anchor, Vector2 dimensions)
        {
            var textObject = MakeText(name, parent, value, size);
            SetCentered(Rect(textObject), anchor, Vector2.zero, dimensions);
            return textObject;
        }

        private static GameObject MakeButton(string name, Transform parent, string label, Vector2 position, Vector2 dimensions)
        {
            var buttonObject = MakeUI(name, parent);
            SetCentered(Rect(buttonObject), new Vector2(0.5f, 0.5f), position, dimensions);
            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.12f, 0.18f, 0.28f, 0.98f);
            var button = buttonObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.18f, 0.34f, 0.5f);
            colors.pressedColor = new Color(0.08f, 0.12f, 0.2f);
            button.colors = colors;
            MakeText("Label", buttonObject.transform, label, 30);
            return buttonObject;
        }

        private static GameObject MakePanel(string name, Transform parent, Vector2 dimensions)
        {
            var panel = MakeUI(name, parent);
            SetCentered(Rect(panel), new Vector2(0.5f, 0.5f), Vector2.zero, dimensions);
            panel.AddComponent<Image>().color = new Color(0.035f, 0.055f, 0.09f, 0.98f);
            return panel;
        }

        private static Toggle MakeToggle(string name, Transform parent, Vector2 anchor)
        {
            var value = MakeUI(name, parent);
            SetCentered(Rect(value), anchor, Vector2.zero, new Vector2(54, 54));
            var background = value.AddComponent<Image>();
            background.color = new Color(0.2f, 0.25f, 0.34f);
            var check = MakeUI("Checkmark", value.transform);
            var checkImage = check.AddComponent<Image>();
            checkImage.color = new Color(0.2f, 0.85f, 0.35f);
            Stretch(Rect(check), new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            var toggle = value.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.graphic = checkImage;
            toggle.isOn = true;
            return toggle;
        }

        private static TMP_Dropdown MakeDropdown(string name, Transform parent, Vector2 anchor)
        {
            var root = MakeUI(name, parent);
            SetCentered(Rect(root), anchor, Vector2.zero, new Vector2(330, 58));
            var image = root.AddComponent<Image>();
            image.color = new Color(0.16f, 0.21f, 0.3f);
            var caption = MakeText("Label", root.transform, "1920 x 1080", 24).GetComponent<TextMeshProUGUI>();
            var arrow = MakeText("Arrow", root.transform, "v", 22);
            Stretch(Rect(arrow), new Vector2(0.86f, 0), Vector2.one);
            var template = MakeUI("Template", root.transform);
            template.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f);
            var templateRect = Rect(template);
            templateRect.anchorMin = new Vector2(0, 0);
            templateRect.anchorMax = new Vector2(1, 0);
            templateRect.pivot = new Vector2(0.5f, 1);
            templateRect.anchoredPosition = new Vector2(0, -2);
            templateRect.sizeDelta = new Vector2(0, 180);
            var viewport = MakeUI("Viewport", template.transform);
            Stretch(Rect(viewport), Vector2.zero, Vector2.one);
            viewport.AddComponent<RectMask2D>();
            var content = MakeUI("Content", viewport.transform);
            var contentRect = Rect(content);
            contentRect.anchorMin = contentRect.anchorMax = new Vector2(0.5f, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 60);
            var item = MakeUI("Item", content.transform);
            var itemRect = Rect(item);
            itemRect.anchorMin = new Vector2(0, 1);
            itemRect.anchorMax = Vector2.one;
            itemRect.pivot = new Vector2(0.5f, 1);
            itemRect.sizeDelta = new Vector2(0, 60);
            var itemImage = item.AddComponent<Image>();
            itemImage.color = new Color(0.13f, 0.18f, 0.26f);
            var itemToggle = item.AddComponent<Toggle>();
            itemToggle.targetGraphic = itemImage;
            var itemLabel = MakeText("Item Label", item.transform, "Option", 22).GetComponent<TextMeshProUGUI>();
            var dropdown = root.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = image;
            dropdown.captionText = caption;
            dropdown.template = templateRect;
            dropdown.itemText = itemLabel;
            template.SetActive(false);
            return dropdown;
        }

        private static Slider MakeSlider(string name, Transform parent, float y)
        {
            var root = MakeUI(name, parent);
            SetCentered(Rect(root), new Vector2(0.58f, y), Vector2.zero, new Vector2(390, 32));
            var background = MakeUI("Background", root.transform);
            background.AddComponent<Image>().color = new Color(0.15f, 0.18f, 0.24f);
            Stretch(Rect(background), new Vector2(0, 0.38f), new Vector2(1, 0.62f));
            var fillArea = MakeUI("Fill Area", root.transform);
            Stretch(Rect(fillArea), new Vector2(0, 0.3f), new Vector2(1, 0.7f), new Vector2(8, 0), new Vector2(-8, 0));
            var fill = MakeUI("Fill", fillArea.transform);
            fill.AddComponent<Image>().color = new Color(0.2f, 0.65f, 0.95f);
            Stretch(Rect(fill), Vector2.zero, Vector2.one);
            var handleArea = MakeUI("Handle Slide Area", root.transform);
            Stretch(Rect(handleArea), Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var handle = MakeUI("Handle", handleArea.transform);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = Color.white;
            Rect(handle).sizeDelta = new Vector2(28, 28);
            var slider = root.AddComponent<Slider>();
            slider.fillRect = Rect(fill);
            slider.handleRect = Rect(handle);
            slider.targetGraphic = handleImage;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 1;
            return slider;
        }

        private static RectTransform Rect(GameObject value) => (RectTransform)value.transform;

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin ?? Vector2.zero;
            rect.offsetMax = offsetMax ?? Vector2.zero;
        }

        private static void SetCentered(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
        }

        private static void SetObject(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
