using System.Linq;
using IllusionGame.Core;
using IllusionGame.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IllusionGame.Tests.Editor
{
    public sealed class CollectionProgressTests
    {
        private const string CatalogPath = "Assets/_Project/Data/CollectionCatalog.asset";

        [Test]
        public void CatalogContainsExactlyTheEightPlayableStagesInCanonicalOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CollectionCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            CollectionAssert.AreEqual(new[]
            {
                MapId.GreyStrawberries, MapId.CafeWall, MapId.Ebbinghaus, MapId.VerticalHorizontal,
                MapId.Hering, MapId.Poggendorff, MapId.ShepardTables, MapId.SteppingFeet
            }, catalog.stages.Select(stage => stage.mapId));
            Assert.That(catalog.stages.Select(stage => stage.mapId).Distinct().Count(), Is.EqualTo(8));
        }

        [Test]
        public void ProgressOnlyMovesFromUnknownToDiscoveredToCleared()
        {
            var data = new CollectionData();
            var record = data.GetOrCreate(MapId.CafeWall, "cafe-wall");
            Assert.That(record.discovered, Is.False);
            Assert.That(record.cleared, Is.False);

            record.discovered = true;
            record.Normalize(MapId.CafeWall);
            Assert.That(record.discovered, Is.True);
            Assert.That(record.cleared, Is.False);

            record.cleared |= true;
            record.Normalize(MapId.CafeWall);
            record.cleared |= false;
            record.Normalize(MapId.CafeWall);
            Assert.That(record.cleared, Is.True);
        }

        [Test]
        public void VersionOneStringIdentityMigratesToStableMapIdAndSurvivesJsonRoundTrip()
        {
            var oldData = new CollectionData();
            oldData.stages.Add(new CollectionStageRecord("hering") { played = true, correct = true });
            var migrated = oldData.GetOrCreate(MapId.Hering, "hering");
            Assert.That(migrated.mapId, Is.EqualTo((int)MapId.Hering));
            Assert.That(migrated.discovered, Is.True);
            Assert.That(migrated.cleared, Is.True);

            var reloaded = JsonUtility.FromJson<CollectionData>(JsonUtility.ToJson(oldData));
            var persisted = reloaded.GetOrCreate(MapId.Hering, "hering");
            Assert.That(persisted.discovered, Is.True);
            Assert.That(persisted.cleared, Is.True);
        }

        [Test]
        public void MissingFutureStageDefaultsToUndiscovered()
        {
            var data = new CollectionData();
            data.GetOrCreate(MapId.GreyStrawberries, "grey-strawberries").discovered = true;
            var future = data.GetOrCreate(MapId.Poggendorff, "poggendorff");
            Assert.That(future.discovered, Is.False);
            Assert.That(future.cleared, Is.False);
        }
    }
}
