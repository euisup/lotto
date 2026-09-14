using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace lotto
{
    [Table("ModelSnapshots")]
    public class ModelSnapshot
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        public DateTime CreatedAt { get; set; }

        // 학습 파라미터/메타
        public int K { get; set; }
        public int AnalysisCount { get; set; }
        public string DataSignature { get; set; }

        // 모델 바이트 (ML.NET 저장 바이너리)
        public byte[] ModelBytes { get; set; }

        // 예측 확률 요약(번호->확률) 또는 기타 메타(JSON)
        public string TopProbJson { get; set; }

        // 메모/설명
        public string Note { get; set; }
    }
}