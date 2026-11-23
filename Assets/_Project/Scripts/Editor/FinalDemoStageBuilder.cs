#if UNITY_EDITOR
using System.Collections.Generic;
using IllusionGame.Core;
using IllusionGame.Map;
using IllusionGame.Networking;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IllusionGame.EditorTools
{
    public static class FinalDemoStageBuilder
    {
        private const string Root = "Assets/_Project";
        private const string PrefabFolder = Root + "/Prefabs/Maps";
        private const string MaterialFolder = Root + "/Materials/FinalDemo";
        private const string StrawberryFolder = Root + "/Art/Textures/Illusions/GreyStrawberries";
        private const string StrawberryPath = StrawberryFolder + "/GreyStrawberries.png";
        private const string StrawberryAfterPath = StrawberryFolder + "/GreyStrawberries_After.png";
        private const string StrawberryMaterialFolder = StrawberryFolder + "/Materials";

        [MenuItem("Tools/Illusion Game/Build Final Demo Stages")]
        public static void Build()
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(StrawberryMaterialFolder);
            ConfigureStrawberryImport();
            var grey = BuildMap(MapId.GreyStrawberries, 28f, 14f, 12f, BuildGrey);
            var cafe = BuildMap(MapId.CafeWall, 30f, 16f, 14f, BuildCafe);
            var feet = BuildMap(MapId.SteppingFeet, 36f, 18f, 16f, BuildFeet);
            ConfigureRegistry(grey, cafe, feet);
            ConfigureCatalog();
            EnsureLobbyState();
            AssetDatabase.SaveAssets();
            Debug.Log("[FINALDEMO] Built Grey Strawberries -> Cafe Wall -> Stepping Feet prefabs, registry, catalog, and final EndGame path.");
        }

[MenuItem("Tools/Illusion Game/Build Cafe Wall Stage")]
        public static void BuildCafeWallStage()
        {
            EnsureFolder(MaterialFolder);
            BuildMap(MapId.CafeWall, 30f, 16f, 14f, BuildCafe);
            AssetDatabase.SaveAssets();
            Debug.Log("[FINALDEMO] Rebuilt Cafe Wall stage only.");
        }


        private delegate void ExperimentBuilder(Transform stage, MapModule module, StageQuestionData data, float length, float width, float height);

        private static GameObject BuildMap(MapId id, float length, float width, float height, ExperimentBuilder experiment)
        {
            var root = new GameObject(id.ToString());
            var enter = Marker("EnterPoint", root.transform, Vector3.zero);
            var entrance = Marker("Entrance Corridor", root.transform, Vector3.zero);
            var stage = Marker("Stage Area", root.transform, Vector3.zero);
            var exitCorridor = Marker("Exit Corridor", root.transform, Vector3.zero);
            var white = Mat("LabWhite", new Color(.77f,.8f,.82f), false);
            var dark = Mat("MechanicalDark", new Color(.055f,.07f,.085f), false);
            var floor = Mat("IndustrialFloor", new Color(.16f,.19f,.21f), false);
            var accent = Mat("CoolLight", new Color(.25f,.75f,.95f), true);

            Cube("Entrance Floor", entrance, new Vector3(0,-.25f,2.5f), new Vector3(width,.5f,5f), floor);
            Cube("Entrance Left", entrance, new Vector3(-width*.5f, 2f,2.5f), new Vector3(.3f,4f,5f), white);
            Cube("Entrance Right", entrance, new Vector3(width*.5f, 2f,2.5f), new Vector3(.3f,4f,5f), white);
            var chamberLength = length - 10f;
            Cube("Chamber Floor", stage, new Vector3(0,-.25f,5f+chamberLength*.5f), new Vector3(width,.5f,chamberLength), floor);
            Cube("Left Structural Panels", stage, new Vector3(-width*.5f,height*.5f,5f+chamberLength*.5f), new Vector3(.35f,height,chamberLength), white);
            Cube("Right Structural Panels", stage, new Vector3(width*.5f,height*.5f,5f+chamberLength*.5f), new Vector3(.35f,height,chamberLength), white);
            const float openingWidth = 4.2f;
            const float openingHeight = 4.2f;
            var sideWidth = (width-openingWidth)*.5f;
            Cube("Exit Wall Left Segment", stage, new Vector3(-(openingWidth+sideWidth)*.5f,height*.5f,length-5.15f), new Vector3(sideWidth,height,.3f), dark);
            Cube("Exit Wall Right Segment", stage, new Vector3((openingWidth+sideWidth)*.5f,height*.5f,length-5.15f), new Vector3(sideWidth,height,.3f), dark);
            Cube("Exit Wall Upper Lintel", stage, new Vector3(0,openingHeight+(height-openingHeight)*.5f,length-5.15f), new Vector3(openingWidth,height-openingHeight,.3f), dark);
            Cube("Ceiling", stage, new Vector3(0,height,5f+chamberLength*.5f), new Vector3(width,.25f,chamberLength), white);
            for (var z=7f; z<length-5f; z+=4f) Cube("Recessed Ceiling Light", stage, new Vector3(0,height-.18f,z), new Vector3(width*.55f,.08f,.35f), accent, false);
            Cube("Exit Floor", exitCorridor, new Vector3(0,-.25f,length-2.5f), new Vector3(6f,.5f,5f), floor);
            Cube("Exit Left", exitCorridor, new Vector3(-3f,2f,length-2.5f), new Vector3(.3f,4f,5f), white);
            Cube("Exit Right", exitCorridor, new Vector3(3f,2f,length-2.5f), new Vector3(.3f,4f,5f), white);

            var entryLine = Cube("StageEntryLine", root.transform, new Vector3(0,.05f,5f), new Vector3(width-.8f,.1f,.12f), accent, false);
            var lineCollider = entryLine.AddComponent<BoxCollider>(); lineCollider.isTrigger = true; lineCollider.size = new Vector3(1f,30f,1f);
            entryLine.AddComponent<StageEntryLine>();
            var force = Marker("ForceMovePoint", root.transform, new Vector3(0,1f,7f));
            var exit = Marker("ExitPoint", root.transform, new Vector3(0,0,length));
            var doorRoot = Marker("NextStage Door", root.transform, new Vector3(0,0,length));
            Cube("Frame Left", doorRoot, new Vector3(-2f,1.8f,-.15f), new Vector3(1f,3.6f,.4f), dark);
            Cube("Frame Right", doorRoot, new Vector3(2f,1.8f,-.15f), new Vector3(1f,3.6f,.4f), dark);
            var panel = Cube("Door Panel", doorRoot, new Vector3(0,1.7f,-.12f), new Vector3(3f,3.4f,.25f), white).transform;
            var lamp = Cube("Door Status", doorRoot, new Vector3(2.6f,2.3f,-.25f), new Vector3(.35f,.35f,.25f), accent, false).GetComponent<Renderer>();
            var door = doorRoot.gameObject.AddComponent<NetworkDoorView>(); Set(door,"doorPanel",panel); Set(door,"indicatorRenderer",lamp);
            var buttonObject = Cube("NextStage interaction", doorRoot, new Vector3(2.6f,1.35f,-.3f), new Vector3(.55f,.55f,.25f), accent);
            var next = buttonObject.AddComponent<NextStageInteractable>();
            var module = root.AddComponent<MapModule>();
            Set(module,"mapId",id); Set(module,"enterPoint",enter); Set(module,"entranceCorridor",entrance); Set(module,"stageEntryLine",entryLine.transform);
            Set(module,"forceMovePoint",force); Set(module,"stageArea",stage); Set(module,"exitPoint",exit); Set(module,"nextStageDoor",door); Set(module,"nextStageButton",next); Set(module,"nextStagePath",doorRoot.gameObject);
            var data = module.QuestionData;
            experiment(stage,module,data,length,width,height);
            if (id == MapId.SteppingFeet) BuildEndGame(stage,module,length);
            var path = $"{PrefabFolder}/{id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildGrey(Transform stage, MapModule module, StageQuestionData data, float length, float width, float height)
        {
            data.stageId="grey-strawberries"; data.stageName="Grey Strawberries"; data.testBanner="COLOR PERCEPTION TEST"; data.completeBanner="COLOR PERCEPTION TEST — COMPLETE";
            data.question="이 딸기는 어떤 색으로 보이나요?"; data.interactionType=StageInteractionType.Palette; data.scored=false; data.questionTimeLimit=20f;
            data.paletteLabels=new[]{"Red","Pink","Orange","Gray","Cyan","Blue"};
            data.paletteColors=new[]{new Color(.86f,.12f,.14f),new Color(1f,.32f,.52f),new Color(1f,.42f,.08f),new Color(.45f,.47f,.5f),new Color(.05f,.72f,.72f),new Color(.08f,.28f,.9f)};
            data.explanation="주변의 색과 조명 맥락을 바탕으로 뇌는 물체의 원래 색을 추정합니다. 따라서 실제 화면의 색 정보와 우리가 지각하는 물체색이 다르게 느껴질 수 있습니다.";
            var root=Marker("GreyStrawberriesExperiment",stage,new Vector3(-width*.5f+.24f,5.2f,5f+(length-10f)*.5f)); root.localRotation=Quaternion.Euler(0,90,0);
            var standby=Cube("Neutral Standby Screen",root,Vector3.zero,new Vector3(9.8f,4.8f,.12f),Mat("NeutralDisplay",new Color(.12f,.14f,.16f),true),false);
            var questionMaterial=StrawberryMaterial("GreyStrawberries",StrawberryPath);
            var revealMaterial=StrawberryMaterial("GreyStrawberries_After",StrawberryAfterPath);
            var screen=Cube("Grey Strawberries Display",root,new Vector3(0,0,.08f),new Vector3(9.3f,4.4f,.08f),questionMaterial,false);
            var view=root.gameObject.AddComponent<GreyStrawberriesExperiment>(); Set(view,"standbyScreen",standby); Set(view,"imageScreen",screen); Set(view,"displayRenderer",screen.GetComponent<Renderer>()); Set(view,"questionMaterial",questionMaterial); Set(view,"revealMaterial",revealMaterial);
            Sign("COLOR PERCEPTION · TEST 01",root,new Vector3(0,3.05f,.12f),34,false);
        }

private static void BuildCafe(Transform stage, MapModule module, StageQuestionData data, float length, float width, float height)
        {
            data.stageId="cafe-wall"; data.stageName="Café Wall"; data.testBanner="ORIENTATION / PARALLELISM TEST"; data.completeBanner="ORIENTATION TEST — COMPLETE";
            data.question="위에서 4번째 선의 기울기를 맞추세요."; data.interactionType=StageInteractionType.AngleAdjustment; data.scored=true; data.questionTimeLimit=20f;
            data.minimumNumericAnswer=-8f; data.maximumNumericAnswer=8f; data.correctNumericAnswer=0f; data.numericCorrectTolerance=2f;
            data.explanation="강조된 위에서 4번째 선은 실제로 0°의 수평선입니다. 반복되는 정사각형 타일의 어긋남과 대비 때문에 이 평행한 선이 기울어진 것처럼 보일 수 있습니다.";

            var mapRoot=stage.parent;
            var entrance=mapRoot.Find("Entrance Corridor");
            var exitCorridor=mapRoot.Find("Exit Corridor");
            for(var i=entrance.childCount-1;i>=0;i--) Object.DestroyImmediate(entrance.GetChild(i).gameObject);
            for(var i=stage.childCount-1;i>=0;i--) Object.DestroyImmediate(stage.GetChild(i).gameObject);
            for(var i=exitCorridor.childCount-1;i>=0;i--) Object.DestroyImmediate(exitCorridor.GetChild(i).gameObject);

            var labWhite=Mat("LabWhite",new Color(.77f,.8f,.82f),false);
            var mechanicalDark=Mat("MechanicalDark",new Color(.055f,.07f,.085f),false);
            var floor=Mat("IndustrialFloor",new Color(.16f,.19f,.21f),false);
            var accent=Mat("CoolLight",new Color(.25f,.75f,.95f),true);
            var barrier=Mat("CafeWalkwayBarrier",new Color(.12f,.16f,.19f),false);
            var chamberFloor=Mat("CafeChamberFloor",new Color(.075f,.09f,.105f),false);
            var glass=Mat("CafeObservationGlass",new Color(.25f,.75f,.9f,.22f),false);
            glass.SetFloat("_Surface",1f); glass.SetFloat("_Blend",0f); glass.SetFloat("_ZWrite",0f);
            glass.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; EditorUtility.SetDirty(glass);

            const float walkwayWidth=3.2f, corridorHeight=4.2f, entranceLength=5f, observationLength=20f, exitLength=5f;
            const float floorThickness=.3f, lowWallHeight=.9f, glassHeight=3.15f, sideThickness=.2f, chamberDrop=2.5f;
            var halfWalkway=walkwayWidth*.5f;
            var sideX=halfWalkway+sideThickness*.5f;

            Cube("Entrance Walkway Floor",entrance,new Vector3(0,-floorThickness*.5f,entranceLength*.5f),new Vector3(walkwayWidth,floorThickness,entranceLength),floor);
            Cube("Entrance Corridor Left Wall",entrance,new Vector3(-sideX,corridorHeight*.5f,entranceLength*.5f),new Vector3(sideThickness,corridorHeight,entranceLength),labWhite);
            Cube("Entrance Corridor Right Wall",entrance,new Vector3(sideX,corridorHeight*.5f,entranceLength*.5f),new Vector3(sideThickness,corridorHeight,entranceLength),labWhite);
            Cube("Entrance Corridor Ceiling",entrance,new Vector3(0,corridorHeight,entranceLength*.5f),new Vector3(walkwayWidth+sideThickness*2f,.25f,entranceLength),labWhite);

            var observationStart=entranceLength;
            var observationCenter=observationStart+observationLength*.5f;
            Cube("Observation Walkway Floor",stage,new Vector3(0,-floorThickness*.5f,observationCenter),new Vector3(walkwayWidth,floorThickness,observationLength),floor);
            Cube("Observation Left Low Wall",stage,new Vector3(-sideX,lowWallHeight*.5f,observationCenter),new Vector3(sideThickness,lowWallHeight,observationLength),barrier);
            Cube("Observation Right Low Wall",stage,new Vector3(sideX,lowWallHeight*.5f,observationCenter),new Vector3(sideThickness,lowWallHeight,observationLength),barrier);
            var glassCenterY=lowWallHeight+glassHeight*.5f;
            Cube("Observation Left Glass",stage,new Vector3(-sideX,glassCenterY,observationCenter),new Vector3(sideThickness*.55f,glassHeight,observationLength),glass);
            Cube("Observation Right Glass",stage,new Vector3(sideX,glassCenterY,observationCenter),new Vector3(sideThickness*.55f,glassHeight,observationLength),glass);
            Cube("Observation Corridor Ceiling",stage,new Vector3(0,corridorHeight,observationCenter),new Vector3(walkwayWidth+sideThickness*2f,.25f,observationLength),mechanicalDark);
            for(var frameZ=observationStart;frameZ<=observationStart+observationLength;frameZ+=4f)
            {
                Cube("Left Glass Frame",stage,new Vector3(-sideX,glassCenterY,frameZ),new Vector3(.16f,glassHeight,.16f),mechanicalDark);
                Cube("Right Glass Frame",stage,new Vector3(sideX,glassCenterY,frameZ),new Vector3(.16f,glassHeight,.16f),mechanicalDark);
                Cube("Observation Ceiling Light",stage,new Vector3(0,corridorHeight-.16f,frameZ+1.8f),new Vector3(1.5f,.07f,.22f),accent,false);
            }

            var exitCenter=length-exitLength*.5f;
            Cube("Exit Walkway Floor",exitCorridor,new Vector3(0,-floorThickness*.5f,exitCenter),new Vector3(walkwayWidth,floorThickness,exitLength),floor);
            Cube("Exit Corridor Left Wall",exitCorridor,new Vector3(-sideX,corridorHeight*.5f,exitCenter),new Vector3(sideThickness,corridorHeight,exitLength),labWhite);
            Cube("Exit Corridor Right Wall",exitCorridor,new Vector3(sideX,corridorHeight*.5f,exitCenter),new Vector3(sideThickness,corridorHeight,exitLength),labWhite);
            Cube("Exit Corridor Ceiling",exitCorridor,new Vector3(0,corridorHeight,exitCenter),new Vector3(walkwayWidth+sideThickness*2f,.25f,exitLength),labWhite);

            Cube("Lower Experiment Chamber Floor",stage,new Vector3(0,-chamberDrop-.25f,observationCenter),new Vector3(width,.5f,observationLength),chamberFloor);
            Cube("Experiment Left Wall",stage,new Vector3(-width*.5f,height*.5f,observationCenter),new Vector3(.35f,height,observationLength),labWhite);
            Cube("Experiment Right Wall",stage,new Vector3(width*.5f,height*.5f,observationCenter),new Vector3(.35f,height,observationLength),labWhite);
            var endSegmentWidth=(width-walkwayWidth-sideThickness*2f)*.5f;
            Cube("Observation Entry Chamber Wall Left",stage,new Vector3(-(walkwayWidth*.5f+sideThickness+endSegmentWidth*.5f),corridorHeight*.5f,observationStart),new Vector3(endSegmentWidth,corridorHeight,.3f),mechanicalDark);
            Cube("Observation Entry Chamber Wall Right",stage,new Vector3(walkwayWidth*.5f+sideThickness+endSegmentWidth*.5f,corridorHeight*.5f,observationStart),new Vector3(endSegmentWidth,corridorHeight,.3f),mechanicalDark);
            Cube("Observation Exit Chamber Wall Left",stage,new Vector3(-(walkwayWidth*.5f+sideThickness+endSegmentWidth*.5f),corridorHeight*.5f,observationStart+observationLength),new Vector3(endSegmentWidth,corridorHeight,.3f),mechanicalDark);
            Cube("Observation Exit Chamber Wall Right",stage,new Vector3(walkwayWidth*.5f+sideThickness+endSegmentWidth*.5f,corridorHeight*.5f,observationStart+observationLength),new Vector3(endSegmentWidth,corridorHeight,.3f),mechanicalDark);

            var entryLine=mapRoot.Find("StageEntryLine");
            entryLine.localPosition=new Vector3(0,.05f,12.5f);
            entryLine.localScale=new Vector3(walkwayWidth-.2f,.1f,.12f);

            const float cameraEyeHeight=1.65f;
            const float targetLineLocalY=.885f;
            var wallRootY=cameraEyeHeight-targetLineLocalY;
            var root=Marker("CafeWallExperiment",stage,new Vector3(-width*.5f+.24f,wallRootY,observationCenter)); root.localRotation=Quaternion.Euler(0,90,0); var pattern=Marker("Pattern",root,Vector3.zero);
            var black=Mat("PatternBlack",new Color(.01f,.01f,.01f),true); var white=Mat("PatternWhite",Color.white,true); var mortar=Mat("MortarGray",new Color(.42f,.42f,.42f),true);
            var targetMortar=Mat("TargetMortarGray",new Color(.25f,.25f,.25f),true);
            const int rows=9, cols=18; const float tileSize=.7f, mortarHeight=.07f; const int targetMortarRow=4; const float z=.08f;
            for(var r=0;r<rows;r++)
            {
                var y=(r-(rows-1)*.5f)*(tileSize+mortarHeight)+.5f; var offset=(r%2)*tileSize*.5f;
                for(var c=0;c<cols;c++) Cube($"Tile {r}-{c}",pattern,new Vector3((c-(cols-1)*.5f)*tileSize+offset,y,z),new Vector3(tileSize,tileSize,.08f),(c+r)%2==0?black:white,false);
                if(r<rows-1)
                {
                    var isTarget=r==targetMortarRow;
                    Cube(isTarget?"Target Divider — 4th From Top":$"Parallel Mortar {r}",pattern,new Vector3(0,y+tileSize*.5f+mortarHeight*.5f,z+.01f),new Vector3(14f,mortarHeight,.09f),isTarget?targetMortar:mortar,false);
                }
            }
            var local=Cube("Local Adjustable Reference Line",root,new Vector3(0,targetLineLocalY,.15f),new Vector3(6f,.08f,.12f),Mat("AdjustableLine",new Color(1f,.75f,.08f),true),false).transform;
            var truth=Cube("True Horizontal 0 Degree Line",root,new Vector3(0,targetLineLocalY,.16f),new Vector3(9f,.08f,.12f),Mat("TrueHorizontal",new Color(.15f,.95f,.8f),true),false); truth.SetActive(false);
            var view=root.gameObject.AddComponent<CafeWallExperiment>(); Set(view,"patternRoot",pattern.gameObject); Set(view,"localAdjustableLine",local); Set(view,"trueHorizontalLine",truth);
        }

        private static void BuildFeet(Transform stage, MapModule module, StageQuestionData data, float length, float width, float height)
        {
            data.stageId="stepping-feet"; data.stageName="Stepping Feet Illusion"; data.testBanner="MOTION PERCEPTION TEST"; data.completeBanner="MOTION PERCEPTION TEST — COMPLETE";
            data.question="두 물체의 움직임은 어떻게 보이나요?"; data.firstLabel="Yellow"; data.equalLabel="Same"; data.secondLabel="Blue"; data.correctAnswer=AnswerType.Equal; data.interactionType=StageInteractionType.Choice; data.scored=true; data.questionTimeLimit=20f;
            data.explanation="배경과 물체의 밝기 대비가 계속 달라지면서 같은 속도의 움직임이 번갈아 느려지거나 빨라지는 것처럼 지각될 수 있습니다.";
            const float outerRadius=4.8f, innerRadius=.7f, angularSpeed=24f; const int sectors=48;
            var root=Marker("SteppingFeetExperiment",stage,new Vector3(-width*.5f+.28f,8f,5f+(length-10f)*.5f)); root.localRotation=Quaternion.Euler(0,90,0);
            var grating=RadialGrating("Radial Black White Grating",root,innerRadius,outerRadius,sectors,Mat("MotionStripeBlack",new Color(.01f,.01f,.01f),true),Mat("MotionStripeWhite",Color.white,true));
            var neutral=GameObject.CreatePrimitive(PrimitiveType.Cylinder); neutral.name="Neutral Circular Reveal Background"; neutral.transform.SetParent(root,false); neutral.transform.localPosition=new Vector3(0,0,-.04f); neutral.transform.localRotation=Quaternion.Euler(90,0,0); neutral.transform.localScale=new Vector3(outerRadius*2,.025f,outerRadius*2); neutral.GetComponent<Renderer>().sharedMaterial=Mat("MotionNeutral",new Color(.32f,.34f,.36f),true); Object.DestroyImmediate(neutral.GetComponent<Collider>()); neutral.SetActive(false);
            var fixation=Cube("Neutral Fixation Marker",root,new Vector3(0,0,.16f),new Vector3(.18f,.18f,.12f),Mat("Fixation",new Color(.15f,.9f,.85f),true),false);
            var yellow=Cube("Yellow Foot",root,new Vector3(3.15f,0,.18f),new Vector3(1.25f,.52f,.16f),Mat("MotionYellow",new Color(1f,.82f,.05f),true),false).transform; yellow.localRotation=Quaternion.Euler(0,0,90);
            var blue=Cube("Blue Foot",root,new Vector3(3.75f,0,.18f),new Vector3(1.25f,.52f,.16f),Mat("MotionBlue",new Color(.05f,.35f,1f),true),false).transform; blue.localRotation=Quaternion.Euler(0,0,90);
            var guide=Cube("Radial Synchronization Guide",root,Vector3.zero,new Vector3(4.2f,.045f,.035f),Mat("SyncGuide",new Color(.15f,.95f,.8f),true),false); guide.SetActive(false);
            var speed=Sign("Same constant angular speed",root,new Vector3(0,-5.45f,.12f),24,false); speed.gameObject.SetActive(false);
            var view=root.gameObject.AddComponent<SteppingFeetExperiment>(); Set(view,"radialGrating",grating); Set(view,"neutralBackground",neutral); Set(view,"yellowFoot",yellow); Set(view,"blueFoot",blue); Set(view,"synchronizationGuide",guide); Set(view,"speedInformation",speed);
            Set(view,"circleRadius",outerRadius); Set(view,"sectorCount",sectors); Set(view,"innerRadius",innerRadius); Set(view,"outerRadius",outerRadius); Set(view,"yellowOrbitRadius",3.15f); Set(view,"blueOrbitRadius",3.75f); Set(view,"angularSpeedDegrees",angularSpeed); Set(view,"footDimensions",new Vector2(1.25f,.52f));
        }

        private static void BuildEndGame(Transform stage, MapModule module, float length)
        {
            var root=Marker("EndGame Path",stage,Vector3.zero); var z=length-9f; var cyan=Mat("PortalCyan",new Color(.05f,.8f,.95f),true);
            Cube("Portal Frame Left",root,new Vector3(4f,1.8f,z),new Vector3(.35f,4.2f,.5f),cyan); Cube("Portal Frame Right",root,new Vector3(7f,1.8f,z),new Vector3(.35f,4.2f,.5f),cyan); Cube("Portal Frame Top",root,new Vector3(5.5f,3.8f,z),new Vector3(3.3f,.35f,.5f),cyan);
            var visual=Cube("EndGame Portal",root,new Vector3(5.5f,1.8f,z),new Vector3(2.6f,3.6f,.12f),Mat("PortalSurface",new Color(.05f,.55f,.7f),true),false); visual.SetActive(false);
            var trigger=new GameObject("EndGame Trigger",typeof(BoxCollider),typeof(EndGamePortalTrigger)); trigger.transform.SetParent(root,false); trigger.transform.localPosition=new Vector3(5.5f,1.8f,z-.4f); trigger.GetComponent<BoxCollider>().isTrigger=true; trigger.GetComponent<BoxCollider>().size=new Vector3(3f,4f,1.5f);
            var portal=trigger.GetComponent<EndGamePortalTrigger>(); Set(portal,"portalVisual",visual);
            var button=Cube("EndGame Host Control",root,new Vector3(3f,.65f,z-1f),new Vector3(.7f,1.3f,.7f),cyan).AddComponent<EndGameInteractable>();
            Set(module,"endGamePath",root.gameObject); Set(module,"endGameButton",button); Set(module,"endGameTrigger",portal);
        }

        private static void ConfigureRegistry(params GameObject[] prefabs)
        {
            var registry=AssetDatabase.LoadAssetAtPath<MapRegistry>(Root+"/Data/MapRegistry.asset"); var so=new SerializedObject(registry); var entries=so.FindProperty("entries"); entries.arraySize=3;
            var ids=new[]{MapId.GreyStrawberries,MapId.CafeWall,MapId.SteppingFeet}; for(var i=0;i<3;i++){var e=entries.GetArrayElementAtIndex(i);e.FindPropertyRelative("mapId").intValue=(int)ids[i];e.FindPropertyRelative("prefab").objectReferenceValue=prefabs[i];} so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(registry);
        }

        private static void ConfigureCatalog()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<CollectionCatalog>(Root+"/Data/CollectionCatalog.asset"); var so=new SerializedObject(catalog); var stages=so.FindProperty("stages"); stages.arraySize=3; var ids=new[]{"grey-strawberries","cafe-wall","stepping-feet"}; var names=new[]{"Grey Strawberries","Café Wall","Stepping Feet Illusion"};
            for(var i=0;i<3;i++){var e=stages.GetArrayElementAtIndex(i);e.FindPropertyRelative("stageId").stringValue=ids[i];e.FindPropertyRelative("displayName").stringValue=names[i];e.FindPropertyRelative("unscored").boolValue=i==0;} so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(catalog);
        }

        private static void EnsureLobbyState()
        {
            var scene=EditorSceneManager.OpenScene(Root+"/Scenes/Lobby.unity"); var host=GameObject.Find("LobbyNetworkState"); if(host!=null&&host.GetComponent<StageQuestionNetworkState>()==null)host.AddComponent<StageQuestionNetworkState>(); EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureStrawberryImport()
        {
            ConfigureStrawberryTextureImport(StrawberryPath);
            ConfigureStrawberryTextureImport(StrawberryAfterPath);
        }

        private static void ConfigureStrawberryTextureImport(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter; if(importer==null){Debug.LogWarning($"[FINALDEMO] Missing Grey Strawberries texture at {path}; builder will use an obvious placeholder.");return;} importer.textureType=TextureImporterType.Default; importer.sRGBTexture=true; importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=false; importer.wrapMode=TextureWrapMode.Clamp; importer.filterMode=FilterMode.Bilinear; importer.SaveAndReimport();
        }

        private static Material StrawberryMaterial(string name, string texturePath)
        {
            var path=$"{StrawberryMaterialFolder}/{name}.mat"; var mat=AssetDatabase.LoadAssetAtPath<Material>(path); if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};AssetDatabase.CreateAsset(mat,path);} var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath); if(texture!=null){mat.mainTexture=texture;mat.color=Color.white;}else mat.color=new Color(1f,0f,1f); EditorUtility.SetDirty(mat); return mat;
        }

        private static GameObject RadialGrating(string name,Transform parent,float innerRadius,float outerRadius,int sectorCount,Material black,Material white)
        {
            var meshPath=Root+"/Data/SteppingFeetRadialGrating.asset"; var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(mesh==null){mesh=new Mesh{name="Stepping Feet Radial Grating"};AssetDatabase.CreateAsset(mesh,meshPath);} mesh.Clear();
            var vertices=new Vector3[sectorCount*4]; var normals=new Vector3[vertices.Length]; var uv=new Vector2[vertices.Length]; var blackTriangles=new List<int>(); var whiteTriangles=new List<int>();
            for(var i=0;i<sectorCount;i++)
            {
                var a0=i*Mathf.PI*2f/sectorCount; var a1=(i+1)*Mathf.PI*2f/sectorCount; var v=i*4;
                vertices[v]=new Vector3(Mathf.Cos(a0)*innerRadius,Mathf.Sin(a0)*innerRadius,0); vertices[v+1]=new Vector3(Mathf.Cos(a0)*outerRadius,Mathf.Sin(a0)*outerRadius,0);
                vertices[v+2]=new Vector3(Mathf.Cos(a1)*outerRadius,Mathf.Sin(a1)*outerRadius,0); vertices[v+3]=new Vector3(Mathf.Cos(a1)*innerRadius,Mathf.Sin(a1)*innerRadius,0);
                for(var n=0;n<4;n++){normals[v+n]=Vector3.forward;uv[v+n]=new Vector2(vertices[v+n].x/outerRadius*.5f+.5f,vertices[v+n].y/outerRadius*.5f+.5f);}
                var triangles=i%2==0?blackTriangles:whiteTriangles; triangles.Add(v);triangles.Add(v+1);triangles.Add(v+2);triangles.Add(v);triangles.Add(v+2);triangles.Add(v+3);
            }
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.subMeshCount=2;mesh.SetTriangles(blackTriangles,0);mesh.SetTriangles(whiteTriangles,1);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(0,0,.02f);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterials=new[]{black,white};return go;
        }

        private static Transform Marker(string name,Transform parent,Vector3 position){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go.transform;}
        private static GameObject Cube(string name,Transform parent,Vector3 position,Vector3 scale,Material material,bool collider=true){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;if(!collider)Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
        private static TextMeshPro Sign(string text,Transform parent,Vector3 position,float size,bool flip=true){var go=new GameObject("Facility Sign",typeof(TextMeshPro));go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=flip?Quaternion.Euler(0,180,0):Quaternion.identity;var tmp=go.GetComponent<TextMeshPro>();tmp.text=text;tmp.fontSize=size;tmp.alignment=TextAlignmentOptions.Center;tmp.color=Color.white;return tmp;}
        private static Material Mat(string name,Color color,bool unlit){var path=$"{MaterialFolder}/{name}.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.color=color;EditorUtility.SetDirty(mat);return mat;}
        private static void EnsureFolder(string path){var parts=path.Split('/');var current=parts[0];for(var i=1;i<parts.Length;i++){var next=current+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,parts[i]);current=next;}}
        private static void Set(Object target,string property,Object value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        private static void Set(Object target,string property,MapId value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.intValue=(int)value;so.ApplyModifiedPropertiesWithoutUndo();}
        private static void Set(Object target,string property,float value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.floatValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        private static void Set(Object target,string property,int value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.intValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        private static void Set(Object target,string property,Vector2 value){var so=new SerializedObject(target);var p=so.FindProperty(property);if(p==null)throw new System.Exception($"Missing {property} on {target}");p.vector2Value=value;so.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif
