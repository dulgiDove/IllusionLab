using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IllusionGame.Map;
using UnityEngine;

namespace IllusionGame.UI
{
    public static class OtherPlayerComparisonFormatter
    {
        public static string Build(string stageId, StageQuestionData data, int localSessionOrder,
            IReadOnlyList<StagePlayerSnapshot> players, int authoritativeTarget)
        {
            var others = players.Where(player => player.SessionOrder != localSessionOrder).ToArray();
            if (others.Length == 0) return string.Empty;

            return stageId switch
            {
                "grey-strawberries" => BuildCategorical(data, others, true),
                "hering" or "shepard-tables" or "stepping-feet" => BuildCategorical(data, others, false),
                "cafe-wall" => BuildCafeWall(others),
                "ebbinghaus" => BuildPercentage(others, authoritativeTarget,
                    "다른 플레이어들은 평균적으로 정답보다 {0}% 작게 맞췄습니다.",
                    "다른 플레이어들은 평균적으로 정답보다 {0}% 크게 맞췄습니다.",
                    "다른 플레이어들은 평균적으로 정답 크기에 가깝게 맞췄습니다."),
                "vertical-horizontal" => BuildPercentage(others, authoritativeTarget,
                    "다른 플레이어들은 평균적으로 세로선을 정답보다 {0}% 더 짧게 맞췄습니다.",
                    "다른 플레이어들은 평균적으로 세로선을 정답보다 {0}% 더 길게 맞췄습니다.",
                    "다른 플레이어들은 평균적으로 정답 길이에 가깝게 맞췄습니다."),
                "poggendorff" => BuildPoggendorff(others, authoritativeTarget),
                _ => string.Empty
            };
        }

        private static string BuildCategorical(StageQuestionData data, StagePlayerSnapshot[] others, bool palette)
        {
            var parts = new List<string>();
            var categoryCount = palette ? data.paletteLabels?.Length ?? 0 : Mathf.Clamp(data.choiceCount, 2, 3);
            for (var answer = 0; answer < categoryCount; answer++)
            {
                var count = others.Count(player => player.Submitted && player.Answer == answer);
                if (count == 0) continue;
                var label = palette ? KoreanPaletteLabel(data.PaletteLabel(answer)) : data.LabelFor((AnswerType)answer);
                parts.Add($"{label} {count}명");
            }

            var noAnswerCount = others.Count(player => !player.Submitted);
            if (noAnswerCount > 0) parts.Add($"미응답 {noAnswerCount}명");
            return parts.Count == 0 ? string.Empty : $"다른 플레이어: {string.Join(" · ", parts)}";
        }

        private static string BuildCafeWall(StagePlayerSnapshot[] others)
        {
            var submitted = others.Where(player => player.Submitted).ToArray();
            if (submitted.Length == 0) return string.Empty;
            var average = submitted.Average(player => player.NumericAnswer);
            return $"다른 플레이어의 평균 추정 기울기: {average.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture)}°";
        }

        private static string BuildPercentage(StagePlayerSnapshot[] others, int target,
            string smaller, string larger, string approximatelyEqual)
        {
            var submitted = others.Where(player => player.Submitted).ToArray();
            if (submitted.Length == 0 || target == 0) return string.Empty;
            var average = submitted.Average(player => player.NumericAnswer);
            var differencePercent = (average - target) / target * 100f;
            var roundedMagnitude = Mathf.RoundToInt(Mathf.Abs(differencePercent));
            if (roundedMagnitude == 0) return approximatelyEqual;
            return string.Format(CultureInfo.InvariantCulture,
                differencePercent < 0f ? smaller : larger, roundedMagnitude);
        }

        private static string BuildPoggendorff(StagePlayerSnapshot[] others, int target)
        {
            var submitted = others.Where(player => player.Submitted).ToArray();
            if (submitted.Length == 0) return string.Empty;
            var averageDifference = submitted.Average(player => player.NumericAnswer - target);
            if (Mathf.Abs(averageDifference) < .05f)
                return "다른 플레이어들은 평균적으로 정답 위치에 가깝게 맞췄습니다.";
            var magnitude = Mathf.Abs(averageDifference).ToString("0.#", CultureInfo.InvariantCulture);
            return averageDifference > 0f
                ? $"다른 플레이어들은 평균적으로 정답보다 {magnitude}칸 위에 맞췄습니다."
                : $"다른 플레이어들은 평균적으로 정답보다 {magnitude}칸 아래에 맞췄습니다.";
        }

        private static string KoreanPaletteLabel(string label) => label switch
        {
            "Red" => "빨강",
            "Pink" => "분홍",
            "Orange" => "주황",
            "Gray" or "Grey" => "회색",
            "Purple" => "보라",
            "Blue" => "파랑",
            _ => label
        };
    }
}
