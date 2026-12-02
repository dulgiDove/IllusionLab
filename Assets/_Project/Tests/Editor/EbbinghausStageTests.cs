using IllusionGame.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.EditMode
{
    public sealed class EbbinghausStageTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Maps/Ebbinghaus.prefab";
        private const string RegistryPath = "Assets/_Project/Data/MapRegistry.asset";

        [TestCase(50, 50, true)]
        [TestCase(49, 50, false)]
        [TestCase(51, 50, false)]
        public void ExactSizeMatchUsesIntegerEquality(int answer, int target, bool expected)
        {
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(answer, target), Is.EqualTo(expected));
        }

        [Test]
        public void SizeMappingIsLinearAndUsesIntegerUnits()
        {
            Assert.That(EbbinghausExperiment.SizeToDiameter(10), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(EbbinghausExperiment.SizeToDiameter(50), Is.EqualTo(1.25f).Within(0.0001f));
            Assert.That(EbbinghausExperiment.SizeToDiameter(51) - EbbinghausExperiment.SizeToDiameter(50),
                Is.EqualTo(EbbinghausExperiment.MetersPerSizeUnit).Within(0.0001f));
        }

        [Test]
        public void AuthoritativeConfigurationRangesMatchTheStageSpecification()
        {
            Assert.That(EbbinghausExperiment.MinimumCenterSize, Is.EqualTo(10));
            Assert.That(EbbinghausExperiment.MaximumCenterSize, Is.EqualTo(60));
            Assert.That(EbbinghausExperiment.AdjustmentStep, Is.EqualTo(3));
            Assert.That(StageQuestionNetworkState.EbbinghausRightCenterMinimum, Is.EqualTo(40));
            Assert.That(StageQuestionNetworkState.EbbinghausRightCenterMaximum, Is.EqualTo(60));
            Assert.That(StageQuestionNetworkState.EbbinghausRightSurroundingMinimum, Is.EqualTo(20));
            Assert.That(StageQuestionNetworkState.EbbinghausRightSurroundingMaximum, Is.EqualTo(30));
            Assert.That(StageQuestionNetworkState.EbbinghausLeftSurroundingMinimum, Is.EqualTo(70));
            Assert.That(StageQuestionNetworkState.EbbinghausLeftSurroundingMaximum, Is.EqualTo(80));
        }

        [Test]
        public void ReachableTargetsAreDerivedFromStartStepAndTargetRange()
        {
            var minimum = StageQuestionNetworkState.EbbinghausRightCenterMinimum;
            var maximum = StageQuestionNetworkState.EbbinghausRightCenterMaximum;
            var count = EbbinghausExperiment.ReachableValueCountInRange(minimum, maximum);
            var values = new int[count];
            for (var i = 0; i < count; i++)
                values[i] = EbbinghausExperiment.ReachableValueAtIndex(minimum, maximum, i);

            Assert.That(values, Is.EqualTo(new[] { 40, 43, 46, 49, 52, 55, 58 }));
            foreach (var value in values)
                Assert.That(EbbinghausExperiment.IsReachableFromStart(value), Is.True);
        }

        [Test]
        public void OneAdjustmentInputChangesByThreeAndClampsToReachableBounds()
        {
            Assert.That(EbbinghausExperiment.StepValue(10, 1), Is.EqualTo(13));
            Assert.That(EbbinghausExperiment.StepValue(49, -1), Is.EqualTo(46));
            Assert.That(EbbinghausExperiment.StepValue(55, 1), Is.EqualTo(58));
            Assert.That(EbbinghausExperiment.StepValue(58, 1), Is.EqualTo(58));
            Assert.That(EbbinghausExperiment.StepValue(10, -1), Is.EqualTo(10));
        }

        [Test]
        public void ExactScoringRejectsOneAdjustmentStepAway()
        {
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(49, 49), Is.True);
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(46, 49), Is.False);
            Assert.That(StageQuestionNetworkState.IsExactSizeMatch(52, 49), Is.False);
        }

        [Test]
        public void PrefabHasRequiredFlatCircleHierarchyAtEyeHeight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<MapModule>().MapId, Is.EqualTo(MapId.Ebbinghaus));

            var experiment = prefab.transform.Find("Stage Area/EbbinghausExperiment");
            Assert.That(experiment, Is.Not.Null);
            var left = experiment.Find("Left Module");
            var right = experiment.Find("Right Module");
            Assert.That(left, Is.Not.Null);
            Assert.That(right, Is.Not.Null);
            Assert.That(experiment.localPosition.y + left.localPosition.y, Is.EqualTo(1.65f).Within(0.001f));
            Assert.That(experiment.localPosition.y + right.localPosition.y, Is.EqualTo(1.65f).Within(0.001f));
            Assert.That(left.localPosition.y, Is.EqualTo(right.localPosition.y).Within(0.001f));

            AssertModule(left, "Adjustable Center Circle");
            AssertModule(right, "Fixed Center Circle");
        }

        [Test]
        public void RegistryContainsExactlyEightPlayableStages()
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapRegistry>(RegistryPath);
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.SequenceCount, Is.EqualTo(8));
            var ids = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, registry.SequenceCount), registry.GetMapAtSequence));
            Assert.That(MapRegistry.IsCompletePlayableSet(ids), Is.True);
        }

        private static void AssertModule(Transform module, string centerName)
        {
            var center = module.Find(centerName);
            var surrounding = module.Find("Surrounding Circles");
            Assert.That(center, Is.Not.Null);
            Assert.That(surrounding, Is.Not.Null);
            Assert.That(center.GetComponent<MeshFilter>(), Is.Not.Null);
            Assert.That(center.GetComponent<MeshRenderer>(), Is.Not.Null);
            Assert.That(center.GetComponent<SphereCollider>(), Is.Null);
            Assert.That(surrounding.childCount, Is.EqualTo(4));
            foreach (Transform circle in surrounding)
            {
                Assert.That(circle.GetComponent<MeshFilter>(), Is.Not.Null);
                Assert.That(circle.GetComponent<MeshRenderer>(), Is.Not.Null);
                Assert.That(circle.GetComponent<SphereCollider>(), Is.Null);
            }
        }
    }
}
