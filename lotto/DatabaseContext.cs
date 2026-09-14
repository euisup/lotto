using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Sqlite; // 추가된 using 지시문

namespace lotto
{
    public class DatabaseContext : DbContext
    {
        private const string DbPath = ".\\lotto.db";

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite($"Data Source={DbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // EF Core 기본은 복수형화(pluralizing)를 자동으로 사용하지 않습니다.
            // 엔티티 이름을 테이블 이름으로 그대로 사용하려면 아래와 같이 설정합니다.
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                entity.SetTableName(entity.DisplayName());
            }

            base.OnModelCreating(modelBuilder);
        }

        public DbSet<LottoMaster> LottoMaster { get; set; } = null!;
        public DbSet<RecommendedCombo> RecommendedCombos { get; set; }

        public DbSet<ModelSnapshot> ModelSnapshots { get; set; }
        public DbSet<PatternLearningState> PatternLearningStates { get; set; }
        public DbSet<PatternLearningCursor> PatternLearningCursors { get; set; }
        public DbSet<PatternTransitionState> PatternTransitionStates { get; set; }
    }
}
