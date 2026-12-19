using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using Microsoft.ML.Trainers.FastTree;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace lotto
{
    public partial class Form1 : Form
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        // ML.NET 관련 필드
        private static MLContext _mlContext = new MLContext(seed: 123);
        private static ITransformer? _mlModel;
        private static int _mlLastTrainDrawCount = 0;

        // ===[ 전역 필드 추가 ]========================================================
        private static IDataView? _trainingData;
        private static IEstimator<ITransformer>? _pipeline;
        private static int _mlTrainedUpToDrawNo = 0;
        private static int _mlKForTraining = 50;
        private static int _mlAnalysisCount = 0;
        private static string? _mlDataSignature;

        // 추가: 마지막 생성 실패 사유 힌트
        private string? _lastGenHint;

        // button2 기준 좌표 (상대 이동 누적 방지)
        private Point _button2DefaultLocation = new Point(679, 59);
        private bool _button2DefaultCaptured = false;

        // 당첨 강조용 폰트 캐시 (Dispose 관리)
        private Font? _wonRowFont;

        private Label? _patternLearningLabel;

        private sealed record PatternScoreContext(
            Dictionary<string, double> Weights,
            Dictionary<string, double> Transitions)
        {
            public double Score(int[] combo)
            {
                string pk = PatternLearningPersistence.GetComboPatternKey(combo);
                double pw = Weights.TryGetValue(pk, out var p) ? p : 1.0;
                double tw = Transitions.TryGetValue(pk, out var t) ? t : 1.0;
                return pw * 0.65 + tw * 0.35;
            }
        }

        public Form1()
        {
            InitializeComponent();

            if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
            {
                _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            }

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

            dataGridView2.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (dataGridView2.IsCurrentCellDirty && dataGridView2.CurrentCell is DataGridViewCheckBoxCell)
                {
                    dataGridView2.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _wonRowFont?.Dispose();
            _wonRowFont = null;
            base.OnFormClosed(e);
        }

        private async Task<PatternScoreContext> LoadPatternScoreContextAsync(DatabaseContext? db = null)
        {
            bool ownsDb = db == null;
            db ??= new DatabaseContext();
            try
            {
                var weights = await PatternLearningPersistence.GetWeightsAsync();
                var lastDraw = await db.LottoMaster.OrderByDescending(x => x.drwNo).FirstOrDefaultAsync();
                var transitions = lastDraw == null
                    ? new Dictionary<string, double>()
                    : await PatternLearningPersistence.GetTransitionWeightsAsync(DrawPattern.From(lastDraw).Key);
                return new PatternScoreContext(weights, transitions);
            }
            finally
            {
                if (ownsDb) db.Dispose();
            }
        }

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
                if (_patternLearningLabel != null)
                    _patternLearningLabel.Text = $"학습 완료: {progress.LearnedDrawCount}회 / DB: {progress.DrawCount}회";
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

            var titleAttr = asm.GetCustomAttribute<AssemblyTitleAttribute>();
            string appName = titleAttr?.Title ?? string.Empty;
            if (string.IsNullOrWhiteSpace(appName))
            {
                appName = System.IO.Path.GetFileNameWithoutExtension(asm.Location) ?? "lotto";
            }

            string? releaseDateStr = asm.GetCustomAttribute<AssemblyMetadataAttribute>() is AssemblyMetadataAttribute meta && meta.Key == "ReleaseDate"
                ? meta.Value
                : asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

            string? formattedDate = null;
            if (!string.IsNullOrWhiteSpace(releaseDateStr))
            {
                formattedDate = DateTime.TryParse(releaseDateStr, out var dt)
                    ? dt.ToString("yyyy-MM-dd")
                    : releaseDateStr;
            }

            return formattedDate is null ? appName : $"{appName} - {formattedDate}";
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dataGridView3.MultiSelect = true;
                dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                if (comboBox1.Items.Count > 0)
                    comboBox1.SelectedIndex = 0;

                if (!_button2DefaultCaptured)
                {
                    _button2DefaultLocation = button2.Location;
                    _button2DefaultCaptured = true;
                }

                this.Text = GetAppTitleWithReleaseDate();
                await RefreshPatternLearningLabelAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"초기화 중 오류: {ex.Message}");
            }
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string drwnumstart = textBox1.Text;
            string drwnumend = textBox2.Text;
            if (string.IsNullOrWhiteSpace(drwnumstart))
            {
                MessageBox.Show("조회시작 회차를 입력하세요");
                textBox1.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(drwnumend))
            {
                MessageBox.Show("조회종료 회차를 입력하세요");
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
                MessageBox.Show("끝회차보다 시작회차가 더 높을 수 없습니다.");
                textBox1.Focus();
                return;
            }

            DataTable dt = GetLottoTable();
            int total = dne - dns + 1;

            using var pf = new ProgressForm("회차 정보 로딩 중...");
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
                        var lottodrw = await GetlottodrwAsync(i.ToString(), pf.Token);
                        if (lottodrw != null)
                        {
                            dt.Rows.Add(
                                lottodrw.drwNo, lottodrw.drwNoDate,
                                lottodrw.drwtNo1, lottodrw.drwtNo2, lottodrw.drwtNo3,
                                lottodrw.drwtNo4, lottodrw.drwtNo5, lottodrw.drwtNo6,
                                lottodrw.bnusNo, lottodrw.firstAccumamnt, lottodrw.firstPrzwnerCo,
                                lottodrw.firstWinamnt, lottodrw.totSellamnt);
                        }
                        else
                        {
                            break;
                        }
                    }
                    done++;
                    pf.Report(done, total, $"로딩 중... {done}/{total} 회차");
                    await Task.Yield();
                }
                dataGridView1.DataSource = dt;
            }
            catch (OperationCanceledException)
            {
                dataGridView1.DataSource = dt;
                MessageBox.Show("조회가 취소되었습니다.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"조회 중 오류: {ex.Message}");
            }
            finally
            {
                this.UseWaitCursor = false;
                button1.Enabled = true;
                pf.Close();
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
            using var context = new DatabaseContext();
            bool exists = await context.LottoMaster.AnyAsync(row => row.drwNo == drwno);
            return !exists;
        }

        private async Task<lottoresult?> GetlottodrwAsync(string drwnum, CancellationToken ct = default)
        {
            var url = $"https://www.dhlottery.co.kr/lt645/selectPstLt645Info.do?srchStrLtEpsd={drwnum}&srchEndLtEpsd={drwnum}";
            using var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            string json = await response.Content.ReadAsStringAsync(ct);
            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch
            {
                return null;
            }

            var data = root["data"] as JObject;
            var list = (data?["list"] as JArray) ?? new JArray();
            if (list.Count == 0) return null;

            var item = (JObject)list[0];
            string? S(string name) => item[name]?.ToString();

            string? drwNoDate = null;
            var ltRflYmd = S("ltRflYmd");
            if (!string.IsNullOrEmpty(ltRflYmd) && ltRflYmd.Length == 8)
                drwNoDate = $"{ltRflYmd[..4]}-{ltRflYmd.Substring(4, 2)}-{ltRflYmd.Substring(6, 2)}";
            else
                drwNoDate = ltRflYmd;

            return new lottoresult
            {
                drwNo = S("ltEpsd") ?? string.Empty,
                drwNoDate = drwNoDate ?? string.Empty,
                drwtNo1 = S("tm1WnNo") ?? "0",
                drwtNo2 = S("tm2WnNo") ?? "0",
                drwtNo3 = S("tm3WnNo") ?? "0",
                drwtNo4 = S("tm4WnNo") ?? "0",
                drwtNo5 = S("tm5WnNo") ?? "0",
                drwtNo6 = S("tm6WnNo") ?? "0",
                bnusNo = S("bnsWnNo") ?? "0",
                totSellamnt = S("wholEpsdSumNtslAmt") ?? "0",
                firstAccumamnt = S("rnk1SumWnAmt") ?? "0",
                firstPrzwnerCo = S("rnk1WnNope") ?? "0",
                firstWinamnt = S("rnk1WnAmt") ?? "0"
            };
        }

        public class lottoresult
        {
            public string totSellamnt { get; set; } = "0";
            public string drwNoDate { get; set; } = string.Empty;
            public string firstWinamnt { get; set; } = "0";
            public string drwtNo6 { get; set; } = "0";
            public string drwtNo4 { get; set; } = "0";
            public string firstPrzwnerCo { get; set; } = "0";
            public string drwtNo5 { get; set; } = "0";
            public string bnusNo { get; set; } = "0";
            public string firstAccumamnt { get; set; } = "0";
            public string drwNo { get; set; } = "0";
            public string drwtNo2 { get; set; } = "0";
            public string drwtNo3 { get; set; } = "0";
            public string drwtNo1 { get; set; } = "0";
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

        private static decimal ParseDecimalSafe(object? val)
        {
            if (val == null || val == DBNull.Value) return 0m;
            return decimal.TryParse(val.ToString(), out var d) ? d : 0m;
        }

        private static int ParseIntSafe(object? val)
        {
            if (val == null || val == DBNull.Value) return 0;
            return int.TryParse(val.ToString(), out var i) ? i : 0;
        }

        private async void button3_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView1.Rows.Count == 0)
                {
                    MessageBox.Show("입력할 자료가 없습니다!!");
                    return;
                }

                using var context = new DatabaseContext();
                await using var tx = await context.Database.BeginTransactionAsync();

                var existingDraws = new HashSet<int>(await context.LottoMaster.Select(x => x.drwNo).ToListAsync());
                int inserted = 0;

                foreach (DataGridViewRow dgvr in dataGridView1.Rows)
                {
                    if (dgvr.IsNewRow) continue;

                    int drwNo = ParseIntSafe(dgvr.Cells["drwNo"].Value);
                    if (drwNo <= 0 || existingDraws.Contains(drwNo)) continue;

                    var lm = new LottoMaster
                    {
                        drwNo = drwNo,
                        drwNoDate = dgvr.Cells["drwNoDate"].Value?.ToString() ?? string.Empty,
                        drwtNo1 = ParseIntSafe(dgvr.Cells["drwtNo1"].Value),
                        drwtNo2 = ParseIntSafe(dgvr.Cells["drwtNo2"].Value),
                        drwtNo3 = ParseIntSafe(dgvr.Cells["drwtNo3"].Value),
                        drwtNo4 = ParseIntSafe(dgvr.Cells["drwtNo4"].Value),
                        drwtNo5 = ParseIntSafe(dgvr.Cells["drwtNo5"].Value),
                        drwtNo6 = ParseIntSafe(dgvr.Cells["drwtNo6"].Value),
                        bnusNo = ParseIntSafe(dgvr.Cells["bnusNo"].Value),
                        totSellamnt = ParseDecimalSafe(dgvr.Cells["totSellamnt"].Value),
                        firstAccumamnt = ParseDecimalSafe(dgvr.Cells["firstAccumamnt"].Value),
                        firstPrzwnerCo = ParseIntSafe(dgvr.Cells["firstPrzwnerCo"].Value),
                        firstWinamnt = ParseDecimalSafe(dgvr.Cells["firstWinamnt"].Value)
                    };

                    context.LottoMaster.Add(lm);
                    existingDraws.Add(drwNo);
                    inserted++;
                }

                await context.SaveChangesAsync();
                await tx.CommitAsync();

                MessageBox.Show($"DB 입력 완료! (신규 {inserted}건)");
                dataGridView1.DataSource = GetLottoTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private async Task BindRecommendedBatchAsync(string batch, bool showToast)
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

            var dt = ToDataTable(list);
            dataGridView2.DataSource = dt;

            if (dataGridView2.Columns.Contains("ComboKey"))
                dataGridView2.Columns["ComboKey"].SortMode = DataGridViewColumnSortMode.Automatic;

            await MarkDuplicatesOnGridAsync(
                dataGridView2,
                new[] { "no1", "no2", "no3", "no4", "no5", "no6" },
                markColumnName: "IsWon"
            );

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

            if (showToast)
                MessageBox.Show($"추천 배치 '{batch}' 조회 완료. {list.Count}개.");
        }

        private async void button2_Click(object sender, EventArgs e)
        {
            try
            {
                var batch = comboBox1.SelectedItem as string;
                if (batch == "추천번호")
                {
                    await BindRecommendedBatchAsync(batch, showToast: true);
                }
                else
                {
                    DateTime startdt = dateTimePicker1.Value.Date;
                    DateTime enddt = dateTimePicker2.Value.Date;
                    using var context = new DatabaseContext();
                    string sStart = startdt.ToString("yyyy-MM-dd");
                    string sEnd = enddt.ToString("yyyy-MM-dd");
                    var data = await context.LottoMaster
                        .Where(row => string.Compare(row.drwNoDate, sStart) >= 0 &&
                                      string.Compare(row.drwNoDate, sEnd) <= 0)
                        .OrderBy(row => row.drwNo)
                        .ToListAsync();
                    dataGridView2.DataSource = data;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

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
            // (기존 추출 로직 유지)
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
            try
            {
                if (tabControl1.SelectedIndex == 1)
                {
                    using var pf = new ProgressForm("최신 회차 조회 중...", canCancel: false);
                    pf.Show(this);
                    await Task.Yield();
                    string lastdrwno = await lastdrwNoload();
                    int nextDraw = ParseIntSafe(lastdrwno) + 1;
                    textBox1.Text = nextDraw.ToString();
                    textBox2.Text = nextDraw.ToString();
                    pf.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"회차 조회 중 오류: {ex.Message}");
            }
        }

        private async Task<string> lastdrwNoload()
        {
            using var context = new DatabaseContext();
            var lastNo = await context.LottoMaster
                .OrderByDescending(row => row.drwNo)
                .Select(row => row.drwNo)
                .FirstOrDefaultAsync();
            return lastNo.ToString();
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
                _btnCancel.Click += (_, _) => RequestCancel();

                Controls.Add(_btnCancel);
                Controls.Add(_bar);
                Controls.Add(_label);
            }

            private void RequestCancel()
            {
                if (_cts.IsCancellationRequested) return;
                _cts.Cancel();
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

            public void Report(int value, int maximum, string? message = null)
            {
                if (InvokeRequired) { Invoke(new Action<int, int, string?>(Report), value, maximum, message); return; }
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
                    try { _cts?.Cancel(); } catch { }
                    try { _cts?.Dispose(); } catch { }
                }
                base.Dispose(disposing);
            }
        }

        private async Task<int> GetDefaultSampleCountAsync()
        {
            using var context = new DatabaseContext();
            return await context.LottoMaster.CountAsync();
        }

        private static IEstimator<ITransformer> BuildPipeline()
        {
            string[] featureCols = { "NumberEncoded", "GapSinceLast", "FrequencyLastK", "MovingAvgK", "RecentStreak" };

            var dataProcess = _mlContext.Transforms.Categorical.OneHotEncoding("NumberEncoded", "Number")
                .Append(_mlContext.Transforms.Concatenate("Features", featureCols));

            try
            {
                var trainer = _mlContext.BinaryClassification.Trainers.FastTree(new FastTreeBinaryTrainer.Options
                {
                    LabelColumnName = "Label",
                    FeatureColumnName = "Features",
                    NumberOfLeaves = 64,
                    NumberOfTrees = 128,
                    MinimumExampleCountPerLeaf = 2,
                    LearningRate = 0.2
                });

                return dataProcess
                    .AppendCacheCheckpoint(_mlContext)
                    .Append(trainer);
            }
            catch (TypeLoadException)
            {
                var fallback = _mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                    labelColumnName: "Label",
                    featureColumnName: "Features");

                return dataProcess
                    .AppendCacheCheckpoint(_mlContext)
                    .Append(fallback);
            }
        }

        private static IEnumerable<NumberOccurrenceData> BuildTrainingFeatures(List<LottoMaster> draws, int K)
        {
            if (draws == null || draws.Count == 0) yield break;

            var ordered = draws.OrderBy(d => d.drwNo).ToList();
            int[] lastAppear = Enumerable.Repeat(-1, 46).ToArray();
            int[] currentStreak = new int[46];

            foreach (var d in ordered)
            {
                int drawIndex = d.drwNo;
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                var presentSet = nums.ToHashSet();

                var window = ordered.Where(x => x.drwNo >= drawIndex - K && x.drwNo < drawIndex);

                for (int n = 1; n <= 45; n++)
                {
                    int gap = lastAppear[n] < 0 ? K + 5 : drawIndex - lastAppear[n];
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

        private static IEnumerable<NumberOccurrenceData> BuildPredictionFeatures(List<LottoMaster> draws, int K, int nextDrawIndex)
        {
            if (draws == null || draws.Count == 0) yield break;

            var ordered = draws.OrderBy(d => d.drwNo).ToList();
            int lastDrawNo = ordered[^1].drwNo;
            var lastKWindow = ordered.Where(d => d.drwNo > lastDrawNo - K).ToList();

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
                        streak[n]++;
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
                int gap = lastAppear[n] < 0 ? K + 5 : nextDrawIndex - lastAppear[n];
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

        public void TrainInitialModel(List<LottoMaster> allDraws, int analysisCount, int K)
        {
            if (allDraws == null || allDraws.Count == 0)
                throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var ordered = allDraws.OrderBy(d => d.drwNo).ToList();
            int firstTrainingIndex = Math.Max(0, ordered.Count - Math.Max(1, analysisCount));
            int firstTrainingDrawNo = ordered[firstTrainingIndex].drwNo;

            _pipeline = BuildPipeline();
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

        public void UpdateModelWithNewDraw(LottoMaster newDraw, IEnumerable<LottoMaster> historyForFeatures, int K)
        {
            var history = historyForFeatures?.OrderBy(d => d.drwNo).ToList() ?? new List<LottoMaster>();
            if (!history.Any(d => d.drwNo == newDraw.drwNo)) history.Add(newDraw);
            TrainInitialModel(history, history.Count, K);
        }

        public Dictionary<int, float> PredictNextDraw(int lastDrawNo, List<LottoMaster> allDraws, int K)
        {
            if (_mlModel == null) throw new InvalidOperationException("ML 모델이 준비되지 않았습니다.");

            var predictRows = BuildPredictionFeatures(allDraws, K, lastDrawNo + 1).ToList();
            var predictDataView = _mlContext.Data.LoadFromEnumerable(predictRows);
            var scored = _mlModel.Transform(predictDataView);

            var probCol = scored.GetColumn<float>("Probability").ToArray();
            var result = new Dictionary<int, float>(45);
            for (int i = 0; i < predictRows.Count && i < probCol.Length; i++)
            {
                int n = (int)predictRows[i].Number;
                result[n] = probCol[i];
            }
            for (int n = 1; n <= 45; n++)
                result.TryAdd(n, 0f);
            return result;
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

        private async Task EnsureMlModelAsync(List<LottoMaster> allDraws, int analysisCount, int K)
        {
            if (allDraws == null || allDraws.Count == 0)
                throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var ordered = allDraws.OrderBy(d => d.drwNo).ToList();
            int lastDrawNo = ordered[^1].drwNo;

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

        private async void buttonPredict_Click(object sender, EventArgs e)
        {
            try
            {
                int evaluated = await PatternLearningPersistence.EvaluatePendingAsync(1);
                if (evaluated == 0)
                    await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10);
                await RefreshPatternLearningLabelAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"누적학습 선행 처리 경고: {ex.Message}");
            }

            if (!int.TryParse(textBox4.Text, out int rowCount) || rowCount < 1)
            {
                MessageBox.Show("1 이상 숫자로 입력하세요.");
                textBox4.Focus();
                return;
            }

            int analysisCount;
            if (!int.TryParse(textBox5.Text, out analysisCount) || analysisCount <= 0)
            {
                analysisCount = await GetDefaultSampleCountAsync();
                if (analysisCount <= 0) analysisCount = 1;
                textBox5.Text = analysisCount.ToString();
            }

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

            int topCount = 45;
            bool enforceEvenOdd = checkBox2.Checked;

            using var pf = new ProgressForm(checkBoxUseML.Checked ? "ML 기반 예측 생성 중..." : "패턴 기반 예측 생성 중...");
            pf.Show(this);
            await Task.Yield();
            buttonPredict.Enabled = false;

            try
            {
                _lastGenHint = null;
                var scoreCtx = await LoadPatternScoreContextAsync();

                List<int[]> result = checkBoxUseML.Checked
                    ? await GeneratePredictionsWithMLAsync(
                        rowCount, topCount, analysisCount, pf, enforceEvenOdd,
                        K: 50, pairPenalty: 0.4, maxAttemptsPerCombo: 300,
                        patternScoreThreshold: patternThreshold, scoreCtx: scoreCtx)
                    : await GeneratePredictionsAsync(
                        topCount, rowCount, analysisCount, pf,
                        maxAttemptsPerCombo: 200, pairPenalty: 0.5,
                        enforceEvenOdd: enforceEvenOdd, patternScoreThreshold: patternThreshold,
                        scoreCtx: scoreCtx);

                dataGridView3.DataSource = result.Select(r =>
                {
                    string pk = PatternLearningPersistence.GetComboPatternKey(r);
                    double pw = scoreCtx.Weights.TryGetValue(pk, out var p) ? p : 1.0;
                    double tw = scoreCtx.Transitions.TryGetValue(pk, out var t) ? t : 1.0;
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
                        PatternScore = (pw * 0.65 + tw * 0.35).ToString("F3")
                    };
                }).ToList();

                await SaveGeneratedPredictionsAsync(result, scoreCtx);

                await MarkDuplicatesOnGridAsync(
                    dataGridView3,
                    new[] { "no1", "no2", "no3", "no4", "no5", "no6" },
                    markColumnName: "IsWon"
                );

                if (result.Count == 0)
                    MessageBox.Show(_lastGenHint ?? "생성 조건이 엄격하여 조합을 만들 수 없습니다. topCount를 늘리거나 홀짝 조건을 해제해 보세요.");
                else
                    MessageBox.Show($"예측 조합 {result.Count}개 생성 완료.");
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

        private async Task SaveGeneratedPredictionsAsync(List<int[]> predictions, PatternScoreContext scoreCtx)
        {
            if (predictions == null || predictions.Count == 0) return;
            using var context = new DatabaseContext();
            int targetDrawNo = (await context.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0) + 1;
            string source = checkBoxUseML.Checked ? "ML" : "Pattern";

            var keys = new HashSet<string>(await context.RecommendedCombos
                .Where(x => x.TargetDrawNo == targetDrawNo && x.SourceType == source)
                .Select(x => x.ComboKey).ToListAsync());

            foreach (var raw in predictions)
            {
                var n = raw.OrderBy(x => x).ToArray();
                string key = string.Join("-", n);
                if (!keys.Add(key)) continue;

                string patternKey = PatternLearningPersistence.GetComboPatternKey(n);
                context.RecommendedCombos.Add(new RecommendedCombo
                {
                    BatchName = $"자동-{targetDrawNo}회",
                    SourceType = source,
                    CreatedAt = DateTime.UtcNow,
                    No1 = n[0],
                    No2 = n[1],
                    No3 = n[2],
                    No4 = n[3],
                    No5 = n[4],
                    No6 = n[5],
                    ComboKey = key,
                    TargetDrawNo = targetDrawNo,
                    PatternKey = patternKey,
                    PatternScore = scoreCtx.Score(n),
                    Evaluated = false,
                    Hits = 0
                });
            }
            await context.SaveChangesAsync();
        }

        private static bool ShouldKeepByPatternWeight(
            string patternKey,
            PatternScoreContext scoreCtx,
            double threshold,
            out double score)
        {
            double pw = scoreCtx.Weights.TryGetValue(patternKey, out var p) ? p : 1.0;
            double tw = scoreCtx.Transitions.TryGetValue(patternKey, out var t) ? t : 1.0;
            score = pw * 0.65 + tw * 0.35;

            if (score < threshold) return false;

            // 과도한 드롭 방지를 위해 상한 클램프 및 완화 적용
            if (scoreCtx.Weights.TryGetValue(patternKey, out var w) && w > 0 && Random.Shared.NextDouble() > Math.Min(1.0, w / 2.0))
                return false;

            return true;
        }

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
            int retrainAfterRounds = 3,
            PatternScoreContext? scoreCtx = null)
        {
            List<LottoMaster> allDraws;
            using (var context = new DatabaseContext())
            {
                allDraws = await context.LottoMaster.OrderBy(d => d.drwNo).ToListAsync();
            }
            if (allDraws.Count == 0) throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            if (analysisCount < allDraws.Count)
                allDraws = allDraws.Skip(allDraws.Count - analysisCount).ToList();

            scoreCtx ??= await LoadPatternScoreContextAsync();

            var existingCombos = new HashSet<string>(allDraws.Select(d =>
                BuildComboKey(d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6)));

            int[] numberFreq = new int[46];
            int[,] pairFreq = new int[46, 46];
            int maxPairFreq = 0;

            foreach (var d in allDraws)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                foreach (var n in nums) numberFreq[n]++;
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                    {
                        int a = Math.Min(nums[i], nums[j]);
                        int b = Math.Max(nums[i], nums[j]);
                        pairFreq[a, b]++;
                        if (pairFreq[a, b] > maxPairFreq) maxPairFreq = pairFreq[a, b];
                    }
            }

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
                    var selected = new List<int>(6);

                    for (int pos = 0; pos < 6; pos++)
                    {
                        var candidates = topNumbers.Where(n => !selected.Contains(n)).ToList();
                        if (candidates.Count == 0) break;

                        var weighted = new List<(int num, double w)>(candidates.Count);
                        foreach (var c in candidates)
                        {
                            double baseWeight = (double)numberFreq[c] / (totalSingleFreq == 0 ? 1 : totalSingleFreq);
                            double pairPenaltyFactor = 0.0;
                            if (selected.Count > 0 && maxPairFreq > 0)
                            {
                                double avgPair = selected
                                    .Select(s => pairFreq[Math.Min(s, c), Math.Max(s, c)])
                                    .Average();
                                pairPenaltyFactor = (avgPair / maxPairFreq) * pairPenalty;
                            }
                            weighted.Add((c, Math.Max(0.000001, baseWeight - pairPenaltyFactor)));
                        }

                        double sumW = weighted.Sum(w => w.w);
                        double r = Random.Shared.NextDouble() * sumW;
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
                    if (enforceEvenOdd && selected.Count(n => n % 2 == 0) != 3) { parityFails++; continue; }

                    selected.Sort();
                    string key = string.Join("-", selected);
                    string patternKey = PatternLearningPersistence.GetComboPatternKey(selected);

                    if (!ShouldKeepByPatternWeight(patternKey, scoreCtx, patternScoreThreshold, out _))
                        continue;

                    if (existingCombos.Contains(key)) { existedHits++; continue; }
                    if (predictions.Any(p => p.SequenceEqual(selected))) { dupHits++; continue; }

                    predictions.Add(selected.ToArray());
                    pf.Report(predictions.Count, generationCount, $"생성 {predictions.Count}/{generationCount}");

                    if ((attempts & 0x3F) == 0)
                    {
                        await Task.Yield();
                        if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                    }
                }

                if (pf.IsCancellationRequested || predictions.Count >= generationCount) break;

                if (rounds >= retrainAfterRounds && modelRetries < maxModelRetries)
                {
                    modelRetries++;
                    try
                    {
                        pf.SetMessage($"패턴 DB 갱신 시도 {modelRetries}...");
                        await PatternLearningPersistence.LearnNextHistoricalDrawAsync(10);
                        scoreCtx = await LoadPatternScoreContextAsync();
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
                _lastGenHint = $"생성 실패 통계 - 홀짝불일치:{parityFails}, 과거일치:{existedHits}, 중복:{dupHits}, 불완전:{incomplete}.";
            }

            return predictions.OrderByDescending(p => scoreCtx.Score(p)).ToList();
        }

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
            int retrainAfterRounds = 3,
            PatternScoreContext? scoreCtx = null)
        {
            List<LottoMaster> allDraws;
            using (var context = new DatabaseContext())
            {
                allDraws = await context.LottoMaster.OrderBy(d => d.drwNo).ToListAsync();
            }
            if (allDraws.Count == 0) throw new InvalidOperationException("DB에 당첨 기록이 없습니다.");

            var drawsForAnalysis = analysisCount < allDraws.Count
                ? allDraws.Skip(allDraws.Count - analysisCount).ToList()
                : allDraws;

            await EnsureMlModelAsync(drawsForAnalysis, analysisCount, K);
            if (pf.IsCancellationRequested) return new List<int[]>();

            int lastDrawNo = drawsForAnalysis[^1].drwNo;
            var numberProb = PredictNextDraw(lastDrawNo, drawsForAnalysis, K);

            var existingCombos = new HashSet<string>(allDraws.Select(d =>
                BuildComboKey(d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6)));

            int[,] pairFreq = new int[46, 46];
            int maxPairFreq = 0;
            foreach (var d in drawsForAnalysis)
            {
                var nums = new[] { d.drwtNo1, d.drwtNo2, d.drwtNo3, d.drwtNo4, d.drwtNo5, d.drwtNo6 };
                for (int i = 0; i < nums.Length; i++)
                    for (int j = i + 1; j < nums.Length; j++)
                    {
                        int a = Math.Min(nums[i], nums[j]);
                        int b = Math.Max(nums[i], nums[j]);
                        pairFreq[a, b]++;
                        if (pairFreq[a, b] > maxPairFreq) maxPairFreq = pairFreq[a, b];
                    }
            }

            int currentTopCount = Math.Min(Math.Max(6, topCount), 45);
            double currentPairPenalty = pairPenalty;
            int currentMaxAttemptsPerCombo = maxAttemptsPerCombo;
            bool parityEnabled = enforceEvenOdd;
            int relaxTier = 0;
            const int maxRelaxTier = 6;

            var predictions = new List<int[]>();
            var predictionKeySet = new HashSet<string>();
            scoreCtx ??= await LoadPatternScoreContextAsync();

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
                            parityEnabled = false;
                        }
                    }

                    int attempts = 0;
                    int attemptsLimit = generationCount * currentMaxAttemptsPerCombo;
                    if (patternScoreThreshold > 0.0) attemptsLimit *= 5;

                    while (predictions.Count < generationCount && attempts < attemptsLimit)
                    {
                        if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                        attempts++;
                        var selected = new List<int>(6);

                        for (int pos = 0; pos < 6; pos++)
                        {
                            var candidates = candidatePool.Where(x => !selected.Contains(x)).ToList();
                            if (candidates.Count == 0) break;

                            var weighted = new List<(int num, double w)>(candidates.Count);
                            foreach (var c in candidates)
                            {
                                double baseWeight = numberProb[c];
                                double penalty = 0.0;
                                if (selected.Count > 0 && maxPairFreq > 0 && currentPairPenalty > 0)
                                {
                                    double avgPair = selected
                                        .Select(s => pairFreq[Math.Min(s, c), Math.Max(s, c)])
                                        .Average();
                                    penalty = (avgPair / maxPairFreq) * currentPairPenalty;
                                }
                                weighted.Add((c, Math.Max(0.000001, baseWeight - penalty)));
                            }

                            double sum = weighted.Sum(w => w.w);
                            double r = Random.Shared.NextDouble() * sum;
                            double acc = 0;
                            int chosen = weighted[0].num;
                            foreach (var (num, w) in weighted)
                            {
                                acc += w;
                                if (acc >= r) { chosen = num; break; }
                            }
                            selected.Add(chosen);
                        }

                        if (selected.Count != 6) continue;
                        if (parityEnabled && selected.Count(n => n % 2 == 0) != 3) continue;

                        selected.Sort();
                        string key = string.Join("-", selected);
                        string patternKey = PatternLearningPersistence.GetComboPatternKey(selected);

                        if (!ShouldKeepByPatternWeight(patternKey, scoreCtx, patternScoreThreshold, out _))
                            continue;

                        if (existingCombos.Contains(key) || predictionKeySet.Contains(key)) continue;

                        predictions.Add(selected.ToArray());
                        predictionKeySet.Add(key);
                        pf.Report(predictions.Count, generationCount, $"ML 생성 {predictions.Count}/{generationCount}");

                        if ((attempts & 0x3F) == 0)
                        {
                            await Task.Yield();
                            if (pf.IsCancellationRequested) { _lastGenHint = "사용자 취소"; break; }
                        }
                    }

                    if (pf.IsCancellationRequested || predictions.Count >= generationCount) break;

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

                if (pf.IsCancellationRequested || predictions.Count >= generationCount) break;

                if (rounds >= retrainAfterRounds && modelRetries < maxModelRetries)
                {
                    modelRetries++;
                    int altK = Math.Max(10, K / (modelRetries + 1));
                    pf.SetMessage($"모델 재학습 시도 {modelRetries} - K={altK}...");
                    try
                    {
                        await Task.Run(() =>
                        {
                            if (pf.Token.IsCancellationRequested) throw new OperationCanceledException(pf.Token);
                            TrainInitialModel(drawsForAnalysis, analysisCount, altK);
                        }, pf.Token);

                        if (pf.IsCancellationRequested) break;
                        numberProb = PredictNextDraw(lastDrawNo, drawsForAnalysis, altK);
                        scoreCtx = await LoadPatternScoreContextAsync();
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
                _lastGenHint = $"자동완화 단계:{relaxTier}, 최종 topCount:{Math.Min(currentTopCount, 45)}, pairPenalty:{currentPairPenalty:F3}.";

            return predictions.OrderByDescending(p => scoreCtx.Score(p)).ToList();
        }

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

        private static string BuildComboKey(params int[] nums)
        {
            if (nums == null || nums.Length == 0) return string.Empty;
            var sorted = new int[nums.Length];
            Array.Copy(nums, sorted, nums.Length);
            Array.Sort(sorted);
            return string.Join("-", sorted);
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

            var winningKeys = await GetWinningComboKeysAsync();

            if (!grid.Columns.Contains(markColumnName))
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = markColumnName,
                    HeaderText = "당첨기존조합",
                    ReadOnly = true
                });
            }

            _wonRowFont ??= new Font(grid.Font, FontStyle.Bold);

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;

                try
                {
                    var nums = new int[6];
                    for (int i = 0; i < 6; i++)
                        nums[i] = Convert.ToInt32(row.Cells[columnNamesForSixNumbers[i]].Value);

                    bool exists = winningKeys.Contains(BuildComboKey(nums));
                    row.Cells[markColumnName].Value = exists ? "Y" : "N";

                    if (exists)
                    {
                        row.DefaultCellStyle.BackColor = Color.MistyRose;
                        row.DefaultCellStyle.ForeColor = Color.Maroon;
                        row.DefaultCellStyle.Font = _wonRowFont;
                    }
                }
                catch
                {
                    // 컬럼명/값 변환 문제 무시
                }
            }
        }

        private async void buttonSaveRecommend_Click(object sender, EventArgs e)
        {
            string batch = "추천번호";

            if (dataGridView3.DataSource == null || dataGridView3.Rows.Count == 0)
            {
                MessageBox.Show("저장할 예측 데이터가 없습니다.");
                return;
            }

            var targetRows = dataGridView3.SelectedRows.Count > 0
                ? dataGridView3.SelectedRows.Cast<DataGridViewRow>()
                : dataGridView3.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow);

            int saved = 0;
            using var context = new DatabaseContext();
            int targetDrawNo = (await context.LottoMaster.MaxAsync(x => (int?)x.drwNo) ?? 0) + 1;
            var scoreCtx = await LoadPatternScoreContextAsync(context);

            var existingSet = new HashSet<string>(await context.RecommendedCombos
                .Where(x => x.BatchName == batch)
                .Select(x => x.ComboKey)
                .ToListAsync());

            foreach (var row in targetRows)
            {
                if (row.IsNewRow) continue;
                try
                {
                    var nums = new[]
                    {
                        Convert.ToInt32(row.Cells["no1"].Value),
                        Convert.ToInt32(row.Cells["no2"].Value),
                        Convert.ToInt32(row.Cells["no3"].Value),
                        Convert.ToInt32(row.Cells["no4"].Value),
                        Convert.ToInt32(row.Cells["no5"].Value),
                        Convert.ToInt32(row.Cells["no6"].Value)
                    };

                    string key = BuildComboKey(nums);
                    if (existingSet.Contains(key)) continue;

                    var sorted = nums.OrderBy(x => x).ToArray();
                    string patternKey = PatternLearningPersistence.GetComboPatternKey(sorted);

                    context.RecommendedCombos.Add(new RecommendedCombo
                    {
                        BatchName = batch,
                        SourceType = checkBoxUseML.Checked ? "ML" : "Pattern",
                        CreatedAt = DateTime.UtcNow,
                        No1 = sorted[0],
                        No2 = sorted[1],
                        No3 = sorted[2],
                        No4 = sorted[3],
                        No5 = sorted[4],
                        No6 = sorted[5],
                        ComboKey = key,
                        TargetDrawNo = targetDrawNo,
                        PatternKey = patternKey,
                        PatternScore = scoreCtx.Score(sorted)
                    });
                    existingSet.Add(key);
                    saved++;
                }
                catch { }
            }

            await context.SaveChangesAsync();
            MessageBox.Show($"배치 '{batch}' 저장 완료. 신규 {saved}개.");
        }

        private async void buttonDeleteRecommend_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex != 1) return;

            if (dataGridView2.IsCurrentCellDirty)
                dataGridView2.CommitEdit(DataGridViewDataErrorContexts.Commit);

            if (dataGridView2.DataSource == null || dataGridView2.Rows.Count == 0)
            {
                MessageBox.Show("표시된 추천번호가 없습니다.");
                return;
            }

            bool wonOnly = checkBoxDeleteWonOnly.Checked;
            int delCount = 0;

            using var context = new DatabaseContext();
            foreach (DataGridViewRow row in dataGridView2.Rows)
            {
                if (row.IsNewRow) continue;

                bool markedDelete = dataGridView2.Columns.Contains("Delete") &&
                                    row.Cells["Delete"].Value is bool b && b;
                if (!markedDelete) continue;

                string? isWon = dataGridView2.Columns.Contains("IsWon")
                    ? row.Cells["IsWon"].Value?.ToString()
                    : null;
                if (wonOnly && isWon != "Y") continue;

                if (!dataGridView2.Columns.Contains("ID")) continue;
                int id = ParseIntSafe(row.Cells["ID"].Value);
                if (id <= 0) continue;

                var entity = await context.RecommendedCombos.FirstOrDefaultAsync(x => x.ID == id);
                if (entity != null)
                {
                    context.RecommendedCombos.Remove(entity);
                    delCount++;
                }
            }

            await context.SaveChangesAsync();
            await button2_ClickAsyncRefresh();
            MessageBox.Show($"삭제 완료: {delCount}개");
        }

        private async Task button2_ClickAsyncRefresh()
        {
            var batch = comboBox1.SelectedItem as string;
            if (!string.IsNullOrEmpty(batch))
            {
                await BindRecommendedBatchAsync(batch, showToast: false);
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex < 0) return;

            if (!_button2DefaultCaptured)
            {
                _button2DefaultLocation = button2.Location;
                _button2DefaultCaptured = true;
            }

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
                    button2.Location = _button2DefaultLocation;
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
                    button2.Location = new Point(_button2DefaultLocation.X, _button2DefaultLocation.Y - 40);
                    삭제ToolStripMenuItem.Visible = true;
                    break;
            }
        }
    }
}