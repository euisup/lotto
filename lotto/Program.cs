using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using System.Text;

namespace lotto
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Batteries_V2.Init();
            ApplicationConfiguration.Initialize();
            using (var db = new DatabaseContext())
            {
                // SQLite 파일이 아예 없으면 전체 스키마 생성
                // 이미 파일이 있다면 필요한 테이블(ModelSnapshots 등)만 누락 없이 추가 생성
                db.Database.EnsureCreated();
            }
            Application.Run(new Form1());
        }
    }
}