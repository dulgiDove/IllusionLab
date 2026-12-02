using IllusionGame.Map;
using NUnit.Framework;
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.Editor
{
    public sealed class FinalStageFlowTests
    {
        private const string SteppingFeetPath = "Assets/_Project/Prefabs/Maps/SteppingFeet.prefab";
        private const string FinalExitPath = "Assets/_Project/Prefabs/Maps/FinalExit_Portal.prefab";
        private const string WallExitPath = "Assets/_Project/Prefabs/Maps/FinalExit_WallButton.prefab";

        [Test]
        public void SteppingFeet_IsNormalStageWithoutEmbeddedEndGamePath()
        {
            var root = PrefabUtility.LoadPrefabContents(SteppingFeetPath);
            try
            {
                var module = root.GetComponent<MapModule>();
                Assert.That(module.MapId, Is.EqualTo(MapId.SteppingFeet));
                Assert.That(module.EnterPoint, Is.Not.Null);
                Assert.That(module.ExitPoint, Is.Not.Null);
                Assert.That(module.NextStageDoor, Is.Not.Null);
                Assert.That(root.transform.Find("Stage Area/SteppingFeetExperiment"), Is.Not.Null);
                Assert.That(root.transform.Find("Stage Area/EndGame Path"), Is.Null);
                Assert.That(root.GetComponentsInChildren<EndGameInteractable>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<EndGamePortalTrigger>(true), Is.Empty);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void FinalExitModule_IsIndependentNonPlayablePrefabWithPreservedEndingObjects()
        {
            var root = PrefabUtility.LoadPrefabContents(FinalExitPath);
            try
            {
                var module = root.GetComponent<FinalExitModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(root.GetComponent<MapModule>(), Is.Null);
                Assert.That(root.transform.Find("Portal Frame Left"), Is.Not.Null);
                Assert.That(root.transform.Find("Portal Frame Right"), Is.Not.Null);
                Assert.That(root.transform.Find("Portal Frame Top"), Is.Not.Null);
                Assert.That(root.transform.Find("EndGame Portal"), Is.Not.Null);
                Assert.That(root.transform.Find("EndGame Trigger")?.GetComponent<EndGamePortalTrigger>(), Is.Not.Null);
                Assert.That(root.transform.Find("EndGame Host Control")?.GetComponent<EndGameInteractable>(), Is.Not.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void FinalExitModule_IsNotInPlayableRegistry()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            for (var index = 0; index < registry.SequenceCount; index++)
                Assert.That(registry.GetPrefab(registry.GetMapAtSequence(index)).name, Is.Not.EqualTo("FinalExitModule"));
        }

        [Test]
        public void FinalExitPresentationsShareTheSameEndGameComponents()
        {
            var portal = PrefabUtility.LoadPrefabContents(FinalExitPath);
            var wall = PrefabUtility.LoadPrefabContents(WallExitPath);
            try
            {
                Assert.That(portal.GetComponent<FinalExitModule>(), Is.Not.Null);
                Assert.That(wall.GetComponent<FinalExitModule>(), Is.Not.Null);
                Assert.That(portal.GetComponentsInChildren<EndGameInteractable>(true), Has.Length.EqualTo(1));
                Assert.That(wall.GetComponentsInChildren<EndGameInteractable>(true), Has.Length.EqualTo(1));
                Assert.That(wall.GetComponentsInChildren<EndGamePortalTrigger>(true), Has.Length.EqualTo(1));
                Assert.That(wall.transform.Find("Portal Frame Left"), Is.Not.Null);
                Assert.That(wall.transform.Find("Portal Frame Right"), Is.Not.Null);
                Assert.That(wall.transform.Find("Portal Frame Top"), Is.Not.Null);
                Assert.That(wall.transform.Find("Final Portal Closed Door"), Is.Null);
                Assert.That(wall.transform.Find("Final Portal Open"), Is.Not.Null);
                Assert.That(wall.transform.Find("EndGame Trigger")?.gameObject.activeSelf, Is.False);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(portal);
                PrefabUtility.UnloadPrefabContents(wall);
            }
        }

        [Test]
        public void CafeControlCannotBypassTheSharedPortalOpenAndCrossingFlow()
        {
            Assert.That(typeof(MapTransitionNetworkState).GetMethod("RequestCompleteEndGame"), Is.Null);
            var wall = PrefabUtility.LoadPrefabContents(WallExitPath);
            try
            {
                var trigger = wall.GetComponentInChildren<EndGamePortalTrigger>(true);
                var serializedTrigger = new SerializedObject(trigger);
                Assert.That(serializedTrigger.FindProperty("portalVisual").objectReferenceValue, Is.Not.Null);
                var serializedModule = new SerializedObject(wall.GetComponent<FinalExitModule>());
                Assert.That(serializedModule.FindProperty("deactivateTriggerUntilOpen").boolValue, Is.True);
            }
            finally { PrefabUtility.UnloadPrefabContents(wall); }
        }

        [Test]
        public void EveryPlayableMapHasTheExpectedFinalExitAnchorAndPresentation()
        {
            var wallMaps = new[] { "CafeWall", "Ebbinghaus", "VerticalHorizontal", "Hering", "Poggendorff" };
            var portalMaps = new[] { "GreyStrawberries", "ShepardTables", "SteppingFeet" };
            AssertMapPresentation(wallMaps, FinalExitPresentationType.WallButton);
            AssertMapPresentation(portalMaps, FinalExitPresentationType.Portal);
        }

        private static void AssertMapPresentation(string[] names, FinalExitPresentationType expected)
        {
            foreach (var name in names)
            {
                var root = PrefabUtility.LoadPrefabContents($"Assets/_Project/Prefabs/Maps/{name}.prefab");
                try
                {
                    var module = root.GetComponent<MapModule>();
                    Assert.That(module.FinalExitAnchor, Is.Not.Null, name);
                    Assert.That(module.FinalExitAnchor.name, Is.EqualTo("FinalExitAnchor"), name);
                    Assert.That(module.FinalExitPresentation, Is.EqualTo(expected), name);
                    if (expected == FinalExitPresentationType.Portal)
                    {
                        Assert.That(module.FinalExitAnchor.localPosition, Is.EqualTo(new Vector3(-1.8f, 0f, -7f)), name);
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        [Test]
        public void RegistryContainsExactlyTheEightPlayableStages()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var ids = registry.GetPlayableMapIds();
            Assert.That(MapRegistry.IsCompletePlayableSet(ids), Is.True);
            CollectionAssert.DoesNotContain(ids, MapId.DeprecatedSchroderStaircase);
        }

        [Test]
        public void FisherYatesShuffleContainsEveryPlayableStageExactlyOnce()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var shuffled = MapTransitionNetworkState.CreateShuffledOrder(registry.GetPlayableMapIds(), new System.Random(8246));
            Assert.That(MapRegistry.IsCompletePlayableSet(shuffled), Is.True);
            Assert.That(shuffled.Distinct().Count(), Is.EqualTo(8));
            Assert.That(shuffled.Count, Is.EqualTo(8));
            TestContext.WriteLine($"Validated permutation: {string.Join(" -> ", shuffled)}");
        }

        [Test]
        public void SteppingFeetCanOccupyNonFinalAndFinalShufflePositions()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var positions = Enumerable.Range(0, 128)
                .Select(seed => MapTransitionNetworkState.CreateShuffledOrder(registry.GetPlayableMapIds(), new System.Random(seed)).ToList().IndexOf(MapId.SteppingFeet))
                .ToArray();
            Assert.That(positions.Any(position => position < 7), Is.True);
            Assert.That(positions.Any(position => position == 7), Is.True);
        }
    }
}
