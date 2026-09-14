using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace lotto
{
    public static class MLModelPersistence
    {
        // 모델 + 메타를 DB에 저장하고 저장된 스냅샷 ID 반환
        public static async Task<int> SaveModelSnapshotAsync(
            MLContext mlContext,
            ITransformer model,
            DataViewSchema schema,
            string dataSignature,
            int K,
            int analysisCount,
            object topProbabilities = null,
            string note = null)
        {
            if (mlContext == null) throw new ArgumentNullException(nameof(mlContext));
            if (model == null) throw new ArgumentNullException(nameof(model));

            byte[] modelBytes;
            using (var ms = new MemoryStream())
            {
                mlContext.Model.Save(model, schema, ms);
                modelBytes = ms.ToArray();
            }

            var snap = new ModelSnapshot
            {
                CreatedAt = DateTime.UtcNow,
                K = K,
                AnalysisCount = analysisCount,
                DataSignature = dataSignature,
                ModelBytes = modelBytes,
                TopProbJson = topProbabilities != null ? JsonConvert.SerializeObject(topProbabilities) : null,
                Note = note
            };

            try
            {
                using (var ctx = new DatabaseContext())
                {
                    ctx.ModelSnapshots.Add(snap);
                    await ctx.SaveChangesAsync();
                }
                return snap.ID;
            }
            catch (DbUpdateException dbEx)
            {
                var inner = dbEx.InnerException?.Message ?? dbEx.Message;
                throw new InvalidOperationException($"DB 저장 실패: {inner}", dbEx);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"스냅샷 저장 중 오류: {ex.Message}", ex);
            }
        }

        public static async Task<ITransformer?> LoadLatestModelAsync(MLContext mlContext)
        {
            using var ctx = new DatabaseContext();
            var snap = await ctx.ModelSnapshots
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();

            if (snap == null || snap.ModelBytes == null || snap.ModelBytes.Length == 0)
                return null;

            using var ms = new MemoryStream(snap.ModelBytes);
            var model = mlContext.Model.Load(ms, out var schema);
            return model;
        }

        public static async Task<ModelSnapshot?> GetSnapshotAsync(int id)
        {
            using var ctx = new DatabaseContext();
            return await ctx.ModelSnapshots.FindAsync(id);
        }
    }
}