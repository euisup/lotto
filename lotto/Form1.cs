using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore; // 추가
using Microsoft.ML;                 // ML.NET
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using Microsoft.ML.Trainers.FastTree;
using System.Reflection;

namespace lotto
{
    public partial class Form1 : Form
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        // ML.NET 관련 필드
        private static MLContext _mlContext = new MLContext(seed: 123);
        private static ITransformer _mlModel;
        private static int _mlLastTrainDrawCount = 0;

        // ===[ 전역 필드 추가 ]========================================================
        private static IDataView _trainingData;
        private static IEstimator<ITransformer> _pipeline;
        private static int _mlTrainedUpToDrawNo = 0;
        private static int _mlKForTraining = 50;
        private static int _mlAnalysisCount = 0;
        private static string _mlDataSignature;

        // 추가: 마지막 생성 실패 사유 힌트
        private string _lastGenHint;



        public Form1()
        {
            InitializeComponent();
            SchemaInitializer.EnsureLearningSchema();
            var learnButton = new Button { Name = "buttonPatternLearn", Text = "누적학습", Location = new Point(650, 60), Size = new Size(75, 23) };
            learnButton.Click += async (_, _) => await RunPatternLearningAsync();
            groupBox3.Controls.Add(learnButton);
            var learnLabel = new Label { Name = "labelPatternLearning", AutoSize = true, Text = "학습 회차: 확인 중", Location = new Point(360, 63) };
            groupBox3.Controls.Add(learnLabel);
            _patternLearningLabel = learnLabel;
            var continuousButton = new Button { Name = "buttonContinuousLearn", Text = "연속학습", Location = new Point(650, 30), Size = new Size(75, 23) };
            continuousButton.Click += async (_, _) => await RunContinuousLearningAsync();
            groupBox3.Controls.Add(continuousButton);
            button5.Location = new Point(570, 30);
        }

        private Label? _patternLearningLabel;

        private async Task RunPatternLearningAsync()
        {
            try
            {
                using var db = new DatabaseContext();
                int drawCount = await db.LottoMaster.CountAsync();
                if (drawCount < 10)
                {
                    MessageBox.Show("최소 10회차 이상의 당첨 데이터가 필요합니다.");
                    return;
                }
                int evaluated = await PatternLearningPersistence.EvaluatePendingAsync(1);
                int learnedDraw = evaluated == 0
                    ? await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10)
                    : 0;
                var backtestDraws = await db.LottoMaster.OrderBy(x => x.drwNo).ToListAsync();
                var backtest = await Task.Run(() => new PatternLearningEngine().Learn(backtestDraws, 10));
                var progress = await PatternLearningPersistence.GetProgressAsync();
                _patternLearningLabel!.Text = $"학습 완료: {progress.LearnedDrawCount}회 / DB: {progress.DrawCount}회";
                string summary = await PatternLearningPersistence.GetLearningSummaryAsync();
                string recommendationPerformance = await PatternLearningPersistence.GetRecommendationPerformanceAsync();
                MessageBox.Show($"1회차 단위 학습 완료\nDB 회차: {progress.DrawCount}회\n학습 완료: {progress.LearnedDrawCount}회\n이번 예측 평가: {evaluated}건\n이번 과거 학습: {(learnedDraw > 0 ? learnedDraw + "회" : "처리할 회차 없음")}\n학습 패턴: {progress.PatternCount}개\n백테스트 회차: {backtest.TestedDraws}회\n백테스트 평균 적중: {backtest.AverageHits:F3}개\n\n{recommendationPerformance}\n\n{summary}");
            }
            catch (Exception ex) { MessageBox.Show($"누적 학습 오류: {ex.Message}"); }
        }

        private async Task RefreshPatternLearningLabelAsync()
        {
            if (_patternLearningLabel == null) return;
            try
            {
                var progress = await PatternLearningPersistence.GetProgressAsync();
                _patternLearningLabel.Text = $"학습 완료: {progress.LearnedDrawCount}회 / DB: {progress.DrawCount}회 / 패턴: {progress.PatternCount}";
            }
            catch { _patternLearningLabel.Text = "학습 상태: 확인 불가"; }
        }

        private async Task RunContinuousLearningAsync()
        {
            try
            {
                using var db = new DatabaseContext();
                int count = await db.LottoMaster.CountAsync();
                if (count < 11) { MessageBox.Show("최소 11회차 이상의 데이터가 필요합니다."); return; }
                int processed = 0;
                while (processed++ < count)
                {
                    int evaluated = await PatternLearningPersistence.EvaluatePendingAsync(1);
                    int learned = evaluated == 0 ? await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10) : 0;
                    if (evaluated == 0 && learned == 0) break;
                }
                await RefreshPatternLearningLabelAsync();
                var progress = await PatternLearningPersistence.GetProgressAsync();
                MessageBox.Show($"연속 학습 완료\n현재 DB: {progress.DrawCount}회\n학습 완료: {progress.LearnedDrawCount}회\n패턴: {progress.PatternCount}개");
            }
            catch (Exception ex) { MessageBox.Show($"연속 학습 오류: {ex.Message}"); }
        }

        private static string GetAppTitleWithReleaseDate()
        {
            var asm = Assembly.GetExecutingAssembly();

            // 제목
            var titleAttr = asm.GetCustomAttribute<AssemblyTitleAttribute>();
            string appName = titleAttr?.Title;
            if (string.IsNullOrWhiteSpace(appName))
            {
                // 파일명 기반 폴백
                appName = System.IO.Path.GetFileNameWithoutExtension(asm.Location);
            }

            // 릴리즈일자: AssemblyMetadata("ReleaseDate", "yyyy-MM-dd") 또는 InformationalVersion에 포함
            string releaseDateStr = asm.GetCustomAttribute<AssemblyMetadataAttribute>() is AssemblyMetadataAttribute meta && meta.Key == "ReleaseDate"
                ? meta.Value
                : asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

            // yyyy-MM-dd 형식 파싱 시도
            string formattedDate = null;
            if (!string.IsNullOrWhiteSpace(releaseDateStr))
            {
                if (DateTime.TryParse(releaseDateStr, out var dt))
                    formattedDate = dt.ToString("yyyy-MM-dd");
                else
                    formattedDate = releaseDateStr; // 원문 유지
            }

            return formattedDate is null ? appName : $"{appName} - {formattedDate}";
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            //await LoadRecommendationBatchesAsync();
            dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView3.MultiSelect = true;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            comboBox1.SelectedIndex = 0;

            // 폼 제목 설정: 메타데이터 기반
            this.Text = GetAppTitleWithReleaseDate();
            await RefreshPatternLearningLabelAsync();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string drwnumstart = textBox1.Text;
            string drwnumend = textBox2.Text;
            if (String.IsNullOrEmpty(drwnumstart))
            {
                MessageBox.Show("조회시작 회차를 입력하세요");
                textBox1.Focus();
                return;
            }
            if (String.IsNullOrEmpty(drwnumend))
            {
                MessageBox.Show("조회시작 회차를 입력하세요");
                textBox2.Focus();
                return;
            }

            if (!int.TryParse(drwnumstart, out int dns))
            {
                MessageBox.Show("조회시작 회차를 확인하세요");
                textBox1.Focus();
                return;
            }
            if (!int.TryParse(drwnumend, out int dne))
            {
                MessageBox.Show("조회종료 회차를 확인하세요");
                textBox2.Focus();
                return;
            }
            if (dns > dne)
            {
                MessageBox.Show("끝회차보다 시작회차가 더 높을수 없습니다.");
                textBox1.Focus();
                return;
            }

            DataTable dt = GetLottoTable();

            int total = (dne - dns + 1);
            using (var pf = new ProgressForm("회차 정보 로딩 중..."))
            {
                pf.Show(this);
                pf.SetDeterminate(total);
                button1.Enabled = false;
                this.UseWaitCursor = true;
                try
                {
                    int done = 0;
                    for (int i = dns; i <= dne; i++)
                    {
                        if (pf.IsCancellationRequested) break;
                        if (await GetdblistAsync(i))
                        {
                            var lottodrw = await GetlottodrwAsync(i.ToString());
                            if (lottodrw != null)
                            {
                                dt.Rows.Add(lottodrw.drwNo, lottodrw.drwNoDate, lottodrw.drwtNo1, lottodrw.drwtNo2, lottodrw.drwtNo3, lottodrw.drwtNo4, lottodrw.drwtNo5, lottodrw.drwtNo6, lottodrw.bnusNo, lottodrw.firstAccumamnt, lottodrw.firstPrzwnerCo, lottodrw.firstWinamnt, lottodrw.totSellamnt);
                            }
                            else
                            {
                                i = dne;
                            }
                        }
                        done++;
                        pf.Report(done, total, $"로딩 중... {done}/{total} 회차");
                        await Task.Yield();
                    }
                    dataGridView1.DataSource = dt;
                }
                finally
                {
                    this.UseWaitCursor = false;
                    button1.Enabled = true;
                    pf.Close();
                }
            }
        }

        private DataTable GetLottoTable()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("drwNo");
            dt.Columns.Add("drwNoDate");
            dt.Columns.Add("drwtNo1");
            dt.Columns.Add("drwtNo2");
            dt.Columns.Add("drwtNo3");
            dt.Columns.Add("drwtNo4");
            dt.Columns.Add("drwtNo5");
            dt.Columns.Add("drwtNo6");
            dt.Columns.Add("bnusNo");
            dt.Columns.Add("firstAccumamnt");
            dt.Columns.Add("firstPrzwnerCo");
            dt.Columns.Add("firstWinamnt");
            dt.Columns.Add("totSellamnt");
            return dt;
        }

        private async Task<bool> GetdblistAsync(int drwno)
        {
            using (DatabaseContext context = new DatabaseContext())
            {
                bool exists = await context.LottoMaster.AnyAsync(row => row.drwNo == drwno);
                return !exists;
            }
        }

        private async Task<lottoresult> GetlottodrwAsync(string drwnum)
        {
            var url = $"https://www.dhlottery.co.kr/lt645/selectPstLt645Info.do?srchStrLtEpsd={drwnum}&srchEndLtEpsd={drwnum}";
            using var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;

            string json = await response.Content.ReadAsStringAsync();
            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch
            {
                return null;
            }

            // 새 구조: { resultCode, resultMessage, data: { list: [ {...} ] } }
            var data = root["data"] as JObject;
            var list = (data?["list"] as JArray) ?? new JArray();
            if (list.Count == 0) return null;

            var item = (JObject)list[0];

            // 안전 파싱 헬퍼
            string S(string name) => item[name]?.ToString();

            // 날짜 변환: ltRflYmd (yyyyMMdd) → yyyy-MM-dd
            string drwNoDate = null;
            var ltRflYmd = S("ltRflYmd");
            if (!string.IsNullOrEmpty(ltRflYmd) && ltRflYmd.Length == 8)
            {
                // yyyyMMdd → yyyy-MM-dd
                drwNoDate = $"{ltRflYmd.Substring(0, 4)}-{ltRflYmd.Substring(4, 2)}-{ltRflYmd.Substring(6, 2)}";
            }
            else
            {
                drwNoDate = ltRflYmd; // 원문 유지
            }

            // 매핑
            var lr = new lottoresult
            {
                drwNo = S("ltEpsd"),                 // 회차
                drwNoDate = drwNoDate,               // 추첨일자 (포맷 변환)
                drwtNo1 = S("tm1WnNo"),
                drwtNo2 = S("tm2WnNo"),
                drwtNo3 = S("tm3WnNo"),
                drwtNo4 = S("tm4WnNo"),
                drwtNo5 = S("tm5WnNo"),
                drwtNo6 = S("tm6WnNo"),
                bnusNo = S("bnsWnNo"),
                // 금액/판매 관련
                totSellamnt = S("wholEpsdSumNtslAmt"), // 전체 회차 합계 판매금액
                firstAccumamnt = S("rnk1SumWnAmt"),    // 1등 총 당첨금액
                firstPrzwnerCo = S("rnk1WnNope"),      // 1등 당첨게임 수
                firstWinamnt = S("rnk1WnAmt")          // 1등 1게임당 당첨금액
            };

            return lr;
        }

        public class lottoresult
        {
            public string totSellamnt { get; set; }
            public string drwNoDate { get; set; }
            public string firstWinamnt { get; set; }
            public string drwtNo6 { get; set; }
            public string drwtNo4 { get; set; }
            public string firstPrzwnerCo { get; set; }
            public string drwtNo5 { get; set; }
            public string bnusNo { get; set; }
            public string firstAccumamnt { get; set; }
            public string drwNo { get; set; }
            public string drwtNo2 { get; set; }
            public string drwtNo3 { get; set; }
            public string drwtNo1 { get; set; }
        }

        public class ynumrst
        {
            public int no1 { get; set; }
            public int no2 { get; set; }
            public int no3 { get; set; }
            public int no4 { get; set; }
            public int no5 { get; set; }
            public int no6 { get; set; }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView1.Rows.Count == 0)
                {
                    MessageBox.Show("입력할 자료가 없습니다!!");
                    return;
                }
                using (DatabaseContext context = new DatabaseContext())
                {
                    foreach (DataGridViewRow dgvr in dataGridView1.Rows)
                    {
                        if (dgvr.IsNewRow) continue;
                        LottoMaster lm = new LottoMaster()
                        {
                            drwtNo1 = Convert.ToInt32(dgvr.Cells["drwtNo1"].Value),
                            drwtNo2 = Convert.ToInt32(dgvr.Cells["drwtNo2"].Value),
                            drwtNo3 = Convert.ToInt32(dgvr.Cells["drwtNo3"].Value),
                            drwtNo4 = Convert.ToInt32(dgvr.Cells["drwtNo4"].Value),
                            drwtNo5 = Convert.ToInt32(dgvr.Cells["drwtNo5"].Value),
                            drwtNo6 = Convert.ToInt32(dgvr.Cells["drwtNo6"].Value),
                            drwNoDate = dgvr.Cells["drwNoDate"].Value.ToString(),
                            drwNo = Convert.ToInt32(dgvr.Cells["drwNo"].Value),
                            bnusNo = Convert.ToInt32(dgvr.Cells["bnusNo"].Value),
                            totSellamnt = Convert.ToDecimal(dgvr.Cells["totSellamnt"].Value),
                            firstAccumamnt = Convert.ToDecimal(dgvr.Cells["firstAccumamnt"].Value),
                            firstPrzwnerCo = Convert.ToInt32(dgvr.Cells["firstPrzwnerCo"].Value),
                            firstWinamnt = Convert.ToDecimal(dgvr.Cells["firstWinamnt"].Value)
                        };
                        context.LottoMaster.Add(lm);
                        context.SaveChanges();
                    }
                }
                MessageBox.Show("DB입력완료!");
                dataGridView1.DataSource = GetLottoTable();
            }
            catch (SystemException se)
            {
                MessageBox.Show(se.Message);
            }
        }

        private async void button2_Click(object sender, EventArgs e)
        {
            try
            {
                var batch = comboBox1.SelectedItem as string;
                if (batch == "추천번호")
                {
                    using var context = new DatabaseContext();
                    var list = await context.RecommendedCombos
                        .Where(x => x.BatchName == batch)
                        .OrderBy(x => x.CreatedAt)
                        .Select(x => new
                        {
                            x.ID,
                            x.BatchName,
                            x.SourceType,
                            x.CreatedAt,
                            no1 = x.No1,
                            no2 = x.No2,
                            no3 = x.No3,
                            no4 = x.No4,
                            no5 = x.No5,
                            no6 = x.No6,
                            x.ComboKey
                        })
                        .ToListAsync();

                    // DataTable로 변환하여 바인딩 → 헤더 클릭 정렬 지원
                    var dt = ToDataTable(list);
                    dataGridView2.DataSource = dt;

                    // ComboKey 컬럼 정렬 모드 보장
                    if (dataGridView2.Columns.Contains("ComboKey"))
                    {
                        dataGridView2.Columns["ComboKey"].SortMode = DataGridViewColumnSortMode.Automatic;
                    }

                    // 당첨 일치 표시
                    await MarkDuplicatesOnGridAsync(
                        dataGridView2,
                        new[] { "no1", "no2", "no3", "no4", "no5", "no6" },
                        markColumnName: "IsWon"
                    );

                    // 삭제 편의 컬럼(없으면 추가)
                    if (!dataGridView2.Columns.Contains("Delete"))
                    {
                        var delCol = new DataGridViewCheckBoxColumn
                        {
                            Name = "Delete",
                            HeaderText = "삭제",
                            Width = 50
                        };
                        dataGridView2.Columns.Insert(0, delCol);
                    }

                    MessageBox.Show($"추천 배치 '{batch}' 조회 완료. {list.Count}개.");
                }
                else
                {
                    DateTime startdt = dateTimePicker1.Value.Date; 
                    DateTime enddt = dateTimePicker2.Value.Date;
                    using (DatabaseContext context = new DatabaseContext())
                    {
                        var data = await context.LottoMaster
                            .Where(row => row.drwNoDate.CompareTo(startdt.ToString("yyyy-MM-dd")) >= 0 &&
                                          row.drwNoDate.CompareTo(enddt.ToString("yyyy-MM-dd")) <= 0)
                            .ToListAsync();
                        dataGridView2.DataSource = data;
                    }
                }
            }
            catch (SystemException se)
            {
                MessageBox.Show(se.Message);
            }
        }

        // Form1 클래스 내부 아무 곳에 추가
        private static DataTable ToDataTable<T>(IEnumerable<T> data)
        {
            var dt = new DataTable();
            var props = TypeDescriptor.GetProperties(typeof(T)).Cast<PropertyDescriptor>().ToArray();

            foreach (var p in props)
            {
                var colType = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                dt.Columns.Add(p.Name, colType);
            }

            foreach (var item in data)
            {
                var row = dt.NewRow();
                foreach (var p in props)
                {
                    row[p.Name] = p.GetValue(item) ?? DBNull.Value;
                }
                dt.Rows.Add(row);
            }
            return dt;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            // (기존 추출 로직 유지) - 생략: 변경 없음
        }

        private int evncnt(int[] yltnum)
        {
            int rst = 0;
            foreach (var v in yltnum)
                if (v % 2 == 0) rst++;
            return rst;
        }

        public static bool IsCheck(int n) => true;

        private async void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (tabControl1.SelectedIndex)
            {
                case 1:
                    using (var pf = new ProgressForm("최신 회차 조회 중..."))
                    {
                        pf.Show(this);
                        await Task.Yield();
                        string lastdrwno = await lastdrwNoload();
                        textBox1.Text = (Convert.ToInt32(lastdrwno) + 1).ToString();
                        textBox2.Text = textBox1.Text;
                        pf.Close();
                    }
                    break;
            }
        }

        private async Task<string> lastdrwNoload()
        {
            using (DatabaseContext context = new DatabaseContext())
            {
                var lastNo = await context.LottoMaster
                    .OrderByDescending(row => row.drwNo)
                    .Select(row => row.drwNo)
                    .FirstOrDefaultAsync();
                return lastNo.ToString();
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            // (미사용) 
        }

        private sealed class ProgressForm : Form
        {
            private readonly ProgressBar _bar;
            private readonly Label _label;
            private readonly Button _btnCancel;
            private readonly CancellationTokenSource _cts;
            public CancellationToken Token => _cts.Token;
            public bool IsCancellationRequested => _cts.IsCancellationRequested;

            public ProgressForm(string message = "로딩 중...", bool canCancel = true)
            {
                _cts = new CancellationTokenSource();

                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                ControlBox = false;
                Width = 420;
                Height = 130;
                TopMost = true;

                _label = new Label
                {
                    AutoSize = false,
                    Dock = DockStyle.Top,
                    Height = 28,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Text = message,
                    Padding = new Padding(10, 8, 10, 0)
                };

                _bar = new ProgressBar
                {
                    Dock = DockStyle.Top,
                    Height = 24,
                    Style = ProgressBarStyle.Marquee,
                    MarqueeAnimationSpeed = 30
                };

                _btnCancel = new Button
                {
                    Text = "중단",
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Size = new Size(70, 24),
                    Location = new Point(Width - 110, 62),
                    Enabled = canCancel,
                    Visible = canCancel
                };
                _btnCancel.Click += (s, e) => RequestCancel();

                Controls.Add(_btnCancel);
                Controls.Add(_bar);
                Controls.Add(_label);
            }

            private void RequestCancel()
            {
                if (_cts.IsCancellationRequested) return;
                _cts.Cancel();
                // UI 업데이트
                SetMessage("취소 요청 중...");
                if (InvokeRequired)
                {
                    try { Invoke(new Action(() => _btnCancel.Enabled = false)); } catch { }
                }
                else
                {
                    _btnCancel.Enabled = false;
                }
            }

            public void SetDeterminate(int maximum)
            {
                if (InvokeRequired) { Invoke(new Action<int>(SetDeterminate), maximum); return; }
                _bar.Style = ProgressBarStyle.Continuous;
                _bar.MarqueeAnimationSpeed = 0;
                _bar.Minimum = 0;
                _bar.Maximum = Math.Max(1, maximum);
                _bar.Value = 0;
            }

            public void Report(int value, int maximum, string message = null)
            {
                if (InvokeRequired) { Invoke(new Action<int, int, string>(Report), value, maximum, message); return; }
                if (_bar.Style != ProgressBarStyle.Continuous) SetDeterminate(maximum);
                _bar.Maximum = Math.Max(1, maximum);
                _bar.Value = Math.Min(Math.Max(0, value), _bar.Maximum);
                if (message != null) _label.Text = message;
            }

            public void SetMessage(string message)
            {
                if (InvokeRequired) { Invoke(new Action<string>(SetMessage), message); return; }
                _label.Text = message;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    // CancellationTokenSource.Cancel/Dispose는 이미 Dispose된 경우 ObjectDisposedException을 던질 수 있으므로
                    // 안전하게 예외를 무시하도록 처리합니다.
                    try
                    {
                        _cts?.Cancel();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 이미 Dispose 됨 — 무시
                    }
                    catch
                    {
                        // 다른 예외도 무시하여 Dispose가 중단되지 않도록 한다.
                    }

                    try
                    {
                        _cts?.Dispose();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 이미 Dispose 됨 — 무시
                    }
                    catch
                    {
                        // 무시
                    }
                }

                base.Dispose(disposing);
            }
        }

        private async Task<int> GetDefaultSampleCountAsync()
        {
            using var context = new DatabaseContext();
            return await context.LottoMaster.CountAsync();
        }

        // ===[ 파이프라인 구성 ]=======================================================
        private static IEstimator<ITransformer> BuildPipeline()
        {
            string[] featureCols = { "NumberEncoded", "GapSinceLast", "FrequencyLastK", "MovingAvgK", "RecentStreak" };

            // 전처리: Features 열 만들기
            var dataProcess = _mlContext.Transforms.Categorical.OneHotEncoding("NumberEncoded", "Number")
                .Append(_mlContext.Transforms.Concatenate("Features", featureCols));

            try
            {
                // 트레이너 분리 + 명시적 Label/Features 지정
                var trainer = _mlContext.BinaryClassification.Trainers.FastTree(new FastTreeBinaryTrainer.Options
                {
                    LabelColumnName = "Label",
                    FeatureColumnName = "Features",
                    NumberOfLeaves = 64,
                    NumberOfTrees = 128,
                    MinimumExampleCountPerLeaf = 2,
                    LearningRate = 0.2
                });

                // 캐시 체크포인트를 중간에 두어 Append 타입 추론 안정화
                return dataProcess
                    .AppendCacheCheckpoint(_mlContext)
                    .Append(trainer);
            }
            catch (TypeLoadException)
            {
                // 패키지/환경에 따라 FastTree가 없을 때 SDCA로 폴백
                var fallback = _mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                    labelColumnName: "Label",
                    featureColumnName: "Features");

                return dataProcess
                    .AppendCacheCheckpoint(_mlContext)
                    .Append(fallback);
            }
        }

        // ===[ 특징 생성: 학습용 (회차별 1..45 모든 번호) ]=============================
        private static IEnumerable<NumberOccurrenceData> BuildTrainingFeatures(List<LottoMaster> draws, int K)
        {
            // 안전장치
            if (draws == null || draws.Count == 0) yield break;

            // 회차 오름차순
            var ordered = draws.OrderBy(d => d.drwNo).ToList();

            int[] lastAppear = Enumerable.Repeat(-1, 46).ToArray();
            int[] currentStreak = new int[46];

            foreach (var d in ordered)
            {
                int drawIndex = d.drwNo;
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                var presentSet = nums.ToHashSet();

                // 현재 회차 이전의 회차만 사용하여 Label 누수를 방지한다.
                var window = ordered.Where(x => x.drwNo >= drawIndex - K && x.drwNo < drawIndex);

                for (int n = 1; n <= 45; n++)
                {
                    int gap = (lastAppear[n] < 0) ? K + 5 : (drawIndex - lastAppear[n]);
                    int freqK = window.Count(w => w.drwtNo1 == n || w.drwtNo2 == n || w.drwtNo3 == n || w.drwtNo4 == n || w.drwtNo5 == n || w.drwtNo6 == n);
                    float movingAvg = (float)freqK / Math.Max(1, K);

                    bool appearsNow = presentSet.Contains(n);
                    int streakBeforeDraw = currentStreak[n];

                    yield return new NumberOccurrenceData
                    {
                        DrawIndex = drawIndex,
                        Number = n,
                        GapSinceLast = gap,
                        FrequencyLastK = freqK,
                        MovingAvgK = movingAvg,
                        RecentStreak = streakBeforeDraw,
                        Label = appearsNow
                    };

                    if (appearsNow) lastAppear[n] = drawIndex;
                    currentStreak[n] = appearsNow ? streakBeforeDraw + 1 : 0;
                }
            }
        }

        // ===[ 특징 생성: 예측용 (마지막 회차 이후 nextDrawIndex에 대해 1..45) ]=========
        private static IEnumerable<NumberOccurrenceData> BuildPredictionFeatures(List<LottoMaster> draws, int K, int nextDrawIndex)
        {
            if (draws == null || draws.Count == 0) yield break;

            var ordered = draws.OrderBy(d => d.drwNo).ToList();
            int lastDrawNo = ordered[^1].drwNo;

            // K윈도 최근 창
            var lastKWindow = ordered.Where(d => d.drwNo > lastDrawNo - K).ToList();

            // 마지막 상태 계산(마지막 회차까지 반영)
            int[] lastAppear = Enumerable.Repeat(-1, 46).ToArray();
            int[] streak = new int[46];

            foreach (var d in ordered)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                var set = nums.ToHashSet();
                for (int n = 1; n <= 45; n++)
                {
                    if (set.Contains(n))
                    {
                        streak[n] = streak[n] + 1;
                        lastAppear[n] = d.drwNo;
                    }
                    else
                    {
                        streak[n] = 0;
                    }
                }
            }

            for (int n = 1; n <= 45; n++)
            {
                int gap = (lastAppear[n] < 0) ? K + 5 : (nextDrawIndex - lastAppear[n]);
                int freqK = lastKWindow.Count(w => w.drwtNo1 == n || w.drwtNo2 == n || w.drwtNo3 == n || w.drwtNo4 == n || w.drwtNo5 == n || w.drwtNo6 == n);
                float movingAvg = (float)freqK / Math.Max(1, K);

                yield return new NumberOccurrenceData
                {
                    DrawIndex = nextDrawIndex,
                    Number = n,
                    GapSinceLast = gap,
                    FrequencyLastK = freqK,
                    MovingAvgK = movingAvg,
                    RecentStreak = streak[n],
                    Label = false
                };
            }
        }

        // ===[ 초기 학습 ]==============================================================
        public void TrainInitialModel(List<LottoMaster> allDraws, int analysisCount, int K)
        {
            if (allDraws == null || allDraws.Count == 0)
                throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var ordered = allDraws.OrderBy(d => d.drwNo).ToList();
            int firstTrainingIndex = Math.Max(0, ordered.Count - Math.Max(1, analysisCount));
            int firstTrainingDrawNo = ordered[firstTrainingIndex].drwNo;

            _pipeline = BuildPipeline();
            // 특징 계산은 전체 이력로 수행하고, 학습 대상 회차만 최근 구간으로 제한한다.
            var features = BuildTrainingFeatures(ordered, K)
                .Where(r => r.DrawIndex >= firstTrainingDrawNo);
            _trainingData = _mlContext.Data.LoadFromEnumerable(features);
            _mlModel = _pipeline.Fit(_trainingData);

            _mlTrainedUpToDrawNo = ordered[^1].drwNo;
            _mlLastTrainDrawCount = ordered.Count;
            _mlKForTraining = K;
            _mlAnalysisCount = analysisCount;
            _mlDataSignature = BuildDataSignature(ordered);
        }

        // ===[ 신규 회차 반영 (증분 시뮬레이션: Append + Refit) ]======================
        public void UpdateModelWithNewDraw(LottoMaster newDraw, IEnumerable<LottoMaster> historyForFeatures, int K)
        {
            if (_pipeline == null || _mlModel == null)
            {
                // 파이프라인/모델이 없다면 전체 초기 학습 필요
                var list = historyForFeatures?.OrderBy(d => d.drwNo).ToList() ?? new List<LottoMaster>();
                list.Add(newDraw);
                TrainInitialModel(list, list.Count, K);
                return;
            }

            // FastTree는 partial_fit을 지원하지 않으므로 새 회차 반영 시 전체 이력으로 재학습한다.
            var history = historyForFeatures?.OrderBy(d => d.drwNo).ToList() ?? new List<LottoMaster>();
            if (!history.Any(d => d.drwNo == newDraw.drwNo)) history.Add(newDraw);
            TrainInitialModel(history, history.Count, K);
        }

        // ===[ 다음 회차 번호별 등장 확률 예측 ]=========================================
        public Dictionary<int, float> PredictNextDraw(int lastDrawNo, List<LottoMaster> allDraws, int K)
        {
            if (_mlModel == null) throw new InvalidOperationException("ML 모델이 준비되지 않았습니다.");

            var predictRows = BuildPredictionFeatures(allDraws, K, lastDrawNo + 1);
            var predictDataView = _mlContext.Data.LoadFromEnumerable(predictRows);
            var scored = _mlModel.Transform(predictDataView);

            // "Probability" 컬럼 사용 (BinaryClassification 공통 스키마)
            var probCol = scored.GetColumn<float>("Probability").ToArray();
            return Enumerable.Range(1, 45).ToDictionary(i => i, i => probCol[i - 1]);
        }

        private static string BuildDataSignature(IEnumerable<LottoMaster> draws)
        {
            return string.Join("|", draws.OrderBy(d => d.drwNo).Select(d =>
                $"{d.drwNo}:{d.drwtNo1},{d.drwtNo2},{d.drwtNo3},{d.drwtNo4},{d.drwtNo5},{d.drwtNo6}"));
        }

        public sealed class BacktestResult
        {
            public int TestedDraws { get; init; }
            public double AverageHits { get; init; }
            public double Top6Coverage { get; init; }
            public string Summary =>
                $"테스트 회차: {TestedDraws}, 평균 적중 수: {AverageHits:F3}, " +
                $"상위 6개 중 실제 번호 포함률: {Top6Coverage:P2}";
        }

        // 시간 순서를 보존한 백테스트. 각 회차는 직전 회차까지만 학습하고 예측한다.
        // UI에서 필요할 때 호출하여 단순 빈도 방식과 비교할 수 있다.
        public BacktestResult RunTimeSeriesBacktest(
            List<LottoMaster> allDraws, int K = 50, int minimumHistory = 100, int maxTestDraws = 100)
        {
            var ordered = allDraws?.OrderBy(d => d.drwNo).ToList() ?? new List<LottoMaster>();
            if (ordered.Count <= minimumHistory)
                throw new InvalidOperationException("백테스트에 필요한 회차 수가 부족합니다.");

            int start = Math.Max(minimumHistory, ordered.Count - Math.Max(1, maxTestDraws));
            double hitSum = 0;
            double coverageSum = 0;
            int tested = 0;

            for (int i = start; i < ordered.Count; i++)
            {
                var history = ordered.Take(i).ToList();
                var actual = new HashSet<int>(new[]
                {
                    ordered[i].drwtNo1, ordered[i].drwtNo2, ordered[i].drwtNo3,
                    ordered[i].drwtNo4, ordered[i].drwtNo5, ordered[i].drwtNo6
                });

                TrainInitialModel(history, history.Count, K);
                var scores = PredictNextDraw(history[^1].drwNo, history, K);
                var top6 = scores.OrderByDescending(x => x.Value).Take(6).Select(x => x.Key).ToHashSet();
                int hits = top6.Count(actual.Contains);

                hitSum += hits;
                coverageSum += hits / 6.0;
                tested++;
            }

            return new BacktestResult
            {
                TestedDraws = tested,
                AverageHits = tested == 0 ? 0 : hitSum / tested,
                Top6Coverage = tested == 0 ? 0 : coverageSum / tested
            };
        }

        // ===[ 모델 보장: analysisCount/K 기준으로 최신 상태 유지 ]====================
        private async Task EnsureMlModelAsync(List<LottoMaster> allDraws, int analysisCount, int K)
        {
            if (allDraws == null || allDraws.Count == 0)
                throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var ordered = allDraws.OrderBy(d => d.drwNo).ToList();

            int lastDrawNo = ordered[^1].drwNo;

            // 조건: 모델 없음, 학습 데이터 없음, 분석윈도 마지막 회차가 달라짐, K가 달라짐 → 재학습
            bool needRetrain =
                _mlModel == null ||
                _trainingData == null ||
                _mlTrainedUpToDrawNo != lastDrawNo ||
                _mlKForTraining != K ||
                _mlAnalysisCount != analysisCount ||
                _mlDataSignature != BuildDataSignature(ordered);

            if (needRetrain)
            {
                await Task.Run(() => TrainInitialModel(ordered, analysisCount, K));
            }
        }

        // 예측 버튼 (디자이너에 buttonPredict / checkBoxUseML / checkBox2 존재 가정)
        private async void buttonPredict_Click(object sender, EventArgs e)
        {
            // 새 회차가 DB에 들어온 경우 이전 예측을 먼저 평가하여 누적 학습한다.
            try
            {
                int evaluated = await PatternLearningPersistence.EvaluatePendingAsync(1);
                // 저장된 예측을 평가한 회차는 같은 실행에서 과거 학습으로 다시 처리하지 않는다.
                if (evaluated == 0)
                    await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10);
                await RefreshPatternLearningLabelAsync();
            }
            catch { }
            // predictionCount: 생성하고 싶은 예측 조합 수 (TextBox4)
            if (!int.TryParse(textBox4.Text, out int rowCount) || rowCount < 1)
            {
                MessageBox.Show("1 이상 숫자로 입력하세요.");
                textBox4.Focus();
                return;
            }

            // analysisCount: 통계/학습에 사용할 최근 회차 수 (TextBox5)
            int analysisCount;
            if (!int.TryParse(textBox5.Text, out analysisCount) || analysisCount <= 0)
            {
                analysisCount = await GetDefaultSampleCountAsync();// 전체 회차 사용
                if (analysisCount <= 0) analysisCount = 1; // 안전장치
                textBox5.Text = analysisCount.ToString(); // 기본값을 UI에 반영
            }

            // PatternScore 임계값 (textBox6)
            double patternThreshold = 0.0;
            if (!string.IsNullOrWhiteSpace(textBox6.Text))
            {
                if (!double.TryParse(textBox6.Text, out patternThreshold) || patternThreshold < 0)
                {
                    MessageBox.Show("PatternScore 임계값을 숫자로 입력하세요 (0 이상).");
                    textBox6.Focus();
                    return;
                }
            }

            // 후보 풀은 항상 1~45 전체 사용
            int topCount = 45;

            bool enforceEvenOdd = checkBox2.Checked; // 홀3 짝3 강제

            using var pf = new ProgressForm(checkBoxUseML.Checked ? "ML 기반 예측 생성 중..." : "패턴 기반 예측 생성 중...");
            pf.Show(this);
            await Task.Yield();
            buttonPredict.Enabled = false;

            try
            {
                _lastGenHint = null; // 힌트 초기화

                // 변경 사항: 생성 개수로 rowCount 사용
                int predictionCount = rowCount;

                List<int[]> result;
                if (checkBoxUseML.Checked)
                {
                    // ML 기반을 백그라운드에서 실행
                    result = await Task.Run(() =>
                        GeneratePredictionsWithMLAsync(
                            predictionCount,
                            topCount,
                            analysisCount,
                            pf,
                            enforceEvenOdd,
                            K: 50,
                            pairPenalty: 0.4,
                            maxAttemptsPerCombo: 300,
                            patternScoreThreshold: patternThreshold // <-- 선언된 변수 name 사용
                        ), pf.Token);
                }
                else
                {
                    // 패턴 기반을 백그라운드에서 실행
                    result = await Task.Run(() =>
                        GeneratePredictionsAsync(
                            topCount,
                            predictionCount,
                            analysisCount,
                            pf,
                            200,
                            0.5,
                            enforceEvenOdd,
                            patternScoreThreshold: patternThreshold // <-- 동일하게 통일
                        ), pf.Token);
                }

                var displayWeights = await PatternLearningPersistence.GetWeightsAsync();
                int latestDraw = 0;
                LottoMaster? latestDrawRow = null;
                using (var scoreDb = new DatabaseContext())
                {
                    latestDraw = await scoreDb.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0;
                    if (latestDraw > 0) latestDrawRow = await scoreDb.LottoMaster.FirstAsync(x => x.drwNo == latestDraw);
                }
                var displayTransitions = latestDraw > 0
                    ? await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(latestDrawRow!).Key)
                    : new Dictionary<string, double>();
                dataGridView3.DataSource = result.Select(r =>
                {
                    string pk = PatternLearningPersistence.GetComboPatternKey(r);
                    double pw = displayWeights.TryGetValue(pk, out var p) ? p : 1.0;
                    double tw = displayTransitions.TryGetValue(pk, out var t) ? t : 1.0;
                    return new
                    {
                        no1 = r[0],
                        no2 = r[1],
                        no3 = r[2],
                        no4 = r[3],
                        no5 = r[4],
                        no6 = r[5],
                        PatternKey = pk,
                        PatternDescription = PatternLearningPersistence.GetComboPatternDescription(r),
                        PatternWeight = pw.ToString("F3"),
                        TransitionWeight = tw.ToString("F3"),
                        PatternScore = (pw * .65 + tw * .35).ToString("F3")
                    };
                }).ToList();

                // 예측 결과를 자동 보관하여 사용자가 별도 저장을 하지 않아도
                // 다음 회차 당첨 결과와 비교·학습할 수 있도록 한다.
                await SaveGeneratedPredictionsAsync(result);

                // 당첨DB에 존재하는 조합 표시
                await MarkDuplicatesOnGridAsync(
                    dataGridView3,
                    new[] { "no1", "no2", "no3", "no4", "no5", "no6" },
                    markColumnName: "IsWon"
                );

                if (result.Count == 0)
                {
                    MessageBox.Show(_lastGenHint ?? "생성 조건이 엄격하여 조합을 만들 수 없습니다. topCount를 늘리거나 홀짝 조건을 해제해 보세요.");
                }
                else
                {
                    MessageBox.Show($"예측 조합 {result.Count}개 생성 완료.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("예측 중 오류: " + ex.Message);
            }
            finally
            {
                buttonPredict.Enabled = true;
                pf.Close();
            }
        }

        private async Task SaveGeneratedPredictionsAsync(List<int[]> predictions)
        {
            if (predictions == null || predictions.Count == 0) return;
            using var context = new DatabaseContext();
            int targetDrawNo = (await context.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0) + 1;
            string source = checkBoxUseML.Checked ? "ML" : "Pattern";
            var savedWeights = await PatternLearningPersistence.GetWeightsAsync();
            var lastDraw = await context.LottoMaster.OrderByDescending(x => x.drwNo).FirstOrDefaultAsync();
            var savedTransitions = lastDraw == null ? new Dictionary<string, double>() :
                await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(lastDraw).Key);
            var keys = new HashSet<string>(await context.RecommendedCombos
                .Where(x => x.TargetDrawNo == targetDrawNo && x.SourceType == source)
                .Select(x => x.ComboKey).ToListAsync());

            foreach (var raw in predictions)
            {
                var n = raw.OrderBy(x => x).ToArray();
                string key = string.Join("-", n);
                if (!keys.Add(key)) continue;
                string patternKey = PatternLearningPersistence.GetComboPatternKey(n);
                double pw = savedWeights.TryGetValue(patternKey, out var p) ? p : 1.0;
                double tw = savedTransitions.TryGetValue(patternKey, out var t) ? t : 1.0;
                context.RecommendedCombos.Add(new RecommendedCombo
                {
                    BatchName = $"자동-{targetDrawNo}회",
                    SourceType = source,
                    CreatedAt = DateTime.UtcNow,
                    No1 = n[0], No2 = n[1], No3 = n[2],
                    No4 = n[3], No5 = n[4], No6 = n[5],
                    ComboKey = key,
                    TargetDrawNo = targetDrawNo,
                    PatternKey = patternKey,
                    PatternScore = pw * .65 + tw * .35,
                    Evaluated = false,
                    Hits = 0
                });
            }
            await context.SaveChangesAsync();
        }

        // 패턴 기반 예측: generationCount(생성개수)와 analysisCount(최근 사용 회차) 분리
        private async Task<List<int[]>> GeneratePredictionsAsync(
    int topCount,
    int generationCount,
    int analysisCount,
    ProgressForm pf,
    int maxAttemptsPerCombo = 200,
    double pairPenalty = 0.5,
    bool enforceEvenOdd = false,
    double patternScoreThreshold = 0.0,
    int maxModelRetries = 2,
    int retrainAfterRounds = 3)
        {
            List<LottoMaster> allDraws;
            using (var context = new DatabaseContext())
            {
                allDraws = await context.LottoMaster.OrderBy(d => d.drwNo).ToListAsync();
            }
            if (allDraws.Count == 0) throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            if (analysisCount < allDraws.Count)
                allDraws = allDraws.Skip(allDraws.Count - analysisCount).ToList();

            var existingCombos = new HashSet<string>(allDraws.Select(d =>
            {
                var arr = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                Array.Sort(arr);
                return string.Join("-", arr);
            }));

            int[] numberFreq = new int[46];
            foreach (var d in allDraws)
            {
                numberFreq[d.drwtNo1]++; numberFreq[d.drwtNo2]++; numberFreq[d.drwtNo3]++;
                numberFreq[d.drwtNo4]++; numberFreq[d.drwtNo5]++; numberFreq[d.drwtNo6]++;
            }

            int[,] pairFreq = new int[46, 46];
            foreach (var d in allDraws)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                        pairFreq[nums[i], nums[j]]++;
            }

            int maxPairFreq = 0;
            for (int i = 1; i <= 45; i++)
                for (int j = i + 1; j <= 45; j++)
                    if (pairFreq[i, j] > maxPairFreq) maxPairFreq = pairFreq[i, j];

            var topNumbers = Enumerable.Range(1, 45)
                .OrderByDescending(n => numberFreq[n])
                .Take(topCount)
                .ToArray();

            int evenPool = topNumbers.Count(n => n % 2 == 0);
            int oddPool = topNumbers.Length - evenPool;
            if (enforceEvenOdd && (evenPool < 3 || oddPool < 3))
            {
                _lastGenHint = $"홀짝 3:3 불가: 후보 짝 {evenPool}, 홀 {oddPool}. topCount 증가 또는 조건 해제.";
                return new List<int[]>();
            }

            int totalSingleFreq = topNumbers.Sum(n => numberFreq[n]);
            var rnd = new Random();

            var patternWeights = await PatternLearningPersistence.GetWeightsAsync();
            var transitionWeights = await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(allDraws[^1]).Key);

            var predictions = new List<int[]>();
            int parityFails = 0, existedHits = 0, dupHits = 0, incomplete = 0;

            pf.SetDeterminate(generationCount);

            int modelRetries = 0;
            int rounds = 0;

            while (predictions.Count < generationCount)
            {
                if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                rounds++;
                int attempts = 0;
                int effectiveAttemptsLimit = generationCount * maxAttemptsPerCombo;
                if (patternScoreThreshold > 0.0) effectiveAttemptsLimit *= 5;

                while (predictions.Count < generationCount && attempts < effectiveAttemptsLimit)
                {
                    if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                    attempts++;
                    var selected = new List<int>();

                    for (int pos = 0; pos < 6; pos++)
                    {
                        var candidates = topNumbers.Where(n => !selected.Contains(n)).ToList();
                        if (candidates.Count == 0) break;

                        var weighted = new List<(int num, double w)>();
                        foreach (var c in candidates)
                        {
                            double baseWeight = (double)numberFreq[c] / (totalSingleFreq == 0 ? 1 : totalSingleFreq);
                            double pairPenaltyFactor = 0.0;
                            if (selected.Count > 0 && maxPairFreq > 0)
                            {
                                double avgPair = selected
                                    .Select(s =>
                                    {
                                        int a = Math.Min(s, c);
                                        int b = Math.Max(s, c);
                                        return pairFreq[a, b];
                                    })
                                    .Average();
                                pairPenaltyFactor = (avgPair / maxPairFreq) * pairPenalty;
                            }
                            double finalWeight = Math.Max(0.000001, baseWeight - pairPenaltyFactor);
                            weighted.Add((c, finalWeight));
                        }

                        double sumW = weighted.Sum(w => w.w);
                        double r = rnd.NextDouble() * sumW;
                        double acc = 0;
                        int chosen = weighted[0].num;
                        foreach (var (num, w) in weighted)
                        {
                            acc += w;
                            if (acc >= r) { chosen = num; break; }
                        }
                        selected.Add(chosen);
                    }

                    if (selected.Count != 6) { incomplete++; continue; }

                    if (enforceEvenOdd && selected.Count(n => n % 2 == 0) != 3)
                    {
                        parityFails++; continue;
                    }

                    selected.Sort();
                    string key = string.Join("-", selected);
                    string patternKey = PatternLearningPersistence.GetComboPatternKey(selected);

                    double patternWeight = patternWeights.TryGetValue(patternKey, out var pw) ? pw : 1.0;
                    double transitionWeight = transitionWeights.TryGetValue(patternKey, out var tw) ? tw : 1.0;
                    double patternScore = patternWeight * 0.65 + transitionWeight * 0.35;

                    if (patternWeights.TryGetValue(patternKey, out var _pw) && rnd.NextDouble() > patternWeight / 4.0)
                        continue;
                    if (transitionWeights.Count > 0 && transitionWeights.TryGetValue(patternKey, out var _tw)
                        && rnd.NextDouble() > Math.Min(1.0, transitionWeight / 4.0)) continue;

                    if (patternScore < patternScoreThreshold)
                        continue;

                    if (existingCombos.Contains(key)) { existedHits++; continue; }
                    if (predictions.Any(p => p.SequenceEqual(selected))) { dupHits++; continue; }

                    predictions.Add(selected.ToArray());
                    pf.Report(predictions.Count, generationCount, $"생성 {predictions.Count}/{generationCount}");

                    // 주기적으로 UI 제어권 반환하여 Cancel 클릭을 처리하게 함
                    if ((attempts & 0x3F) == 0)
                    {
                        await Task.Yield();
                        if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                    }
                }

                if (pf.IsCancellationRequested) break;
                if (predictions.Count >= generationCount) break;

                if (rounds >= retrainAfterRounds && modelRetries < maxModelRetries)
                {
                    if (pf.IsCancellationRequested) break;
                    modelRetries++;
                    try
                    {
                        pf.SetMessage($"패턴 DB 갱신 시도 {modelRetries}...");
                        // 패턴 학습은 DB 기반 비동기 호출
                        if (pf.IsCancellationRequested) break;
                        int learned = await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10);
                        if (pf.IsCancellationRequested) break;
                        patternWeights = await PatternLearningPersistence.GetWeightsAsync();
                        transitionWeights = await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(allDraws[^1]).Key);
                        pf.SetMessage($"모델 갱신 완료({modelRetries}). 다시 생성 시도 중...");
                        maxAttemptsPerCombo = (int)(maxAttemptsPerCombo * 1.5);
                        continue;
                    }
                    catch (OperationCanceledException)
                    {
                        _lastGenHint = "재학습 취소됨";
                        break;
                    }
                    catch
                    {
                        break;
                    }
                }

                break;
            }

            if (predictions.Count == 0 && string.IsNullOrEmpty(_lastGenHint))
            {
                _lastGenHint =
                    $"생성 실패 통계 - 홀짝불일치:{parityFails}, 과거일치:{existedHits}, 중복:{dupHits}, 불완전:{incomplete}.";
            }

            predictions = predictions.OrderByDescending(p =>
            {
                string pk = PatternLearningPersistence.GetComboPatternKey(p);
                double w = patternWeights.TryGetValue(pk, out var pw) ? pw : 1.0;
                double t = transitionWeights.TryGetValue(pk, out var tw) ? tw : 1.0;
                return w * 0.65 + t * 0.35;
            }).ToList();

            return predictions;
        }

        // ===[ GeneratePredictionsWithMLAsync 교체 ]====================================
        private async Task<List<int[]>> GeneratePredictionsWithMLAsync(
    int generationCount,
    int topCount,
    int analysisCount,
    ProgressForm pf,
    bool enforceEvenOdd,
    int K = 50,
    double pairPenalty = 0.4,
    int maxAttemptsPerCombo = 300,
    double patternScoreThreshold = 0.0,
    int maxModelRetries = 2,
    int retrainAfterRounds = 3)
        {
            List<LottoMaster> allDraws;
            using (var context = new DatabaseContext())
            {
                allDraws = await context.LottoMaster.OrderBy(d => d.drwNo).ToListAsync();
            }
            if (allDraws.Count == 0) throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var drawsForAnalysis = allDraws;
            if (analysisCount < drawsForAnalysis.Count)
                drawsForAnalysis = drawsForAnalysis.Skip(drawsForAnalysis.Count - analysisCount).ToList();

            await EnsureMlModelAsync(drawsForAnalysis, analysisCount, K);
            if (pf.IsCancellationRequested) return new List<int[]>();

            int lastDrawNo = allDraws.Max(d => d.drwNo);
            var numberProb = PredictNextDraw(lastDrawNo, allDraws, K);

            var existingCombos = new HashSet<string>(allDraws.Select(d =>
            {
                var arr = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                Array.Sort(arr);
                return string.Join("-", arr);
            }));

            int[,] pairFreq = new int[46, 46];
            foreach (var d in allDraws)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                        pairFreq[nums[i], nums[j]]++;
            }
            int maxPairFreq = 0;
            for (int i = 1; i <= 45; i++)
                for (int j = i + 1; j <= 45; j++)
                    if (pairFreq[i, j] > maxPairFreq) maxPairFreq = pairFreq[i, j];

            int currentTopCount = Math.Min(Math.Max(6, topCount), 45);
            double currentPairPenalty = pairPenalty;
            int currentMaxAttemptsPerCombo = maxAttemptsPerCombo;
            bool parityEnabled = enforceEvenOdd;
            int relaxTier = 0;
            const int maxRelaxTier = 6;

            int parityFailsTotal = 0, existedHitsTotal = 0, dupHitsTotal = 0, incompleteTotal = 0;

            var predictions = new List<int[]>();
            var predictionKeySet = new HashSet<string>();
            var rnd = new Random();
            var patternWeights = await PatternLearningPersistence.GetWeightsAsync();
            var transitionWeights = await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(allDraws[^1]).Key);

            pf.SetDeterminate(generationCount);

            int modelRetries = 0;
            int rounds = 0;

            while (predictions.Count < generationCount)
            {
                if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                rounds++;
                relaxTier = 0;
                currentTopCount = Math.Min(Math.Max(6, topCount), 45);
                currentPairPenalty = pairPenalty;
                currentMaxAttemptsPerCombo = maxAttemptsPerCombo;
                parityEnabled = enforceEvenOdd;

                while (predictions.Count < generationCount && relaxTier <= maxRelaxTier)
                {
                    if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }

                    var candidatePool = numberProb
                        .OrderByDescending(kv => kv.Value)
                        .Take(currentTopCount)
                        .Select(kv => kv.Key)
                        .ToArray();

                    if (parityEnabled)
                    {
                        int evenPool = candidatePool.Count(n => n % 2 == 0);
                        int oddPool = candidatePool.Length - evenPool;
                        if (evenPool < 3 || oddPool < 3)
                        {
                            if (currentTopCount < 45)
                            {
                                currentTopCount = Math.Min(45, currentTopCount + 5);
                                continue;
                            }
                            else
                            {
                                parityEnabled = false;
                            }
                        }
                    }

                    int attempts = 0;
                    int attemptsLimit = generationCount * currentMaxAttemptsPerCombo;
                    if (patternScoreThreshold > 0.0) attemptsLimit *= 5;

                    while (predictions.Count < generationCount && attempts < attemptsLimit)
                    {
                        if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                        attempts++;
                        var selected = new List<int>();

                        for (int pos = 0; pos < 6; pos++)
                        {
                            var candidates = candidatePool.Where(x => !selected.Contains(x)).ToList();
                            if (candidates.Count == 0) break;

                            var weighted = new List<(int num, double w)>();
                            foreach (var c in candidates)
                            {
                                double baseWeight = numberProb[c];
                                double penalty = 0.0;
                                if (selected.Count > 0 && maxPairFreq > 0 && currentPairPenalty > 0)
                                {
                                    double avgPair = selected
                                        .Select(s =>
                                        {
                                            int a = Math.Min(s, c);
                                            int b = Math.Max(s, c);
                                            return pairFreq[a, b];
                                        })
                                        .Average();
                                    penalty = (avgPair / maxPairFreq) * currentPairPenalty;
                                }
                                double finalW = Math.Max(0.000001, baseWeight - penalty);
                                weighted.Add((c, finalW));
                            }

                            double sum = weighted.Sum(w => w.w);
                            double r = rnd.NextDouble() * sum;
                            double acc = 0;
                            int chosen = weighted[0].num;
                            foreach (var (num, w) in weighted)
                            {
                                acc += w;
                                if (acc >= r)
                                {
                                    chosen = num;
                                    break;
                                }
                            }
                            selected.Add(chosen);
                        }

                        if (selected.Count != 6) { incompleteTotal++; continue; }

                        if (parityEnabled && selected.Count(n => n % 2 == 0) != 3)
                        {
                            parityFailsTotal++; continue;
                        }

                        selected.Sort();
                        string key = string.Join("-", selected);
                        string patternKey = PatternLearningPersistence.GetComboPatternKey(selected);

                        double patternWeight = patternWeights.TryGetValue(patternKey, out var pw) ? pw : 1.0;
                        double transitionWeight = transitionWeights.TryGetValue(patternKey, out var tw) ? tw : 1.0;
                        double patternScore = patternWeight * 0.65 + transitionWeight * 0.35;

                        if (patternWeights.TryGetValue(patternKey, out var _pw) && rnd.NextDouble() > patternWeight / 4.0)
                            continue;
                        if (transitionWeights.Count > 0 && transitionWeights.TryGetValue(patternKey, out var _tw)
                            && rnd.NextDouble() > Math.Min(1.0, transitionWeight / 4.0)) continue;

                        if (patternScore < patternScoreThreshold)
                        {
                            continue;
                        }

                        if (existingCombos.Contains(key)) { existedHitsTotal++; continue; }
                        if (predictionKeySet.Contains(key)) { dupHitsTotal++; continue; }

                        predictions.Add(selected.ToArray());
                        predictionKeySet.Add(key);
                        pf.Report(predictions.Count, generationCount, $"ML 생성 {predictions.Count}/{generationCount}");

                        if ((attempts & 0x3F) == 0)
                        {
                            await Task.Yield();
                            if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                        }
                    }

                    if (pf.IsCancellationRequested) break;
                    if (predictions.Count >= generationCount) break;

                    relaxTier++;
                    switch (relaxTier)
                    {
                        case 1: currentTopCount = Math.Min(45, currentTopCount + 5); break;
                        case 2: currentPairPenalty *= 0.7; break;
                        case 3: currentMaxAttemptsPerCombo = (int)(currentMaxAttemptsPerCombo * 1.5); break;
                        case 4: currentTopCount = 45; break;
                        case 5: currentPairPenalty = Math.Min(currentPairPenalty, 0.1); break;
                        case 6: parityEnabled = false; break;
                    }
                }

                if (pf.IsCancellationRequested) break;
                if (predictions.Count < generationCount)
                {
                    var fillPool = numberProb
                        .OrderByDescending(kv => kv.Value)
                        .Select(kv => kv.Key)
                        .ToArray();

                    while (predictions.Count < generationCount)
                    {
                        if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                        var pick = fillPool
                            .OrderBy(_ => rnd.Next())
                            .Take(6)
                            .OrderBy(n => n)
                            .ToArray();

                        string key = string.Join("-", pick);
                        if (existingCombos.Contains(key) || predictionKeySet.Contains(key)) continue;
                        if (parityEnabled && pick.Count(n => n % 2 == 0) != 3) continue;

                        string patternKey = PatternLearningPersistence.GetComboPatternKey(pick);
                        double patternWeight = patternWeights.TryGetValue(patternKey, out var pw2) ? pw2 : 1.0;
                        double transitionWeight = transitionWeights.TryGetValue(patternKey, out var tw2) ? tw2 : 1.0;
                        double patternScore = patternWeight * 0.65 + transitionWeight * 0.35;

                        if (patternScore >= patternScoreThreshold)
                        {
                            predictions.Add(pick);
                            predictionKeySet.Add(key);
                        }

                        if (predictionKeySet.Count > generationCount * 50) break;
                        await Task.Yield();
                    }
                }

                if (predictions.Count >= generationCount) break;

                if (rounds >= retrainAfterRounds && modelRetries < maxModelRetries)
                {
                    if (pf.IsCancellationRequested) break;
                    modelRetries++;
                    int altK = Math.Max(10, K / (modelRetries + 1));
                    pf.SetMessage($"모델 재학습 시도 {modelRetries} - K={altK}...");
                    try
                    {
                        // TrainInitialModel은 CPU 작업 → 취소 토큰 전달
                        await Task.Run(() =>
                        {
                            if (pf.Token.IsCancellationRequested) throw new OperationCanceledException(pf.Token);
                            TrainInitialModel(allDraws, analysisCount, altK);
                        }, pf.Token);

                        if (pf.IsCancellationRequested) break;
                        numberProb = PredictNextDraw(lastDrawNo, allDraws, altK);
                        patternWeights = await PatternLearningPersistence.GetWeightsAsync();
                        transitionWeights = await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(allDraws[^1]).Key);
                        continue;
                    }
                    catch (OperationCanceledException)
                    {
                        _lastGenHint = "재학습 취소됨";
                        break;
                    }
                    catch (Exception ex)
                    {
                        _lastGenHint = $"모델 재학습 실패: {ex.Message}";
                        break;
                    }
                }

                break;
            }

            if (predictions.Count > generationCount)
                predictions = predictions.Take(generationCount).ToList();

            if (string.IsNullOrWhiteSpace(_lastGenHint))
                _lastGenHint =
                    $"자동완화 단계:{relaxTier}, 최종 topCount:{Math.Min(currentTopCount, 45)}, pairPenalty:{currentPairPenalty:F3}.";

            predictions = predictions.OrderByDescending(p =>
            {
                string pk = PatternLearningPersistence.GetComboPatternKey(p);
                double w = patternWeights.TryGetValue(pk, out var pw) ? pw : 1.0;
                double t = transitionWeights.TryGetValue(pk, out var tw) ? tw : 1.0;
                return w * 0.65 + t * 0.35;
            }).ToList();

            return predictions;
        }


        // ML 학습용 데이터 구조
        private class NumberOccurrenceData
        {
            public float DrawIndex { get; set; }
            public float Number { get; set; }
            public float GapSinceLast { get; set; }
            public float FrequencyLastK { get; set; }
            public float MovingAvgK { get; set; }
            public float RecentStreak { get; set; }
            public bool Label { get; set; }
        }

        private class NumberOccurrencePrediction
        {
            [ColumnName("PredictedLabel")] public bool PredictedLabel { get; set; }
            public float Probability { get; set; }
            public float Score { get; set; }
        }

        // ML 모델 학습
        private ITransformer TrainModel(List<LottoMaster> draws, int K)
        {
            if (_mlModel != null && _mlLastTrainDrawCount == draws.Count) return _mlModel;

            var data = new List<NumberOccurrenceData>();
            int[] lastAppear = Enumerable.Repeat(-1, 46).ToArray();
            int[] currentStreak = new int[46];

            for (int idx = 0; idx < draws.Count; idx++)
            {
                var d = draws[idx];
                int drawIndex = d.drwNo;
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                var presentSet = nums.ToHashSet();

                IEnumerable<LottoMaster> window = draws.Where(x => x.drwNo >= drawIndex - K + 1 && x.drwNo <= drawIndex);

                for (int n = 1; n <= 45; n++)
                {
                    int gap = (lastAppear[n] < 0) ? K + 5 : (drawIndex - lastAppear[n]);
                    int freqK = window.Count(w => w.drwtNo1 == n || w.drwtNo2 == n || w.drwtNo3 == n || w.drwtNo4 == n || w.drwtNo5 == n || w.drwtNo6 == n);
                    float movingAvg = (float)freqK / Math.Max(1, K);

                    bool appearsNow = presentSet.Contains(n);
                    currentStreak[n] = appearsNow ? currentStreak[n] + 1 : 0;

                    data.Add(new NumberOccurrenceData
                    {
                        DrawIndex = drawIndex,
                        Number = n,
                        GapSinceLast = gap,
                        FrequencyLastK = freqK,
                        MovingAvgK = movingAvg,
                        RecentStreak = currentStreak[n],
                        Label = appearsNow
                    });

                    if (appearsNow) lastAppear[n] = drawIndex;
                }
            }

            var trainData = _mlContext.Data.LoadFromEnumerable(data);

            // 위에서 만든 파이프라인 재사용
            var pipeline = BuildPipeline();
            _mlModel = pipeline.Fit(trainData);

            _mlLastTrainDrawCount = draws.Count;
            return _mlModel;
        }

        // ML 기반 예측 (다음 회차 번호 등장 확률 추정 후 조합 생성)
        /*
        private async Task<List<int[]>> GeneratePredictionsWithMLAsync(int sampleCount, int topCount, ProgressForm pf, bool enforceEvenOdd, int K = 50, double pairPenalty = 0.4, int maxAttemptsPerCombo = 300)
        {
            List<LottoMaster> allDraws;
            using (var context = new DatabaseContext())
            {
                allDraws = await context.LottoMaster.OrderBy(d => d.drwNo).ToListAsync();
            }
            if (allDraws.Count == 0) throw new InvalidOperationException("DB에 담첨 기록이 없습니다.");

            // 모델 학습
            TrainModel(allDraws, K);

            // 마지막 회차 번호 기반으로 다음 회차용 특징 계산
            int lastDrawNo = allDraws.Max(d => d.drwNo);
            var lastKWindow = allDraws.Where(d => d.drwNo > lastDrawNo - K).ToList();

            // 특징 재계산(다음 회차 시점)
            int[] lastAppear = Enumerable.Repeat(-1, 46).ToArray();
            int[] streak = new int[46];
            foreach (var d in allDraws)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                var set = nums.ToHashSet();
                for (int n = 1; n <= 45; n++)
                {
                    if (set.Contains(n))
                    {
                        streak[n] = streak[n] + 1;
                        lastAppear[n] = d.drwNo;
                    }
                    else
                    {
                        streak[n] = 0;
                    }
                }
            }

            var predictRows = new List<NumberOccurrenceData>();
            foreach (int n in Enumerable.Range(1, 45))
            {
                int gap = (lastAppear[n] < 0) ? K + 5 : (lastDrawNo + 1 - lastAppear[n]);
                int freqK = lastKWindow.Count(w => w.drwtNo1 == n || w.drwtNo2 == n || w.drwtNo3 == n || w.drwtNo4 == n || w.drwtNo5 == n || w.drwtNo6 == n);
                float movingAvg = (float)freqK / Math.Max(1, K);
                predictRows.Add(new NumberOccurrenceData
                {
                    DrawIndex = lastDrawNo + 1,
                    Number = n,
                    GapSinceLast = gap,
                    FrequencyLastK = freqK,
                    MovingAvgK = movingAvg,
                    RecentStreak = streak[n],
                    Label = false
                });
            }

            var predictDataView = _mlContext.Data.LoadFromEnumerable(predictRows);
            var scored = _mlModel.Transform(predictDataView);
            var probCol = scored.GetColumn<float>("Probability").ToArray();
            Dictionary<int, float> numberProb = new();
            for (int i = 1; i <= 45; i++)
                numberProb[i] = probCol[i - 1];

            // 후보 풀: 확률 상위 topCount
            var candidatePool = numberProb
                .OrderByDescending(kv => kv.Value)
                .Take(topCount)
                .Select(kv => kv.Key)
                .ToArray();

            // 기존 조합 제외 HashSet
            var existingCombos = new HashSet<string>(allDraws.Select(d =>
            {
                var arr = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                Array.Sort(arr);
                return string.Join("-", arr);
            }));

            // 쌍 빈도 계산 (페널티)
            int[,] pairFreq = new int[46, 46];
            foreach (var d in allDraws)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                        pairFreq[nums[i], nums[j]]++;
            }
            int maxPairFreq = 0;
            for (int i = 1; i <= 45; i++)
                for (int j = i + 1; j <= 45; j++)
                    if (pairFreq[i, j] > maxPairFreq) maxPairFreq = pairFreq[i, j];

            var rnd = new Random();
            var predictions = new List<int[]>();
            int attempts = 0;
            pf.SetDeterminate(sampleCount);

            while (predictions.Count < sampleCount && attempts < sampleCount * maxAttemptsPerCombo)
            {
                attempts++;
                var selected = new List<int>();

                for (int pos = 0; pos < 6; pos++)
                {
                    var candidates = candidatePool.Where(x => !selected.Contains(x)).ToList();
                    if (candidates.Count == 0) break;

                    var weighted = new List<(int num, double w)>();
                    foreach (var c in candidates)
                    {
                        double baseWeight = numberProb[c];
                        double penalty = 0.0;
                        if (selected.Count > 0 && maxPairFreq > 0)
                        {
                            double avgPair = selected
                                .Select(s =>
                                {
                                    int a = Math.Min(s, c);
                                    int b = Math.Max(s, c);
                                    return pairFreq[a, b];
                                })
                                .Average();
                            penalty = (avgPair / maxPairFreq) * pairPenalty;
                        }
                        double finalW = Math.Max(0.000001, baseWeight - penalty);
                        weighted.Add((c, finalW));
                    }

                    double sum = weighted.Sum(w => w.w);
                    double r = rnd.NextDouble() * sum;
                    double acc = 0;
                    int chosen = weighted[0].num;
                    foreach (var (num, w) in weighted)
                    {
                        acc += w;
                        if (acc >= r)
                        {
                            chosen = num;
                            break;
                        }
                    }
                    selected.Add(chosen);
                }

                if (selected.Count == 6)
                {
                    if (enforceEvenOdd)
                    {
                        int evenCnt = selected.Count(n => n % 2 == 0);
                        if (evenCnt != 3) continue;
                    }
                    selected.Sort();
                    string key = string.Join("-", selected);
                    if (!existingCombos.Contains(key) && !predictions.Any(p => p.SequenceEqual(selected)))
                    {
                        predictions.Add(selected.ToArray());
                        pf.Report(predictions.Count, sampleCount, $"ML 생성 {predictions.Count}/{sampleCount}");
                    }
                }
            }

            return predictions;
        }
        */
        private static string BuildComboKey(params int[] nums)
        {
            Array.Sort(nums);
            return string.Join("-", nums);
        }

        private async Task<HashSet<string>> GetWinningComboKeysAsync()
        {
            using var context = new DatabaseContext();
            var all = await context.LottoMaster
                .Select(d => new { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 })
                .ToListAsync();

            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in all)
                set.Add(BuildComboKey(r.drwtNo1, r.drwtNo2, r.drwtNo3, r.drwtNo4, r.drwtNo5, r.drwtNo6));
            return set;
        }

        private async Task MarkDuplicatesOnGridAsync(DataGridView grid, string[] columnNamesForSixNumbers, string markColumnName = "IsWon")
        {
            if (grid == null || grid.Rows.Count == 0) return;

            // 당첨 DB 키셋 준비
            var winningKeys = await GetWinningComboKeysAsync();

            // 표시 컬럼 없으면 추가
            if (!grid.Columns.Contains(markColumnName))
            {
                var col = new DataGridViewTextBoxColumn
                {
                    Name = markColumnName,
                    HeaderText = "당첨기존조합",
                    ReadOnly = true
                };
                grid.Columns.Add(col);
            }

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;

                try
                {
                    // 그리드에서 번호 6개 읽기
                    var nums = new int[6];
                    for (int i = 0; i < 6; i++)
                    {
                        var cellVal = row.Cells[columnNamesForSixNumbers[i]].Value;
                        nums[i] = Convert.ToInt32(cellVal);
                    }

                    // 키 비교
                    bool exists = winningKeys.Contains(BuildComboKey(nums));
                    row.Cells[markColumnName].Value = exists ? "Y" : "N";

                    // 시각 강조
                    if (exists)
                    {
                        row.DefaultCellStyle.BackColor = Color.MistyRose;
                        row.DefaultCellStyle.ForeColor = Color.Maroon;
                        row.DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
                    }
                }
                catch
                {
                    // 무시: 컬럼명/값 변환 문제 등
                }
            }
        }

        // 추천 배치 로드
        /*
        private async Task LoadRecommendationBatchesAsync()
        {
            using var context = new DatabaseContext();
            var batches = await context.RecommendedCombos
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => x.BatchName)
                .Distinct()
                .ToListAsync();
            comboBox1.DataSource = batches;
        }
        */
        // 예측 저장
        private async void buttonSaveRecommend_Click(object sender, EventArgs e)
        {
            string batch = "추천번호";

            if (dataGridView3.DataSource == null || dataGridView3.Rows.Count == 0)
            {
                MessageBox.Show("저장할 예측 데이터가 없습니다.");
                return;
            }

            // 선택된 행이 없으면 전체 저장
            var targetRows = dataGridView3.SelectedRows.Count > 0
                ? dataGridView3.SelectedRows.Cast<DataGridViewRow>()
                : dataGridView3.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow);

            int saved = 0;
            using (var context = new DatabaseContext())
            {
                int targetDrawNo = (await context.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0) + 1;
                var manualWeights = await PatternLearningPersistence.GetWeightsAsync();
                var manualLastDraw = await context.LottoMaster.OrderByDescending(x => x.drwNo).FirstOrDefaultAsync();
                var manualTransitions = manualLastDraw == null ? new Dictionary<string, double>() :
                    await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(manualLastDraw).Key);
                var existingKeys = await context.RecommendedCombos
                    .Where(x => x.BatchName == batch)
                    .Select(x => x.ComboKey)
                    .ToListAsync();
                var existingSet = new HashSet<string>(existingKeys);

                foreach (var row in targetRows)
                {
                    try
                    {
                        int n1 = Convert.ToInt32(row.Cells["no1"].Value);
                        int n2 = Convert.ToInt32(row.Cells["no2"].Value);
                        int n3 = Convert.ToInt32(row.Cells["no3"].Value);
                        int n4 = Convert.ToInt32(row.Cells["no4"].Value);
                        int n5 = Convert.ToInt32(row.Cells["no5"].Value);
                        int n6 = Convert.ToInt32(row.Cells["no6"].Value);

                        string key = BuildComboKey(n1, n2, n3, n4, n5, n6);
                        string patternKey = PatternLearningPersistence.GetComboPatternKey(new[] { n1, n2, n3, n4, n5, n6 });
                        double manualPatternWeight = manualWeights.TryGetValue(patternKey, out var mp) ? mp : 1.0;
                        double manualTransitionWeight = manualTransitions.TryGetValue(patternKey, out var mt) ? mt : 1.0;
                        if (existingSet.Contains(key)) continue; // 같은 배치 내 중복 방지

                        context.RecommendedCombos.Add(new RecommendedCombo
                        {
                            BatchName = batch,
                            SourceType = checkBoxUseML.Checked ? "ML" : "Pattern",
                            CreatedAt = DateTime.UtcNow,
                            No1 = n1,
                            No2 = n2,
                            No3 = n3,
                            No4 = n4,
                            No5 = n5,
                            No6 = n6,
                            ComboKey = key
                            ,TargetDrawNo = targetDrawNo
                            ,PatternKey = patternKey
                            ,PatternScore = manualPatternWeight * .65 + manualTransitionWeight * .35
                        });
                        existingSet.Add(key);
                        saved++;
                    }
                    catch { /* 변환 실패 무시 */ }
                }
                await context.SaveChangesAsync();
            }

            //await LoadRecommendationBatchesAsync();
            MessageBox.Show($"배치 '{batch}' 저장 완료. 신규 {saved}개.");
        }

        // 삭제 버튼
        private async void buttonDeleteRecommend_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex == 1)
            {

                if (dataGridView2.DataSource == null || dataGridView2.Rows.Count == 0)
                {
                    MessageBox.Show("표시된 추천번호가 없습니다.");
                    return;
                }

                bool wonOnly = checkBoxDeleteWonOnly.Checked;
                int delCount = 0;

                using (var context = new DatabaseContext())
                {
                    foreach (DataGridViewRow row in dataGridView2.Rows)
                    {
                        if (row.IsNewRow) continue;

                        bool markedDelete = false;
                        if (dataGridView2.Columns.Contains("Delete"))
                        {
                            var cell = row.Cells["Delete"].Value;
                            markedDelete = cell is bool b && b;
                        }

                        if (!markedDelete) continue;

                        string isWon = row.Cells["IsWon"].Value?.ToString();
                        if (wonOnly && isWon != "Y") continue;

                        int id = Convert.ToInt32(row.Cells["ID"].Value);
                        var entity = await context.RecommendedCombos.FirstOrDefaultAsync(x => x.ID == id);
                        if (entity != null)
                        {
                            context.RecommendedCombos.Remove(entity);
                            delCount++;
                        }
                    }
                    await context.SaveChangesAsync();
                }

                await button2_ClickAsyncRefresh(); // 삭제 후 재조회

                MessageBox.Show($"삭제 완료: {delCount}개");
            }
        }

        // 재조회 래퍼
        private async Task button2_ClickAsyncRefresh()
        {
            // 기존 button2_Click 내부 로직을 간단히 재사용하기 위해 직접 호출 가능한 형태로 분리 가능.
            var batch = comboBox1.SelectedItem as string;
            if (!string.IsNullOrEmpty(batch))
            {
                using var context = new DatabaseContext();
                var list = await context.RecommendedCombos
                    .Where(x => x.BatchName == batch)
                    .OrderBy(x => x.CreatedAt)
                    .Select(x => new
                    {
                        x.ID,
                        x.BatchName,
                        x.SourceType,
                        x.CreatedAt,
                        no1 = x.No1,
                        no2 = x.No2,
                        no3 = x.No3,
                        no4 = x.No4,
                        no5 = x.No5,
                        no6 = x.No6,
                        x.ComboKey
                    })
                    .ToListAsync();

                dataGridView2.DataSource = list;

                await MarkDuplicatesOnGridAsync(
                    dataGridView2,
                    new[] { "no1", "no2", "no3", "no4", "no5", "no6" },
                    markColumnName: "IsWon"
                );
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex >= 0)
            {
                switch (comboBox1.SelectedIndex)
                {
                    case 0:
                        checkBoxDeleteWonOnly.Visible = false;
                        label3.Visible = true;
                        dateTimePicker1.Visible = true;
                        dateTimePicker2.Visible = true;
                        label4.Visible = true;
                        label5.Visible = true;
                        textBox3.Visible = true;
                        comboBox2.Visible = true;
                        button2.Location = new Point(679, 59);
                        삭제ToolStripMenuItem.Visible = false;
                        break;
                    case 1:
                        checkBoxDeleteWonOnly.Visible = true;
                        checkBoxDeleteWonOnly.Checked = false;
                        label3.Visible = false;
                        dateTimePicker1.Visible = false;
                        dateTimePicker2.Visible = false;
                        label4.Visible = false;
                        label5.Visible = false;
                        textBox3.Visible = false;
                        comboBox2.Visible = false;
                        button2.Location = new Point(button2.Location.X, button2.Location.Y - 40);
                        삭제ToolStripMenuItem.Visible = true;
                        break;
                }
            }
        }


    }
}
