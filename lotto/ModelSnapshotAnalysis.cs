using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace lotto
{
    public static class ModelSnapshotAnalysis
    {
        // summary: topN 기반 통계(최근 lookbackDraws 회차와 비교)
        public static async Task<string> AnalyzeSnapshotAgainstRecentWinsAsync(int snapshotId, int lookbackDraws = 100, int topN = 6)
        {
            var snap = await MLModelPersistence.GetSnapshotAsync(snapshotId);
            if (snap == null) return "스냅샷이 없습니다.";

            if (string.IsNullOrWhiteSpace(snap.TopProbJson))
                return "스냅샷에 확률 요약(TopProbJson)이 없습니다. 저장 시 확률을 함께 저장하세요.";

            var numberProb = JsonConvert.DeserializeObject<Dictionary<int, float>>(snap.TopProbJson);
            if (numberProb == null) return "TopProbJson 파싱 실패.";

            var topNums = numberProb.OrderByDescending(kv => kv.Value).Take(topN).Select(kv => kv.Key).ToArray();

            using var ctx = new DatabaseContext();
            var recent = await ctx.LottoMaster
                .OrderByDescending(d => d.drwNo)
                .Take(lookbackDraws)
                .ToListAsync();

            if (recent.Count == 0) return "최근 당첨 기록이 없습니다.";

            // 통계: topNums와 각 회차의 교집합 크기 -> 평균 적중 수
            double hitSum = 0;
            var pairCounts = new Dictionary<(int, int), int>();
            int parityEvenCount = topNums.Count(n => n % 2 == 0);
            int parityOddCount = topNums.Length - parityEvenCount;

            foreach (var d in recent)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };

                // Array.IndexOf로 Contains 대체하여 형식/확장 모호성 제거
                int hits = topNums.Count(n => Array.IndexOf(nums, n) >= 0);
                hitSum += hits;

                // 페어 통계
                var t = topNums.Where(n => Array.IndexOf(nums, n) >= 0).ToArray();
                for (int i = 0; i < t.Length; i++)
                    for (int j = i + 1; j < t.Length; j++)
                    {
                        var a = Math.Min(t[i], t[j]);
                        var b = Math.Max(t[i], t[j]);
                        var key = (a, b);
                        if (!pairCounts.TryGetValue(key, out var cnt)) cnt = 0;
                        pairCounts[key] = cnt + 1;
                    }
            }

            double avgHits = hitSum / recent.Count;
            var topPairs = pairCounts.OrderByDescending(kv => kv.Value).Take(5).ToList();

            string report =
                $"스냅샷 ID: {snap.ID}\n" +
                $"생성일: {snap.CreatedAt:u}\n" +
                $"K={snap.K}, analysisCount={snap.AnalysisCount}\n" +
                $"데이터 시그니처(앞): {snap.DataSignature?.Split('|').Take(1).FirstOrDefault()}\n\n" +
                $"Top{topN} 번호: {string.Join(", ", topNums)} (짝/홀 = {parityEvenCount}/{parityOddCount})\n" +
                $"최근 {recent.Count}회 평균 Top{topN} 적중 수: {avgHits:F3}\n\n" +
                "상위 Top-Top 페어(최대 5):\n";

            foreach (var kv in topPairs)
            {
                report += $"  {kv.Key.Item1}-{kv.Key.Item2}: {kv.Value}회\n";
            }

            report += "\n추천:\n - 평균 적중이 높은 번호 조합의 공통 규칙(예: 짝/홀, 구간, 연속수 등)을 후보로 삼아 후속 학습에 weight를 줄 수 있습니다.\n - 자동화: 여러 스냅샷(파라미터별) 비교 후, 평균 적중이 높은 파라미터를 우선 재학습에 반영하세요.";

            return report;
        }
    }
}