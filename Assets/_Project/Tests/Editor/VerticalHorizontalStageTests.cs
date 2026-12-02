using System.Linq;
using IllusionGame.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.Editor
{
    public sealed class VerticalHorizontalStageTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Maps/VerticalHorizontal.prefab";

        [TestCase(118, true)]
        [TestCase(115, false)]
        [TestCase(121, false)]
        public void ExactMatchScoring_IsIntegerOnly(int answer, bool expected)
        {
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(answer, 118), Is.EqualTo(expected));
        }

        [Test]
        public void LogicalConfigurationAndVisualMappingMatchSpecification()
        {
            Assert.That(VerticalHorizontalExperiment.StartingLength, Is.EqualTo(70));
            Assert.That(VerticalHorizontalExperiment.AdjustmentStep, Is.EqualTo(3));
            Assert.That(VerticalHorizontalExperiment.MinimumLength, Is.EqualTo(70));
            Assert.That(VerticalHorizontalExperiment.MaximumLength, Is.EqualTo(130));
            Assert.That(VerticalHorizontalExperiment.TargetMinimum, Is.EqualTo(100));
            Assert.That(VerticalHorizontalExperiment.TargetMaximum, Is.EqualTo(130));
            Assert.That(VerticalHorizontalExperiment.MetersPerLengthUnit, Is.EqualTo(0.013f));
            var values = new[] { 70, 100, 130 }.Select(VerticalHorizontalExperiment.LengthToMeters).ToArray();
            for (var i = 1; i < values.Length; i++) Assert.That(values[i], Is.GreaterThan(values[i - 1]));
            Assert.That(VerticalHorizontalExperiment.LengthToMeters(130), Is.EqualTo(1.69f).Within(0.0001f));
        }

        [Test]
        public void ReachableTargetsAreDerivedFromStartingLengthAndStep()
        {
            var count = VerticalHorizontalExperiment.ReachableValueCountInRange(
                VerticalHorizontalExperiment.TargetMinimum, VerticalHorizontalExperiment.TargetMaximum);
            var values = Enumerable.Range(0, count)
                .Select(i => VerticalHorizontalExperiment.ReachableValueAtIndex(
                    VerticalHorizontalExperiment.TargetMinimum, VerticalHorizontalExperiment.TargetMaximum, i))
                .ToArray();

            Assert.That(values, Is.EqualTo(new[] { 100, 103, 106, 109, 112, 115, 118, 121, 124, 127, 130 }));
            foreach (var value in values)
                Assert.That(VerticalHorizontalExperiment.IsReachableFromStart(value), Is.True);
        }

        [Test]
        public void AdjustmentChangesByThreeAndClampsAtBounds()
        {
            Assert.That(VerticalHorizontalExperiment.StepValue(70, 1), Is.EqualTo(73));
            Assert.That(VerticalHorizontalExperiment.StepValue(73, 1), Is.EqualTo(76));
            Assert.That(VerticalHorizontalExperiment.StepValue(76, -1), Is.EqualTo(73));
            Assert.That(VerticalHorizontalExperiment.StepValue(70, -1), Is.EqualTo(70));
            Assert.That(VerticalHorizontalExperiment.StepValue(127, 1), Is.EqualTo(130));
            Assert.That(VerticalHorizontalExperiment.StepValue(130, 1), Is.EqualTo(130));
        }

        [TestCase(70)]
        [TestCase(100)]
        [TestCase(130)]
        public void VerticalBottomEndpointRemainsAnchoredWhileTopMoves(int value)
        {
            var junction = new Vector3(0f, 0.885f, -3.85f);
            var length = VerticalHorizontalExperiment.LengthToMeters(value);
            var center = VerticalHorizontalExperiment.AnchoredVerticalCenter(junction, length);
            var topEndpoint = center + Vector3.up * (length * 0.5f);
            var bottomEndpoint = center - Vector3.up * (length * 0.5f);

            Assert.That(Vector3.Distance(bottomEndpoint, junction), Is.LessThan(0.0001f));
            Assert.That(topEndpoint.y, Is.EqualTo(junction.y + length).Within(0.0001f));
        }

        [Test]
        public void Prefab_HasIndependentIdentityAndFlatExperiment()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var module = root.GetComponent<MapModule>();
                Assert.That(module.MapId, Is.EqualTo(MapId.VerticalHorizontal));
                Assert.That(module.QuestionData.interactionType, Is.EqualTo(StageInteractionType.SizeAdjustment));
                Assert.That(module.QuestionData.minimumNumericAnswer, Is.EqualTo(70));
                Assert.That(module.QuestionData.maximumNumericAnswer, Is.EqualTo(130));
                Assert.That(module.QuestionData.correctNumericAnswer, Is.EqualTo(0));
                Assert.That(root.transform.Find("Stage Area/CafeWallExperiment"), Is.Null);
                var experiment = root.transform.Find("Stage Area/VerticalHorizontalExperiment");
                Assert.That(experiment, Is.Not.Null);
                Assert.That(experiment.GetComponent<VerticalHorizontalExperiment>(), Is.Not.Null);
                var horizontal = experiment.Find("Horizontal Line");
                var vertical = experiment.Find("Vertical Line");
                Assert.That(horizontal, Is.Not.Null);
                Assert.That(vertical, Is.Not.Null);
                Assert.That(horizontal.position.y, Is.EqualTo(1.65f).Within(0.001f));
                Assert.That(horizontal.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(vertical.GetComponent<MeshRenderer>().sharedMaterial));
                Assert.That(horizontal.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                Assert.That(vertical.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                Assert.That(horizontal.GetComponent<MeshRenderer>().enabled, Is.True);
                Assert.That(vertical.GetComponent<MeshRenderer>().enabled, Is.True);
                var visibleNormal = horizontal.TransformDirection(horizontal.GetComponent<MeshFilter>().sharedMesh.normals[0]);
                Assert.That(Vector3.Dot(visibleNormal.normalized, experiment.forward), Is.GreaterThan(0.99f));
                Assert.That(horizontal.GetComponent<SphereCollider>(), Is.Null);
                Assert.That(vertical.GetComponent<SphereCollider>(), Is.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Registry_ContainsExactlyEightPlayableStages()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var ids = Enumerable.Range(0, registry.SequenceCount).Select(registry.GetMapAtSequence).ToArray();
            Assert.That(MapRegistry.IsCompletePlayableSet(ids), Is.True);
        }
    }
}
