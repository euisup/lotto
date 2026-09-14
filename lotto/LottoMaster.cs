using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace lotto
{
    [Table("LottoMaster")]
    public class LottoMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("ID")]
        public int ID { get; set; }

        [Column("totSellamnt")]
        public decimal totSellamnt { get; set; }//누적판매금

        [Column("drwNoDate")]
        public string drwNoDate { get; set; }//추첨일자

        [Column("firstWinamnt")]
        public decimal firstWinamnt { get; set; }//1등 1게임당 당첨금액

        [Column("drwtNo6")]
        public int drwtNo6 { get; set; }//당첨번호6번째

        [Column("drwtNo4")]
        public int drwtNo4 { get; set; }//당첨번호4번째

        [Column("firstPrzwnerCo")]
        public int firstPrzwnerCo { get; set; }//1등 당첨게임 수

        [Column("drwtNo5")]
        public int drwtNo5 { get; set; }//당첨번호5번째

        [Column("bnusNo")]
        public int bnusNo { get; set; }//보너스번호

        [Column("firstAccumamnt")]
        public decimal firstAccumamnt { get; set; }//1등 총 당첨금액

        [Column("drwNo")]
        public int drwNo { get; set; }//당첨회차

        [Column("drwtNo2")]
        public int drwtNo2 { get; set; }//당첨번호2번째

        [Column("drwtNo3")]
        public int drwtNo3 { get; set; }//당첨번호3번째

        [Column("drwtNo1")]
        public int drwtNo1 { get; set; }//당첨번호1번째

        /*SQL CREATE
        CREATE TABLE "LottoMaster" (
	        "ID"	INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
	        "drwNo"	INTEGER NOT NULL,
	        "drwNoDate"	TEXT NOT NULL,
	        "totSellamnt"	INTEGER NOT NULL,
	        "firstPrzwnerCo"	INTEGER NOT NULL,
	        "firstAccumamnt"	INTEGER NOT NULL,
	        "firstWinamnt"	INTEGER NOT NULL,
	        "drwtNo1"	INTEGER NOT NULL,
	        "drwtNo2"	INTEGER NOT NULL,
	        "drwtNo3"	INTEGER NOT NULL,
	        "drwtNo4"	INTEGER NOT NULL,
	        "drwtNo5"	INTEGER NOT NULL,
	        "drwtNo6"	INTEGER NOT NULL,
	        "bnusNo"	INTEGER NOT NULL
        );
*/
    }

    [Table("RecommendedCombo")]
    public class RecommendedCombo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        [MaxLength(100)]
        public string BatchName { get; set; }

        [MaxLength(30)]
        public string SourceType { get; set; } // ML / Pattern

        public DateTime CreatedAt { get; set; }

        public int No1 { get; set; }
        public int No2 { get; set; }
        public int No3 { get; set; }
        public int No4 { get; set; }
        public int No5 { get; set; }
        public int No6 { get; set; }

        [MaxLength(50)]
        public string ComboKey { get; set; } // 정렬된 키 "n1-n2-...-n6"
        public int TargetDrawNo { get; set; }
        public bool Evaluated { get; set; }
        public int Hits { get; set; }
        [MaxLength(200)] public string PatternKey { get; set; }
        public double PatternScore { get; set; }
    }

    [Table("PatternLearningState")]
    public class PatternLearningState
    {
        [Key] public string PatternKey { get; set; }
        public int Occurrences { get; set; }
        public int EvaluatedPredictions { get; set; }
        public double HitSum { get; set; }
        public double Weight { get; set; } = 1.0;
        public DateTime UpdatedAt { get; set; }
    }

    [Table("PatternLearningCursor")]
    public class PatternLearningCursor
    {
        [Key] public int ID { get; set; }
        public int LastLearnedDrawNo { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    [Table("PatternTransitionState")]
    public class PatternTransitionState
    {
        [Key] public int ID { get; set; }
        [MaxLength(200)] public string FromPattern { get; set; }
        [MaxLength(200)] public string ToPattern { get; set; }
        public int Occurrences { get; set; }
        public double Weight { get; set; } = 1.0;
        public DateTime UpdatedAt { get; set; }
    }
}
