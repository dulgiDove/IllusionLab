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

        [TestCase(50, true)]
        [TestCase(49, false)]
        [TestCase(51, false)]
        public void ExactMatchScoring_IsIntegerOnly(int answer, bool expected)
        {
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(answer, VerticalHorizontalExperiment.TargetLength), Is.EqualTo(expected));
        }

        [Test]
        public void LengthMapping_IsLinearAndOneUnitPerStep()
        {
            Assert.That(VerticalHorizontalExperiment.LengthToMeters(50), Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(VerticalHorizontalExperiment.LengthToMeters(21) - VerticalHorizontalExperiment.LengthToMeters(20), Is.EqualTo(0.03f).Within(0.0001f));
            var values = new[] { 20, 30, 40, 50, 60, 70 }.Select(VerticalHorizontalExperiment.LengthToMeters).ToArray();
            for (var i = 1; i < values.Length; i++) Assert.That(values[i], Is.GreaterThan(values[i - 1]));
            Assert.That(VerticalHorizontalExperiment.LengthToMeters(50), Is.EqualTo(VerticalHorizontalExperiment.LengthToMeters(VerticalHorizontalExperiment.TargetLength)));
        }

        [TestCase(20)]
        [TestCase(50)]
        [TestCase(70)]
        public void VerticalTopEndpoint_RemainsAnchoredWhileOnlyBottomMoves(int value)
        {
            var junction = new Vector3(0f, 0.885f, -3.85f);
            var length = VerticalHorizontalExperiment.LengthToMeters(value);
            var center = VerticalHorizontalExperiment.AnchoredVerticalCenter(junction, length);
            var topEndpoint = center + Vector3.up * (length * 0.5f);
            var bottomEndpoint = center - Vector3.up * (length * 0.5f);

            Assert.That(topEndpoint, Is.EqualTo(junction));
            Assert.That(bottomEndpoint.y, Is.EqualTo(junction.y - length).Within(0.0001f));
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
                Assert.That(module.QuestionData.minimumNumericAnswer, Is.EqualTo(20));
                Assert.That(module.QuestionData.maximumNumericAnswer, Is.EqualTo(70));
                Assert.That(module.QuestionData.correctNumericAnswer, Is.EqualTo(50));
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
        public void Registry_OrderKeepsSteppingFeetLast()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var ids = Enumerable.Range(0, registry.SequenceCount).Select(registry.GetMapAtSequence).ToArray();
            CollectionAssert.AreEqual(new[] { MapId.GreyStrawberries, MapId.CafeWall, MapId.Ebbinghaus, MapId.VerticalHorizontal, MapId.Hering, MapId.Poggendorff, MapId.ShepardTables, MapId.SteppingFeet }, ids);
        }
    }
}
