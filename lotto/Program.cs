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
                db.Database.Migrate(); // EnsureCreated가 아니라 Migrate 사용
            }
            Application.Run(new Form1());
        }
    }
}