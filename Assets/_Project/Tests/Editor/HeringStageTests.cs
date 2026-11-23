using System.Linq;
using IllusionGame.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.Editor
{
    public sealed class HeringStageTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Maps/Hering.prefab";

        [Test]
        public void Prefab_HasCorrectIdentityQuestionAndTwoAnswers()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var module = root.GetComponent<MapModule>();
                Assert.That(module.MapId, Is.EqualTo(MapId.Hering));
                Assert.That(module.QuestionData.stageId, Is.EqualTo("hering"));
                Assert.That(module.QuestionData.question, Is.EqualTo("가운데 두 선은 직선일까요, 곡선일까요?"));
                Assert.That(module.QuestionData.choiceCount, Is.EqualTo(2));
                Assert.That(module.QuestionData.firstLabel, Is.EqualTo("직선"));
                Assert.That(module.QuestionData.equalLabel, Is.EqualTo("곡선"));
                Assert.That(module.QuestionData.correctAnswer, Is.EqualTo(AnswerType.First));
                Assert.That(module.QuestionData.scored, Is.True);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Visual_HasRadialsAndTwoUnchangedParallelStraightLinesAtEyeHeight()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Assert.That(root.transform.Find("Stage Area/CafeWallExperiment"), Is.Null);
                var experiment = root.transform.Find("Stage Area/HeringExperiment");
                Assert.That(experiment, Is.Not.Null);
                var controller = experiment.GetComponent<HeringExperiment>();
                Assert.That(controller, Is.Not.Null);
                var radials = experiment.Find("Radial Lines");
                Assert.That(radials.childCount, Is.EqualTo(24));
                Assert.That(radials.Cast<Transform>().All(line => line.GetComponent<MeshFilter>().sharedMesh != null), Is.True);

                var left = experiment.Find("Center Line Left");
                var right = experiment.Find("Center Line Right");
                Assert.That(left.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(right.GetComponent<MeshFilter>().sharedMesh));
                Assert.That(left.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(right.GetComponent<MeshRenderer>().sharedMaterial));
                Assert.That(left.localRotation, Is.EqualTo(right.localRotation));
                Assert.That(left.localScale, Is.EqualTo(right.localScale));
                Assert.That(left.localPosition.y, Is.EqualTo(right.localPosition.y));
                Assert.That(left.localPosition.z, Is.EqualTo(right.localPosition.z));
                Assert.That(left.position.y, Is.EqualTo(1.65f).Within(0.001f));
                Assert.That(Vector3.Dot(left.right.normalized, right.right.normalized), Is.GreaterThan(0.9999f));
                Assert.That(controller.RadialLines.transform, Is.SameAs(radials));
                Assert.That(controller.CenterLineLeft, Is.SameAs(left));
                Assert.That(controller.CenterLineRight, Is.SameAs(right));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Registry_OrderKeepsHeringBeforeFinalSteppingFeet()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>("Assets/_Project/Data/MapRegistry.asset");
            var ids = Enumerable.Range(0, registry.SequenceCount).Select(registry.GetMapAtSequence).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                MapId.GreyStrawberries, MapId.CafeWall, MapId.Ebbinghaus,
                MapId.VerticalHorizontal, MapId.Hering, MapId.Poggendorff,
                MapId.ShepardTables, MapId.SteppingFeet
            }, ids);
            Assert.That(registry.IsFinalSequence(registry.SequenceCount - 1), Is.True);
        }

        [Test]
        public void Reveal_HidesOnlyRadialRoot()
        {
            Assert.That(HeringExperiment.ShouldShowRadials(StageState.Question), Is.True);
            Assert.That(HeringExperiment.ShouldShowRadials(StageState.Reveal), Is.False);
            Assert.That(HeringExperiment.ShouldShowRadials(StageState.Completed), Is.False);
        }
    }
}
