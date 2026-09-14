using Microsoft.EntityFrameworkCore;

namespace lotto;

public static class PatternLearningPersistence
{
    public static async Task<Dictionary<string, double>> GetTransitionWeightsAsync(string fromPattern)
    {
        using var db = new DatabaseContext();
        return await db.PatternTransitionStates.Where(x => x.FromPattern == fromPattern)
            .GroupBy(x => x.ToPattern).ToDictionaryAsync(g => g.Key, g => g.Sum(x => x.Weight));
    }

    public static async Task<int> LearnNextHistoricalDrawAsync(int warmup = 10)
    {
        using var db = new DatabaseContext();
        var draws = await db.LottoMaster.OrderBy(x => x.drwNo).ToListAsync();
        if (draws.Count < warmup + 1) return 0;
        var cursor = await db.PatternLearningCursors.FindAsync(1) ?? new PatternLearningCursor { ID = 1 };
        var target = draws.FirstOrDefault(x => x.drwNo > cursor.LastLearnedDrawNo && draws.IndexOf(x) >= warmup);
        if (target == null) return 0;
        int index = draws.IndexOf(target);
        var prediction = new PatternLearningEngine().Predict(draws.Take(index).ToList());
        var actual = new[] { target.drwtNo1, target.drwtNo2, target.drwtNo3, target.drwtNo4, target.drwtNo5, target.drwtNo6 };
        string key = GetComboPatternKey(prediction);
        var state = await db.PatternLearningStates.FindAsync(key);
        if (state == null) { state = new PatternLearningState { PatternKey = key }; db.PatternLearningStates.Add(state); }
        int hits = prediction.Count(actual.Contains);
        state.Occurrences++; state.EvaluatedPredictions++; state.HitSum += hits;
        state.Weight = Math.Clamp(state.Weight * (1.0 + (hits - 0.8) * 0.035), 0.25, 4.0);
        state.UpdatedAt = DateTime.UtcNow;
        if (index > 0)
        {
            string from = DrawPattern.From(draws[index - 1]).Key;
            string to = DrawPattern.From(target).Key;
            var transition = await db.PatternTransitionStates.FirstOrDefaultAsync(x => x.FromPattern == from && x.ToPattern == to);
            if (transition == null) { transition = new PatternTransitionState { FromPattern = from, ToPattern = to }; db.PatternTransitionStates.Add(transition); }
            transition.Occurrences++; transition.Weight = Math.Clamp(transition.Weight * (1.0 + (hits - 0.8) * 0.025), 0.25, 4.0); transition.UpdatedAt = DateTime.UtcNow;
        }
        cursor.LastLearnedDrawNo = target.drwNo; cursor.UpdatedAt = DateTime.UtcNow;
        if (cursor.ID == 1 && !db.PatternLearningCursors.Local.Any()) db.PatternLearningCursors.Add(cursor);
        await db.SaveChangesAsync();
        return target.drwNo;
    }

    public static async Task<(int DrawCount, int LearnedDrawCount, int PatternCount)> GetProgressAsync()
    {
        using var db = new DatabaseContext();
        int draws = await db.LottoMaster.CountAsync();
        var cursor = await db.PatternLearningCursors.FindAsync(1);
        int learned = cursor == null ? 0 : await db.LottoMaster.Where(x => x.drwNo >= 10 && x.drwNo <= cursor.LastLearnedDrawNo).CountAsync();
        int patterns = await db.PatternLearningStates.CountAsync();
        return (draws, learned, patterns);
    }

    public static async Task<string> GetLearningSummaryAsync(string? fromPattern = null)
    {
        using var db = new DatabaseContext();
        var top = await db.PatternLearningStates.OrderByDescending(x => x.Weight).Take(5).ToListAsync();
        var transitions = db.PatternTransitionStates.AsQueryable();
        if (!string.IsNullOrWhiteSpace(fromPattern)) transitions = transitions.Where(x => x.FromPattern == fromPattern);
        var next = await transitions.OrderByDescending(x => x.Weight).Take(5).ToListAsync();
        string patterns = top.Count == 0 ? "없음" : string.Join("\n", top.Select(x => $"{x.PatternKey} | 적중평균 {x.HitSum / Math.Max(1, x.EvaluatedPredictions):F2} | 가중치 {x.Weight:F2}"));
        string moves = next.Count == 0 ? "없음" : string.Join("\n", next.Select(x => $"{x.FromPattern} → {x.ToPattern} | {x.Occurrences}회 | {x.Weight:F2}"));
        var evaluated = await db.RecommendedCombos.Where(x => x.Evaluated && x.PatternScore > 0).ToListAsync();
        string scoreEffect = "자료 부족";
        if (evaluated.Count >= 4)
        {
            int take = Math.Max(1, evaluated.Count / 4);
            double high = evaluated.OrderByDescending(x => x.PatternScore).Take(take).Average(x => x.Hits);
            double low = evaluated.OrderBy(x => x.PatternScore).Take(take).Average(x => x.Hits);
            scoreEffect = $"고득점 상위25% 평균 {high:F3}개 / 저득점 하위25% 평균 {low:F3}개 / 차이 {(high - low):F3}개";
        }
        var sourceSummary = evaluated.GroupBy(x => x.SourceType)
            .Select(g => $"{g.Key}: {g.Count()}건 / 평균 {g.Average(x => x.Hits):F3}개")
            .ToList();
        string sources = sourceSummary.Count == 0 ? "자료 부족" : string.Join("\n", sourceSummary);
        string recommendation = "자료 부족";
        var sourceGroups = evaluated.GroupBy(x => x.SourceType).Select(g => new { Source = g.Key, Average = g.Average(x => x.Hits) }).OrderByDescending(x => x.Average).ToList();
        if (sourceGroups.Count > 0) recommendation = $"현재 권장 방식: {sourceGroups[0].Source} (평균 {sourceGroups[0].Average:F3}개)";
        return $"[상위 학습 패턴]\n{patterns}\n\n[상위 패턴 전이]\n{moves}\n\n[점수 효과 검증]\n{scoreEffect}\n\n[생성 방식별 성과]\n{sources}\n{recommendation}";
    }

    public static async Task<string> GetRecommendationPerformanceAsync()
    {
        using var db = new DatabaseContext();
        var rows = await db.RecommendedCombos.ToListAsync();
        int evaluated = rows.Count(x => x.Evaluated), pending = rows.Count - evaluated;
        if (evaluated == 0) return $"[저장 추천번호 성과]\n평가 완료: 0건 / 미평가: {pending}건";
        double average = rows.Where(x => x.Evaluated).Average(x => x.Hits);
        var distribution = rows.Where(x => x.Evaluated).GroupBy(x => x.Hits).OrderBy(x => x.Key)
            .Select(g => $"{g.Key}개 적중 {g.Count()}건");
        return $"[저장 추천번호 성과]\n평가 완료: {evaluated}건 / 미평가: {pending}건\n평균 적중: {average:F3}개\n{string.Join(" / ", distribution)}";
    }

    public static async Task<Dictionary<string, double>> GetWeightsAsync()
    {
        using var db = new DatabaseContext();
        return await db.PatternLearningStates.ToDictionaryAsync(x => x.PatternKey, x => x.Weight);
    }

    public static async Task<int> EvaluatePendingAsync(int maxDraws = int.MaxValue)
    {
        using var db = new DatabaseContext();
        var latest = await db.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0;
        var targetDraws = await db.RecommendedCombos.Where(x => !x.Evaluated && x.TargetDrawNo > 0 && x.TargetDrawNo <= latest)
            .Select(x => x.TargetDrawNo).Distinct().OrderBy(x => x).Take(maxDraws).ToListAsync();
        var pending = await db.RecommendedCombos.Where(x => !x.Evaluated && targetDraws.Contains(x.TargetDrawNo)).ToListAsync();
        foreach (var row in pending)
        {
            var draw = await db.LottoMaster.FirstOrDefaultAsync(x => x.drwNo == row.TargetDrawNo);
            if (draw == null) continue;
            var actual = new[] { draw.drwtNo1, draw.drwtNo2, draw.drwtNo3, draw.drwtNo4, draw.drwtNo5, draw.drwtNo6 };
            row.Hits = new[] { row.No1, row.No2, row.No3, row.No4, row.No5, row.No6 }.Count(actual.Contains);
            row.Evaluated = true;
            var key = string.IsNullOrWhiteSpace(row.PatternKey) ? "UNKNOWN" : row.PatternKey;
            var state = await db.PatternLearningStates.FindAsync(key);
            if (state == null) { state = new PatternLearningState { PatternKey = key }; db.PatternLearningStates.Add(state); }
            state.Occurrences++; state.EvaluatedPredictions++; state.HitSum += row.Hits;
            state.Weight = Math.Clamp(state.Weight * (1.0 + (row.Hits - 0.8) * 0.035), 0.25, 4.0);
            state.UpdatedAt = DateTime.UtcNow;
            var previous = await db.LottoMaster.Where(x => x.drwNo < row.TargetDrawNo)
                .OrderByDescending(x => x.drwNo).FirstOrDefaultAsync();
            if (previous != null)
            {
                string from = DrawPattern.From(previous).Key;
                var transition = await db.PatternTransitionStates.FirstOrDefaultAsync(x => x.FromPattern == from && x.ToPattern == key);
                if (transition == null) { transition = new PatternTransitionState { FromPattern = from, ToPattern = key }; db.PatternTransitionStates.Add(transition); }
                transition.Occurrences++;
                transition.Weight = Math.Clamp(transition.Weight * (1.0 + (row.Hits - 0.8) * 0.025), 0.25, 4.0);
                transition.UpdatedAt = DateTime.UtcNow;
            }
        }
        await db.SaveChangesAsync();
        return pending.Count(x => x.Evaluated);
    }

    public static string GetComboPatternKey(IEnumerable<int> values)
    {
        var n = values.OrderBy(x => x).ToArray();
        int odd = n.Count(x => x % 2 == 1), low = n.Count(x => x <= 22);
        int consecutive = Enumerable.Range(0, n.Length - 1).Count(i => n[i + 1] - n[i] == 1);
        int ends = n.GroupBy(x => x % 10).Sum(g => Math.Max(0, g.Count() - 1));
        int sum = n.Sum();
        string gap = (n[^1] - n[0]) < 20 ? "N" : (n[^1] - n[0]) < 35 ? "M" : "W";
        return $"O{odd}-L{low}-S{sum / 10 * 10}-C{consecutive}-E{ends}-G{gap}";
    }

    public static string GetComboPatternDescription(IEnumerable<int> values)
    {
        var n = values.OrderBy(x => x).ToArray();
        int odd = n.Count(x => x % 2 == 1), even = n.Length - odd;
        int low = n.Count(x => x <= 22), high = n.Length - low;
        int consecutive = Enumerable.Range(0, n.Length - 1).Count(i => n[i + 1] - n[i] == 1);
        int ends = n.GroupBy(x => x % 10).Sum(g => Math.Max(0, g.Count() - 1));
        int sum = n.Sum(), range = n[^1] - n[0];
        return $"홀짝 {odd}:{even}, 저고 {low}:{high}, 합계 {sum}, 연속수 {consecutive}쌍, 끝수반복 {ends}개, 범위 {range}";
    }
}
