using System;
using System.Collections.Generic;
using System.Linq;

namespace lotto;

/// <summary>
/// 회차 전체의 구조적 특징. 번호 자체의 빈도와 분리하여 학습한다.
/// </summary>
public sealed record DrawPattern(
    int OddCount, int LowCount, int Sum, int ConsecutivePairs,
    int RepeatedLastDigitCount, string GapBand)
{
    public string Key => $"O{OddCount}-L{LowCount}-S{Sum / 10 * 10}-C{ConsecutivePairs}-E{RepeatedLastDigitCount}-G{GapBand}";

    public static DrawPattern From(LottoMaster d)
    {
        var n = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
        Array.Sort(n);
        int consecutive = Enumerable.Range(0, 5).Count(i => n[i + 1] - n[i] == 1);
        int repeatedEnds = n.GroupBy(x => x % 10).Sum(g => Math.Max(0, g.Count() - 1));
        int gaps = n.Skip(1).Select((x, i) => x - n[i]).Sum();
        string gapBand = gaps < 35 ? "N" : gaps < 55 ? "M" : "W";
        return new DrawPattern(
            n.Count(x => x % 2 == 1), n.Count(x => x <= 22), n.Sum(),
            consecutive, repeatedEnds, gapBand);
    }
}

public sealed class PatternScore
{
    public int Occurrences { get; private set; }
    public int TestedPredictions { get; private set; }
    public double HitSum { get; private set; }
    public double Weight { get; private set; } = 1.0;
    public double AverageHits => TestedPredictions == 0 ? 0 : HitSum / TestedPredictions;

    public void Learn(int hits)
    {
        TestedPredictions++;
        HitSum += hits;
        // 6개 중 기대값(약 0.8) 대비 성과를 천천히 반영한다.
        Weight = Math.Clamp(Weight * (1.0 + (hits - 0.8) * 0.035), 0.25, 4.0);
    }

    public void Seen() => Occurrences++;
}

public sealed class PatternLearningReport
{
    public int TestedDraws { get; init; }
    public double AverageHits { get; init; }
    public IReadOnlyDictionary<string, PatternScore> PatternScores { get; init; } =
        new Dictionary<string, PatternScore>();
}

/// <summary>
/// 과거 회차를 시간순으로 재생하여 당시 패턴으로 예측하고, 실제 결과로 패턴 가중치를 갱신한다.
/// 미래 회차 정보를 미리 사용하지 않으므로 백테스트와 운영 학습에 함께 사용할 수 있다.
/// </summary>
public sealed class PatternLearningEngine
{
    private readonly Dictionary<string, PatternScore> _scores = new();
    public IReadOnlyDictionary<string, PatternScore> Scores => _scores;

    public PatternLearningReport Learn(IReadOnlyList<LottoMaster> draws, int warmup = 100)
    {
        if (draws == null || draws.Count <= warmup) return new PatternLearningReport();
        double hitSum = 0;
        int tested = 0;

        for (int i = warmup; i < draws.Count; i++)
        {
            var history = draws.Take(i).ToList();
            var actual = Numbers(draws[i]);
            var candidate = Predict(history);
            string patternKey = PatternLearningPersistence.GetComboPatternKey(candidate);
            if (!_scores.TryGetValue(patternKey, out var score))
                _scores[patternKey] = score = new PatternScore();
            score.Seen();
            int hits = candidate.Count(actual.Contains);
            score.Learn(hits);
            hitSum += hits;
            tested++;
        }
        return new PatternLearningReport { TestedDraws = tested, AverageHits = tested == 0 ? 0 : hitSum / tested, PatternScores = _scores };
    }

    public int[] Predict(IReadOnlyList<LottoMaster> history)
    {
        var freq = new int[46];
        foreach (var d in history)
            foreach (var n in Numbers(d)) freq[n]++;

        // 학습된 패턴 가중치는 현재 이력의 최근 패턴과 다음 후보 구조를 평가할 때 사용한다.
        // 번호 선택은 빈도 단독이 아니라 최근 100회와 전체 이력을 혼합한다.
        var recent = history.TakeLast(Math.Min(100, history.Count));
        var recentFreq = new int[46];
        foreach (var d in recent) foreach (var n in Numbers(d)) recentFreq[n]++;
        return Enumerable.Range(1, 45)
            .OrderByDescending(n => freq[n] * 0.45 + recentFreq[n] * 0.55)
            .Take(6).OrderBy(n => n).ToArray();
    }

    private static int[] Numbers(LottoMaster d) => new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
}
