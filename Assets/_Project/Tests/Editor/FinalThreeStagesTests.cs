using System.Linq;
using IllusionGame.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.Editor
{
    public sealed class FinalThreeStagesTests
    {
        [TestCase(-3, false)] [TestCase(-1, false)] [TestCase(0, true)] [TestCase(1, false)] [TestCase(3, false)]
        public void Poggendorff_UsesExactIntegerSnapScoring(int snap, bool correct) =>
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(snap, StageQuestionNetworkState.PoggendorffCorrectSnap), Is.EqualTo(correct));

        [Test]
        public void Poggendorff_PrefabHasPrivateDiscreteControllerAndRevealParts()
        {
            WithPrefab("Assets/_Project/Prefabs/Maps/Poggendorff.prefab", root =>
            {
                var module = root.GetComponent<MapModule>();
                Assert.That(module.MapId, Is.EqualTo(MapId.Poggendorff));
                Assert.That(module.QuestionData.interactionType, Is.EqualTo(StageInteractionType.SizeAdjustment));
                Assert.That(module.QuestionData.minimumNumericAnswer, Is.EqualTo(-3));
                Assert.That(module.QuestionData.maximumNumericAnswer, Is.EqualTo(3));
                var experiment = root.transform.Find("Stage Area/PoggendorffExperiment");
                Assert.That(root.transform.Find("Stage Area/CafeWallExperiment"), Is.Null);
                Assert.That(experiment.GetComponent<PoggendorffExperiment>(), Is.AssignableTo<IDiscreteAdjustmentExperiment>());
                Assert.That(experiment.Find("Occluder"), Is.Not.Null);
                Assert.That(experiment.Find("Left Adjustable Segment"), Is.Not.Null);
                Assert.That(experiment.Find("Right Fixed Segment"), Is.Not.Null);
                Assert.That(experiment.Find("True Continuation"), Is.Not.Null);
                Assert.That(experiment.GetComponentsInChildren<SphereCollider>(true), Is.Empty);
                Assert.That(experiment.localPosition.y, Is.EqualTo(2.5f).Within(.001f));
                var left = experiment.Find("Left Adjustable Segment");
                var right = experiment.Find("Right Fixed Segment");
                var continuation = experiment.Find("True Continuation");
                Assert.That(left.localEulerAngles.z, Is.EqualTo(60f).Within(.01f));
                Assert.That(right.localEulerAngles.z, Is.EqualTo(60f).Within(.01f));
                Assert.That(continuation.localEulerAngles.z, Is.EqualTo(60f).Within(.01f));
                Assert.That(left.localScale.y, Is.EqualTo(.128f).Within(.0001f));
                Assert.That(right.localScale.y, Is.EqualTo(.128f).Within(.0001f));
                Assert.That(continuation.localScale.y, Is.EqualTo(.128f).Within(.0001f));
                Assert.That(left.GetComponent<MeshRenderer>().sharedMaterial.name, Is.EqualTo("PoggendorffBlack"));
                Assert.That(right.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(left.GetComponent<MeshRenderer>().sharedMaterial));
                var halfOccluder = experiment.Find("Occluder").localScale.x * .5f;
                Assert.That(left.localPosition.x + left.localScale.x * .5f * Mathf.Cos(Mathf.Deg2Rad * 60f), Is.EqualTo(-halfOccluder).Within(.001f));
                Assert.That(right.localPosition.x - right.localScale.x * .5f * Mathf.Cos(Mathf.Deg2Rad * 60f), Is.EqualTo(halfOccluder).Within(.001f));
            });
        }

        [Test]
        public void Shepard_PrefabUsesTwoUnscaledCopiesAndSameDifferentAnswer()
        {
            WithPrefab("Assets/_Project/Prefabs/Maps/ShepardTables.prefab", root =>
            {
                var module = root.GetComponent<MapModule>();
                Assert.That(module.MapId, Is.EqualTo(MapId.ShepardTables));
                Assert.That(module.QuestionData.firstLabel, Is.EqualTo("같다"));
                Assert.That(module.QuestionData.equalLabel, Is.EqualTo("다르다"));
                Assert.That(module.QuestionData.correctAnswer, Is.EqualTo(AnswerType.First));
                var experiment = root.transform.Find("Stage Area/ShepardTablesExperiment");
                var left = experiment.Find("Left Table/Tabletop"); var right = experiment.Find("Right Table/Tabletop");
                Assert.That(experiment.GetComponent<ShepardTablesExperiment>(), Is.Not.Null);
                Assert.That(left.localScale, Is.EqualTo(right.localScale));
                Assert.That(left.localScale, Is.EqualTo(Vector3.one));
                Assert.That(left.gameObject.activeSelf, Is.True); Assert.That(right.gameObject.activeSelf, Is.True);
                Assert.That(left.GetComponent<MeshRenderer>().enabled, Is.True); Assert.That(right.GetComponent<MeshRenderer>().enabled, Is.True);
                Assert.That(experiment.Find("Left Table/Legs").childCount, Is.EqualTo(4));
                Assert.That(experiment.Find("Right Table/Legs").childCount, Is.EqualTo(4));
                Assert.That(experiment.Find("Left Table").localPosition.x, Is.EqualTo(-2.25f).Within(.001f));
                Assert.That(experiment.Find("Right Table").localPosition.x, Is.EqualTo(2.25f).Within(.001f));
                Assert.That(left.localEulerAngles.z, Is.EqualTo(90f).Within(.01f));
                Assert.That(right.localEulerAngles.z, Is.EqualTo(0f).Within(.01f));
                Assert.That(left.GetComponent<MeshFilter>(), Is.Not.Null);
                Assert.That(right.GetComponent<MeshFilter>(), Is.Not.Null);
            });
        }

        [Test]
        public void Registry_HasEightFixedStagesAndSteppingFeetLast()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var ids = Enumerable.Range(0, registry.SequenceCount).Select(registry.GetMapAtSequence).ToArray();
            CollectionAssert.AreEqual(new[] { MapId.GreyStrawberries, MapId.CafeWall, MapId.Ebbinghaus, MapId.VerticalHorizontal, MapId.Hering, MapId.Poggendorff, MapId.ShepardTables, MapId.SteppingFeet }, ids);
            Assert.That(registry.IsFinalSequence(7), Is.True);
        }

        private static void WithPrefab(string path, System.Action<GameObject> assertion)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { assertion(root); } finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
