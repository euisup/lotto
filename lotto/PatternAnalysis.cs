using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace lotto
{
    public static class PatternAnalysis
    {
        // 번호별 전체 출현 빈도 (lookback==0 => 전체)
        public static async Task<Dictionary<int,int>> GetNumberFrequenciesAsync(int lookback = 0)
        {
            using var ctx = new DatabaseContext();
            IQueryable<LottoMaster> q = ctx.LottoMaster.OrderByDescending(d => d.drwNo);
            if (lookback > 0) q = q.Take(lookback);
            var list = await q.ToListAsync();

            var freq = Enumerable.Range(1, 45).ToDictionary(i => i, i => 0);
            foreach (var d in list)
            {
                freq[d.drwtNo1]++; freq[d.drwtNo2]++; freq[d.drwtNo3]++;
                freq[d.drwtNo4]++; freq[d.drwtNo5]++; freq[d.drwtNo6]++;
                // 보너스가 필요하면 freq[d.bnusNo]++ 추가
            }
            return freq;
        }

        // 번호쌍 빈도 (순서 무시) — 상위 N 쌍을 뽑아 사용 가능
        public static async Task<List<PairFrequency>> GetPairFrequenciesAsync(int lookback = 0)
        {
            using var ctx = new DatabaseContext();
            IQueryable<LottoMaster> q = ctx.LottoMaster.OrderByDescending(d => d.drwNo);
            if (lookback > 0) q = q.Take(lookback);
            var list = await q.ToListAsync();

            var dict = new Dictionary<(int,int), int>();
            foreach (var d in list)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                Array.Sort(nums);
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                    {
                        var a = nums[i]; var b = nums[j];
                        var key = (a, b);
                        dict[key] = dict.TryGetValue(key, out var c) ? c + 1 : 1;
                    }
            }

            return dict.Select(kv => new PairFrequency { A = kv.Key.Item1, B = kv.Key.Item2, Count = kv.Value })
                       .OrderByDescending(p => p.Count)
                       .ToList();
        }

        // 위치별 빈도: 결과는 번호->(position0..5 counts)
        public static async Task<Dictionary<int,int[]>> GetPositionFrequenciesAsync(int lookback = 0)
        {
            using var ctx = new DatabaseContext();
            IQueryable<LottoMaster> q = ctx.LottoMaster.OrderByDescending(d => d.drwNo);
            if (lookback > 0) q = q.Take(lookback);
            var list = await q.ToListAsync();

            var dict = Enumerable.Range(1, 45).ToDictionary(i => i, i => new int[6]);
            foreach (var d in list)
            {
                dict[d.drwtNo1][0]++;
                dict[d.drwtNo2][1]++;
                dict[d.drwtNo3][2]++;
                dict[d.drwtNo4][3]++;
                dict[d.drwtNo5][4]++;
                dict[d.drwtNo6][5]++;
            }
            return dict;
        }

        // 각 회차에서 연속숫자(인접한 수 차이가 1인 쌍)의 개수 분포(예: 0,1,2,...)
        public static async Task<Dictionary<int,int>> GetConsecutiveCountDistributionAsync(int lookback = 0)
        {
            using var ctx = new DatabaseContext();
            IQueryable<LottoMaster> q = ctx.LottoMaster.OrderByDescending(d => d.drwNo);
            if (lookback > 0) q = q.Take(lookback);
            var list = await q.ToListAsync();

            var dist = new Dictionary<int, int>();
            foreach (var d in list)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                Array.Sort(nums);
                int consecutivePairs = 0;
                for (int i = 0; i < nums.Length - 1; i++)
                {
                    if (nums[i + 1] - nums[i] == 1) consecutivePairs++;
                }
                dist[consecutivePairs] = dist.TryGetValue(consecutivePairs, out var c) ? c + 1 : 1;
            }
            return dist;
        }

        // 번호별 평균 출현 간격(회차 단위). 출현이 0 또는 1개인 경우 null
        public static async Task<Dictionary<int,double?>> GetAverageGapPerNumberAsync(int lookback = 0)
        {
            using var ctx = new DatabaseContext();
            IQueryable<LottoMaster> q = ctx.LottoMaster.OrderBy(d => d.drwNo); // 오름차순(과거->최신) 필요
            if (lookback > 0)
            {
                // lookback 기준은 최신 N회, 하지만 간격 계산을 위해 오름차순 정렬 후 TakeLast 처리
                var tmp = await ctx.LottoMaster.OrderByDescending(d => d.drwNo).Take(lookback).ToListAsync();
                q = tmp.OrderBy(d => d.drwNo).AsQueryable();
            }
            var list = await q.ToListAsync();

            var occurrences = Enumerable.Range(1, 45).ToDictionary(i => i, i => new List<int>());
            foreach (var d in list)
            {
                occurrences[d.drwtNo1].Add(d.drwNo);
                occurrences[d.drwtNo2].Add(d.drwNo);
                occurrences[d.drwtNo3].Add(d.drwNo);
                occurrences[d.drwtNo4].Add(d.drwNo);
                occurrences[d.drwtNo5].Add(d.drwNo);
                occurrences[d.drwtNo6].Add(d.drwNo);
            }

            var result = new Dictionary<int, double?>();
            foreach (var kv in occurrences)
            {
                var occ = kv.Value;
                if (occ.Count <= 1) { result[kv.Key] = null; continue; }
                var gaps = new List<int>();
                for (int i = 1; i < occ.Count; i++) gaps.Add(occ[i] - occ[i - 1]);
                result[kv.Key] = gaps.Average();
            }
            return result;
        }

        // DTOs
        public class PairFrequency
        {
            public int A { get; set; }
            public int B { get; set; }
            public int Count { get; set; }
            public override string ToString() => $"{A:D2}-{B:D2}: {Count}";
        }

        // 유틸: JSON 출력(디버그/로그용)
        public static string ToJson(object obj) => JsonConvert.SerializeObject(obj, Formatting.Indented);
    }
}
