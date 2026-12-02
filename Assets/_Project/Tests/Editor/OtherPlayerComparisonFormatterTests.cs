using System.Collections.Generic;
using IllusionGame.Map;
using IllusionGame.UI;
using NUnit.Framework;

namespace IllusionGame.Tests.Editor
{
    public sealed class OtherPlayerComparisonFormatterTests
    {
        [Test]
        public void CategoricalComparison_ExcludesEachLocalLogicalPlayer()
        {
            var data = ChoiceData("직선", "곡선");
            var players = new List<StagePlayerSnapshot>
            {
                Player(10, 0, true, 0),
                Player(20, 1, true, 1),
                Player(30, 2, true, 1)
            };

            Assert.That(OtherPlayerComparisonFormatter.Build("hering", data, 10, players, 0),
                Is.EqualTo("다른 플레이어: 곡선 2명"));
            Assert.That(OtherPlayerComparisonFormatter.Build("hering", data, 20, players, 0),
                Is.EqualTo("다른 플레이어: 직선 1명 · 곡선 1명"));
        }

        [Test]
        public void VerticalHorizontal_UsesAuthoritativeTargetAndExcludesNoAnswerAndLocal()
        {
            var players = new List<StagePlayerSnapshot>
            {
                Player(1, 0, true, numeric: 70),
                Player(2, 1, true, numeric: 110),
                Player(3, 2, true, numeric: 120),
                Player(4, 3, false, numeric: 0)
            };

            Assert.That(OtherPlayerComparisonFormatter.Build("vertical-horizontal", new StageQuestionData(), 1, players, 100),
                Is.EqualTo("다른 플레이어들은 평균적으로 세로선을 정답보다 15% 더 길게 맞췄습니다."));
        }

        [Test]
        public void NumericComparison_HidesWhenNoOtherPlayerSubmitted()
        {
            var players = new List<StagePlayerSnapshot>
            {
                Player(1, 0, true, numeric: 4),
                Player(2, 1, false)
            };

            Assert.That(OtherPlayerComparisonFormatter.Build("cafe-wall", new StageQuestionData(), 1, players, 0), Is.Empty);
        }

        [Test]
        public void AllEightStages_ProduceTheExpectedAggregateKind()
        {
            var categorical = new List<StagePlayerSnapshot>
            {
                Player(1, 0, true, 0), Player(2, 1, true, 1)
            };
            var numeric = new List<StagePlayerSnapshot>
            {
                Player(1, 0, true, numeric: 50), Player(2, 1, true, numeric: 55)
            };
            var palette = new StageQuestionData { paletteLabels = new[] { "Red", "Gray" } };

            Assert.That(OtherPlayerComparisonFormatter.Build("grey-strawberries", palette, 1, categorical, 1), Is.EqualTo("다른 플레이어: 회색 1명"));
            Assert.That(OtherPlayerComparisonFormatter.Build("cafe-wall", new StageQuestionData(), 1, numeric, 0), Does.Contain("+55.0°"));
            Assert.That(OtherPlayerComparisonFormatter.Build("ebbinghaus", new StageQuestionData(), 1, numeric, 50), Does.Contain("10% 크게"));
            Assert.That(OtherPlayerComparisonFormatter.Build("vertical-horizontal", new StageQuestionData(), 1, numeric, 50), Does.Contain("10% 더 길게"));
            Assert.That(OtherPlayerComparisonFormatter.Build("hering", ChoiceData("직선", "곡선"), 1, categorical, 0), Is.EqualTo("다른 플레이어: 곡선 1명"));
            Assert.That(OtherPlayerComparisonFormatter.Build("poggendorff", new StageQuestionData(), 1, numeric, 54), Does.Contain("1칸 위"));
            Assert.That(OtherPlayerComparisonFormatter.Build("shepard-tables", ChoiceData("같다", "다르다"), 1, categorical, 0), Is.EqualTo("다른 플레이어: 다르다 1명"));
            Assert.That(OtherPlayerComparisonFormatter.Build("stepping-feet", ChoiceData("일정한 속도", "멈췄다가 움직인다"), 1, categorical, 0), Is.EqualTo("다른 플레이어: 멈췄다가 움직인다 1명"));
        }

        private static StageQuestionData ChoiceData(string first, string second) => new()
        {
            choiceCount = 2,
            firstLabel = first,
            equalLabel = second
        };

        private static StagePlayerSnapshot Player(int sessionOrder, ulong clientId, bool submitted,
            int answer = -1, float numeric = 0f) => new()
        {
            SessionOrder = sessionOrder,
            ClientId = clientId,
            Submitted = submitted,
            Answer = answer,
            NumericAnswer = numeric
        };
    }
}
