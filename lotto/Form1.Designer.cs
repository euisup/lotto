namespace lotto
{
    partial class Form1
    {
        /// <summary>
        /// 필수 디자이너 변수입니다.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 사용 중인 모든 리소스를 정리합니다.
        /// </summary>
        /// <param name="disposing">관리되는 리소스를 삭제해야 하면 true이고, 그렇지 않으면 false입니다.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form 디자이너에서 생성한 코드

        /// <summary>
        /// 디자이너 지원에 필요한 메서드입니다. 
        /// 이 메서드의 내용을 코드 편집기로 수정하지 마세요.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tabControl1 = new TabControl();
            tabPage1 = new TabPage();
            tableLayoutPanel1 = new TableLayoutPanel();
            groupBox1 = new GroupBox();
            checkBoxDeleteWonOnly = new CheckBox();
            textBox3 = new TextBox();
            label5 = new Label();
            comboBox2 = new ComboBox();
            button2 = new Button();
            label4 = new Label();
            label3 = new Label();
            dateTimePicker2 = new DateTimePicker();
            dateTimePicker1 = new DateTimePicker();
            label2 = new Label();
            comboBox1 = new ComboBox();
            dataGridView2 = new DataGridView();
            contextMenuStrip2 = new ContextMenuStrip(components);
            삭제ToolStripMenuItem = new ToolStripMenuItem();
            tabPage2 = new TabPage();
            tableLayoutPanel2 = new TableLayoutPanel();
            dataGridView1 = new DataGridView();
            drwNo = new DataGridViewTextBoxColumn();
            drwNoDate = new DataGridViewTextBoxColumn();
            drwtNo1 = new DataGridViewTextBoxColumn();
            drwtNo2 = new DataGridViewTextBoxColumn();
            drwtNo3 = new DataGridViewTextBoxColumn();
            drwtNo4 = new DataGridViewTextBoxColumn();
            drwtNo5 = new DataGridViewTextBoxColumn();
            drwtNo6 = new DataGridViewTextBoxColumn();
            bnusNo = new DataGridViewTextBoxColumn();
            firstAccumamnt = new DataGridViewTextBoxColumn();
            firstPrzwnerCo = new DataGridViewTextBoxColumn();
            firstWinamnt = new DataGridViewTextBoxColumn();
            totSellamnt = new DataGridViewTextBoxColumn();
            groupBox2 = new GroupBox();
            button3 = new Button();
            textBox1 = new TextBox();
            label1 = new Label();
            button1 = new Button();
            textBox2 = new TextBox();
            tabPage3 = new TabPage();
            tableLayoutPanel3 = new TableLayoutPanel();
            groupBox3 = new GroupBox();
            checkBoxUseML = new CheckBox();
            buttonPredict = new Button();
            textBox5 = new TextBox();
            label7 = new Label();
            checkBox2 = new CheckBox();
            button5 = new Button();
            checkBox1 = new CheckBox();
            button4 = new Button();
            textBox4 = new TextBox();
            label6 = new Label();
            groupBox4 = new GroupBox();
            dataGridView3 = new DataGridView();
            contextMenuStrip1 = new ContextMenuStrip(components);
            저장ToolStripMenuItem = new ToolStripMenuItem();
            textBox6 = new TextBox();
            label8 = new Label();
            tabControl1.SuspendLayout();
            tabPage1.SuspendLayout();
            tableLayoutPanel1.SuspendLayout();
            groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView2).BeginInit();
            contextMenuStrip2.SuspendLayout();
            tabPage2.SuspendLayout();
            tableLayoutPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            groupBox2.SuspendLayout();
            tabPage3.SuspendLayout();
            tableLayoutPanel3.SuspendLayout();
            groupBox3.SuspendLayout();
            groupBox4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView3).BeginInit();
            contextMenuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // tabControl1
            // 
            tabControl1.Controls.Add(tabPage1);
            tabControl1.Controls.Add(tabPage2);
            tabControl1.Controls.Add(tabPage3);
            tabControl1.Dock = DockStyle.Fill;
            tabControl1.Location = new Point(0, 0);
            tabControl1.Margin = new Padding(3, 2, 3, 2);
            tabControl1.Name = "tabControl1";
            tabControl1.SelectedIndex = 0;
            tabControl1.Size = new Size(852, 450);
            tabControl1.TabIndex = 0;
            tabControl1.SelectedIndexChanged += tabControl1_SelectedIndexChanged;
            // 
            // tabPage1
            // 
            tabPage1.Controls.Add(tableLayoutPanel1);
            tabPage1.Location = new Point(4, 24);
            tabPage1.Margin = new Padding(3, 2, 3, 2);
            tabPage1.Name = "tabPage1";
            tabPage1.Padding = new Padding(3, 2, 3, 2);
            tabPage1.Size = new Size(844, 422);
            tabPage1.TabIndex = 0;
            tabPage1.Text = "DB검색";
            tabPage1.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel1
            // 
            tableLayoutPanel1.ColumnCount = 1;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Controls.Add(groupBox1, 0, 0);
            tableLayoutPanel1.Controls.Add(dataGridView2, 0, 1);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(3, 2);
            tableLayoutPanel1.Margin = new Padding(3, 2, 3, 2);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 2;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Size = new Size(838, 418);
            tableLayoutPanel1.TabIndex = 0;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(checkBoxDeleteWonOnly);
            groupBox1.Controls.Add(textBox3);
            groupBox1.Controls.Add(label5);
            groupBox1.Controls.Add(comboBox2);
            groupBox1.Controls.Add(button2);
            groupBox1.Controls.Add(label4);
            groupBox1.Controls.Add(label3);
            groupBox1.Controls.Add(dateTimePicker2);
            groupBox1.Controls.Add(dateTimePicker1);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(comboBox1);
            groupBox1.Dock = DockStyle.Fill;
            groupBox1.Location = new Point(3, 2);
            groupBox1.Margin = new Padding(3, 2, 3, 2);
            groupBox1.Name = "groupBox1";
            groupBox1.Padding = new Padding(3, 2, 3, 2);
            groupBox1.Size = new Size(832, 96);
            groupBox1.TabIndex = 0;
            groupBox1.TabStop = false;
            groupBox1.Text = "검색";
            // 
            // checkBoxDeleteWonOnly
            // 
            checkBoxDeleteWonOnly.AutoSize = true;
            checkBoxDeleteWonOnly.Location = new Point(200, 26);
            checkBoxDeleteWonOnly.Name = "checkBoxDeleteWonOnly";
            checkBoxDeleteWonOnly.Size = new Size(114, 19);
            checkBoxDeleteWonOnly.TabIndex = 10;
            checkBoxDeleteWonOnly.Text = "당첨조합만 삭제";
            checkBoxDeleteWonOnly.UseVisualStyleBackColor = true;
            // 
            // textBox3
            // 
            textBox3.Location = new Point(389, 59);
            textBox3.Margin = new Padding(3, 2, 3, 2);
            textBox3.Name = "textBox3";
            textBox3.Size = new Size(285, 23);
            textBox3.TabIndex = 9;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(200, 62);
            label5.Name = "label5";
            label5.Size = new Size(66, 15);
            label5.TabIndex = 8;
            label5.Text = "검색항목 : ";
            // 
            // comboBox2
            // 
            comboBox2.FormattingEnabled = true;
            comboBox2.Location = new Point(277, 60);
            comboBox2.Margin = new Padding(3, 2, 3, 2);
            comboBox2.Name = "comboBox2";
            comboBox2.Size = new Size(106, 23);
            comboBox2.TabIndex = 7;
            // 
            // button2
            // 
            button2.Location = new Point(679, 59);
            button2.Margin = new Padding(3, 2, 3, 2);
            button2.Name = "button2";
            button2.Size = new Size(66, 22);
            button2.TabIndex = 6;
            button2.Text = "조회";
            button2.UseVisualStyleBackColor = true;
            button2.Click += button2_Click;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(469, 28);
            label4.Name = "label4";
            label4.Size = new Size(15, 15);
            label4.TabIndex = 5;
            label4.Text = "~";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(200, 28);
            label3.Name = "label3";
            label3.Size = new Size(66, 15);
            label3.TabIndex = 4;
            label3.Text = "검색기간 : ";
            // 
            // dateTimePicker2
            // 
            dateTimePicker2.CustomFormat = "yyyy-MM-dd";
            dateTimePicker2.Location = new Point(487, 22);
            dateTimePicker2.Margin = new Padding(3, 2, 3, 2);
            dateTimePicker2.Name = "dateTimePicker2";
            dateTimePicker2.Size = new Size(187, 23);
            dateTimePicker2.TabIndex = 3;
            // 
            // dateTimePicker1
            // 
            dateTimePicker1.CustomFormat = "yyyy-MM-dd";
            dateTimePicker1.Location = new Point(277, 22);
            dateTimePicker1.Margin = new Padding(3, 2, 3, 2);
            dateTimePicker1.Name = "dateTimePicker1";
            dateTimePicker1.Size = new Size(187, 23);
            dateTimePicker1.TabIndex = 2;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(5, 28);
            label2.Name = "label2";
            label2.Size = new Size(66, 15);
            label2.TabIndex = 1;
            label2.Text = "검색내용 : ";
            // 
            // comboBox1
            // 
            comboBox1.FormattingEnabled = true;
            comboBox1.Items.AddRange(new object[] { "당첨번호", "추천번호" });
            comboBox1.Location = new Point(80, 24);
            comboBox1.Margin = new Padding(3, 2, 3, 2);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new Size(106, 23);
            comboBox1.TabIndex = 0;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            // 
            // dataGridView2
            // 
            dataGridView2.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView2.ContextMenuStrip = contextMenuStrip2;
            dataGridView2.Dock = DockStyle.Fill;
            dataGridView2.Location = new Point(3, 102);
            dataGridView2.Margin = new Padding(3, 2, 3, 2);
            dataGridView2.Name = "dataGridView2";
            dataGridView2.RowHeadersWidth = 51;
            dataGridView2.RowTemplate.Height = 27;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView2.Size = new Size(832, 314);
            dataGridView2.TabIndex = 1;
            // 
            // contextMenuStrip2
            // 
            contextMenuStrip2.Items.AddRange(new ToolStripItem[] { 삭제ToolStripMenuItem });
            contextMenuStrip2.Name = "contextMenuStrip2";
            contextMenuStrip2.Size = new Size(99, 26);
            // 
            // 삭제ToolStripMenuItem
            // 
            삭제ToolStripMenuItem.Name = "삭제ToolStripMenuItem";
            삭제ToolStripMenuItem.Size = new Size(98, 22);
            삭제ToolStripMenuItem.Text = "삭제";
            삭제ToolStripMenuItem.Click += buttonDeleteRecommend_Click;
            // 
            // tabPage2
            // 
            tabPage2.Controls.Add(tableLayoutPanel2);
            tabPage2.Location = new Point(4, 24);
            tabPage2.Margin = new Padding(3, 2, 3, 2);
            tabPage2.Name = "tabPage2";
            tabPage2.Padding = new Padding(3, 2, 3, 2);
            tabPage2.Size = new Size(844, 422);
            tabPage2.TabIndex = 1;
            tabPage2.Text = "담첨정보로딩";
            tabPage2.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel2
            // 
            tableLayoutPanel2.ColumnCount = 1;
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel2.Controls.Add(dataGridView1, 0, 1);
            tableLayoutPanel2.Controls.Add(groupBox2, 0, 0);
            tableLayoutPanel2.Dock = DockStyle.Fill;
            tableLayoutPanel2.Location = new Point(3, 2);
            tableLayoutPanel2.Margin = new Padding(3, 2, 3, 2);
            tableLayoutPanel2.Name = "tableLayoutPanel2";
            tableLayoutPanel2.RowCount = 2;
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel2.Size = new Size(838, 418);
            tableLayoutPanel2.TabIndex = 5;
            // 
            // dataGridView1
            // 
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Columns.AddRange(new DataGridViewColumn[] { drwNo, drwNoDate, drwtNo1, drwtNo2, drwtNo3, drwtNo4, drwtNo5, drwtNo6, bnusNo, firstAccumamnt, firstPrzwnerCo, firstWinamnt, totSellamnt });
            dataGridView1.Dock = DockStyle.Fill;
            dataGridView1.Location = new Point(3, 72);
            dataGridView1.Margin = new Padding(3, 2, 3, 2);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.ReadOnly = true;
            dataGridView1.RowHeadersWidth = 51;
            dataGridView1.RowTemplate.Height = 27;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.Size = new Size(832, 344);
            dataGridView1.TabIndex = 4;
            // 
            // drwNo
            // 
            drwNo.DataPropertyName = "drwNo";
            drwNo.HeaderText = "회차";
            drwNo.MinimumWidth = 6;
            drwNo.Name = "drwNo";
            drwNo.ReadOnly = true;
            drwNo.Width = 56;
            // 
            // drwNoDate
            // 
            drwNoDate.DataPropertyName = "drwNoDate";
            drwNoDate.HeaderText = "추첨일자";
            drwNoDate.MinimumWidth = 6;
            drwNoDate.Name = "drwNoDate";
            drwNoDate.ReadOnly = true;
            drwNoDate.Width = 80;
            // 
            // drwtNo1
            // 
            drwtNo1.DataPropertyName = "drwtNo1";
            drwtNo1.HeaderText = "번호1";
            drwtNo1.MinimumWidth = 6;
            drwtNo1.Name = "drwtNo1";
            drwtNo1.ReadOnly = true;
            drwtNo1.Width = 63;
            // 
            // drwtNo2
            // 
            drwtNo2.DataPropertyName = "drwtNo2";
            drwtNo2.HeaderText = "번호2";
            drwtNo2.MinimumWidth = 6;
            drwtNo2.Name = "drwtNo2";
            drwtNo2.ReadOnly = true;
            drwtNo2.Width = 63;
            // 
            // drwtNo3
            // 
            drwtNo3.DataPropertyName = "drwtNo3";
            drwtNo3.HeaderText = "번호3";
            drwtNo3.MinimumWidth = 6;
            drwtNo3.Name = "drwtNo3";
            drwtNo3.ReadOnly = true;
            drwtNo3.Width = 63;
            // 
            // drwtNo4
            // 
            drwtNo4.DataPropertyName = "drwtNo4";
            drwtNo4.HeaderText = "번호4";
            drwtNo4.MinimumWidth = 6;
            drwtNo4.Name = "drwtNo4";
            drwtNo4.ReadOnly = true;
            drwtNo4.Width = 63;
            // 
            // drwtNo5
            // 
            drwtNo5.DataPropertyName = "drwtNo5";
            drwtNo5.HeaderText = "번호5";
            drwtNo5.MinimumWidth = 6;
            drwtNo5.Name = "drwtNo5";
            drwtNo5.ReadOnly = true;
            drwtNo5.Width = 63;
            // 
            // drwtNo6
            // 
            drwtNo6.DataPropertyName = "drwtNo6";
            drwtNo6.HeaderText = "번호6";
            drwtNo6.MinimumWidth = 6;
            drwtNo6.Name = "drwtNo6";
            drwtNo6.ReadOnly = true;
            drwtNo6.Width = 63;
            // 
            // bnusNo
            // 
            bnusNo.DataPropertyName = "bnusNo";
            bnusNo.HeaderText = "보너스번호";
            bnusNo.MinimumWidth = 6;
            bnusNo.Name = "bnusNo";
            bnusNo.ReadOnly = true;
            bnusNo.Width = 92;
            // 
            // firstAccumamnt
            // 
            firstAccumamnt.DataPropertyName = "firstAccumamnt";
            firstAccumamnt.HeaderText = "1등총당첨금액";
            firstAccumamnt.MinimumWidth = 6;
            firstAccumamnt.Name = "firstAccumamnt";
            firstAccumamnt.ReadOnly = true;
            firstAccumamnt.Width = 111;
            // 
            // firstPrzwnerCo
            // 
            firstPrzwnerCo.DataPropertyName = "firstPrzwnerCo";
            firstPrzwnerCo.HeaderText = "1등당첨수";
            firstPrzwnerCo.MinimumWidth = 6;
            firstPrzwnerCo.Name = "firstPrzwnerCo";
            firstPrzwnerCo.ReadOnly = true;
            firstPrzwnerCo.Width = 87;
            // 
            // firstWinamnt
            // 
            firstWinamnt.DataPropertyName = "firstWinamnt";
            firstWinamnt.HeaderText = "1등당첨금액";
            firstWinamnt.MinimumWidth = 6;
            firstWinamnt.Name = "firstWinamnt";
            firstWinamnt.ReadOnly = true;
            firstWinamnt.Width = 99;
            // 
            // totSellamnt
            // 
            totSellamnt.DataPropertyName = "totSellamnt";
            totSellamnt.HeaderText = "누적판매금";
            totSellamnt.MinimumWidth = 6;
            totSellamnt.Name = "totSellamnt";
            totSellamnt.ReadOnly = true;
            totSellamnt.Width = 92;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(button3);
            groupBox2.Controls.Add(textBox1);
            groupBox2.Controls.Add(label1);
            groupBox2.Controls.Add(button1);
            groupBox2.Controls.Add(textBox2);
            groupBox2.Dock = DockStyle.Fill;
            groupBox2.Location = new Point(3, 2);
            groupBox2.Margin = new Padding(3, 2, 3, 2);
            groupBox2.Name = "groupBox2";
            groupBox2.Padding = new Padding(3, 2, 3, 2);
            groupBox2.Size = new Size(832, 66);
            groupBox2.TabIndex = 5;
            groupBox2.TabStop = false;
            groupBox2.Text = "조회";
            // 
            // button3
            // 
            button3.Location = new Point(289, 26);
            button3.Margin = new Padding(3, 2, 3, 2);
            button3.Name = "button3";
            button3.Size = new Size(66, 22);
            button3.TabIndex = 4;
            button3.Text = "DB입력";
            button3.UseVisualStyleBackColor = true;
            button3.Click += button3_Click;
            // 
            // textBox1
            // 
            textBox1.Location = new Point(17, 24);
            textBox1.Margin = new Padding(3, 2, 3, 2);
            textBox1.Name = "textBox1";
            textBox1.ReadOnly = true;
            textBox1.Size = new Size(88, 23);
            textBox1.TabIndex = 1;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(107, 29);
            label1.Name = "label1";
            label1.Size = new Size(15, 15);
            label1.TabIndex = 3;
            label1.Text = "~";
            // 
            // button1
            // 
            button1.Location = new Point(218, 25);
            button1.Margin = new Padding(3, 2, 3, 2);
            button1.Name = "button1";
            button1.Size = new Size(66, 22);
            button1.TabIndex = 0;
            button1.Text = "조회";
            button1.UseVisualStyleBackColor = true;
            button1.Click += button1_Click;
            // 
            // textBox2
            // 
            textBox2.Location = new Point(125, 24);
            textBox2.Margin = new Padding(3, 2, 3, 2);
            textBox2.Name = "textBox2";
            textBox2.Size = new Size(88, 23);
            textBox2.TabIndex = 2;
            // 
            // tabPage3
            // 
            tabPage3.Controls.Add(tableLayoutPanel3);
            tabPage3.Location = new Point(4, 24);
            tabPage3.Margin = new Padding(3, 2, 3, 2);
            tabPage3.Name = "tabPage3";
            tabPage3.Padding = new Padding(3, 2, 3, 2);
            tabPage3.Size = new Size(844, 422);
            tabPage3.TabIndex = 2;
            tabPage3.Text = "예측";
            tabPage3.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel3
            // 
            tableLayoutPanel3.ColumnCount = 1;
            tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel3.Controls.Add(groupBox3, 0, 0);
            tableLayoutPanel3.Controls.Add(groupBox4, 0, 1);
            tableLayoutPanel3.Dock = DockStyle.Fill;
            tableLayoutPanel3.Location = new Point(3, 2);
            tableLayoutPanel3.Margin = new Padding(3, 2, 3, 2);
            tableLayoutPanel3.Name = "tableLayoutPanel3";
            tableLayoutPanel3.RowCount = 2;
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel3.Size = new Size(838, 418);
            tableLayoutPanel3.TabIndex = 0;
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(label8);
            groupBox3.Controls.Add(textBox6);
            groupBox3.Controls.Add(checkBoxUseML);
            groupBox3.Controls.Add(buttonPredict);
            groupBox3.Controls.Add(textBox5);
            groupBox3.Controls.Add(label7);
            groupBox3.Controls.Add(checkBox2);
            groupBox3.Controls.Add(button5);
            groupBox3.Controls.Add(checkBox1);
            groupBox3.Controls.Add(button4);
            groupBox3.Controls.Add(textBox4);
            groupBox3.Controls.Add(label6);
            groupBox3.Dock = DockStyle.Fill;
            groupBox3.Location = new Point(3, 2);
            groupBox3.Margin = new Padding(3, 2, 3, 2);
            groupBox3.Name = "groupBox3";
            groupBox3.Padding = new Padding(3, 2, 3, 2);
            groupBox3.Size = new Size(832, 90);
            groupBox3.TabIndex = 0;
            groupBox3.TabStop = false;
            groupBox3.Text = "추출실행";
            // 
            // checkBoxUseML
            // 
            checkBoxUseML.AutoSize = true;
            checkBoxUseML.Location = new Point(360, 32);
            checkBoxUseML.Margin = new Padding(3, 4, 3, 4);
            checkBoxUseML.Name = "checkBoxUseML";
            checkBoxUseML.Size = new Size(67, 19);
            checkBoxUseML.TabIndex = 9;
            checkBoxUseML.Text = "ML기반";
            checkBoxUseML.UseVisualStyleBackColor = true;
            // 
            // buttonPredict
            // 
            buttonPredict.Location = new Point(428, 30);
            buttonPredict.Name = "buttonPredict";
            buttonPredict.Size = new Size(75, 23);
            buttonPredict.TabIndex = 8;
            buttonPredict.Text = "예측실행";
            buttonPredict.UseVisualStyleBackColor = true;
            buttonPredict.Click += buttonPredict_Click;
            // 
            // textBox5
            // 
            textBox5.Location = new Point(200, 29);
            textBox5.Margin = new Padding(3, 2, 3, 2);
            textBox5.Name = "textBox5";
            textBox5.Size = new Size(62, 23);
            textBox5.TabIndex = 7;
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Location = new Point(161, 32);
            label7.Name = "label7";
            label7.Size = new Size(42, 15);
            label7.TabIndex = 6;
            label7.Text = "범위 : ";
            // 
            // checkBox2
            // 
            checkBox2.AutoSize = true;
            checkBox2.Location = new Point(294, 31);
            checkBox2.Margin = new Padding(3, 4, 3, 4);
            checkBox2.Name = "checkBox2";
            checkBox2.Size = new Size(64, 19);
            checkBox2.TabIndex = 5;
            checkBox2.Text = "홀3짝3";
            checkBox2.UseVisualStyleBackColor = true;
            // 
            // button5
            // 
            button5.Location = new Point(650, 28);
            button5.Margin = new Padding(3, 4, 3, 4);
            button5.Name = "button5";
            button5.Size = new Size(75, 29);
            button5.TabIndex = 4;
            button5.Text = "button5";
            button5.UseVisualStyleBackColor = true;
            button5.Click += button5_Click;
            // 
            // checkBox1
            // 
            checkBox1.AutoSize = true;
            checkBox1.Location = new Point(530, 33);
            checkBox1.Margin = new Padding(3, 4, 3, 4);
            checkBox1.Name = "checkBox1";
            checkBox1.Size = new Size(117, 19);
            checkBox1.TabIndex = 3;
            checkBox1.Text = "추천번호3자리만";
            checkBox1.UseVisualStyleBackColor = true;
            // 
            // button4
            // 
            button4.Location = new Point(740, 31);
            button4.Margin = new Padding(3, 2, 3, 2);
            button4.Name = "button4";
            button4.Size = new Size(66, 22);
            button4.TabIndex = 2;
            button4.Text = "추출";
            button4.UseVisualStyleBackColor = true;
            button4.Click += button4_Click;
            // 
            // textBox4
            // 
            textBox4.Location = new Point(81, 28);
            textBox4.Margin = new Padding(3, 2, 3, 2);
            textBox4.Name = "textBox4";
            textBox4.Size = new Size(62, 23);
            textBox4.TabIndex = 1;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(18, 34);
            label6.Name = "label6";
            label6.Size = new Size(66, 15);
            label6.TabIndex = 0;
            label6.Text = "구매수량 : ";
            // 
            // groupBox4
            // 
            groupBox4.Controls.Add(dataGridView3);
            groupBox4.Dock = DockStyle.Fill;
            groupBox4.Location = new Point(3, 96);
            groupBox4.Margin = new Padding(3, 2, 3, 2);
            groupBox4.Name = "groupBox4";
            groupBox4.Padding = new Padding(3, 2, 3, 2);
            groupBox4.Size = new Size(832, 320);
            groupBox4.TabIndex = 1;
            groupBox4.TabStop = false;
            groupBox4.Text = "예측번호";
            // 
            // dataGridView3
            // 
            dataGridView3.AllowUserToAddRows = false;
            dataGridView3.AllowUserToDeleteRows = false;
            dataGridView3.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView3.ContextMenuStrip = contextMenuStrip1;
            dataGridView3.Dock = DockStyle.Fill;
            dataGridView3.Location = new Point(3, 18);
            dataGridView3.Margin = new Padding(3, 2, 3, 2);
            dataGridView3.Name = "dataGridView3";
            dataGridView3.ReadOnly = true;
            dataGridView3.RowHeadersWidth = 51;
            dataGridView3.RowTemplate.Height = 27;
            dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView3.Size = new Size(826, 300);
            dataGridView3.TabIndex = 0;
            // 
            // contextMenuStrip1
            // 
            contextMenuStrip1.Items.AddRange(new ToolStripItem[] { 저장ToolStripMenuItem });
            contextMenuStrip1.Name = "contextMenuStrip1";
            contextMenuStrip1.Size = new Size(99, 26);
            // 
            // 저장ToolStripMenuItem
            // 
            저장ToolStripMenuItem.Name = "저장ToolStripMenuItem";
            저장ToolStripMenuItem.Size = new Size(98, 22);
            저장ToolStripMenuItem.Text = "저장";
            저장ToolStripMenuItem.Click += buttonSaveRecommend_Click;
            // 
            // textBox6
            // 
            textBox6.Location = new Point(81, 56);
            textBox6.Name = "textBox6";
            textBox6.Size = new Size(62, 23);
            textBox6.TabIndex = 10;
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Location = new Point(18, 59);
            label8.Name = "label8";
            label8.Size = new Size(54, 15);
            label8.TabIndex = 11;
            label8.Text = "스코어 : ";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(852, 450);
            Controls.Add(tabControl1);
            Margin = new Padding(3, 2, 3, 2);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            tabControl1.ResumeLayout(false);
            tabPage1.ResumeLayout(false);
            tableLayoutPanel1.ResumeLayout(false);
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView2).EndInit();
            contextMenuStrip2.ResumeLayout(false);
            tabPage2.ResumeLayout(false);
            tableLayoutPanel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            tabPage3.ResumeLayout(false);
            tableLayoutPanel3.ResumeLayout(false);
            groupBox3.ResumeLayout(false);
            groupBox3.PerformLayout();
            groupBox4.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataGridView3).EndInit();
            contextMenuStrip1.ResumeLayout(false);
            ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPage1;
        private System.Windows.Forms.TabPage tabPage2;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.TextBox textBox1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox textBox2;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.DataGridView dataGridView2;
        private System.Windows.Forms.TextBox textBox3;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.ComboBox comboBox2;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.DateTimePicker dateTimePicker2;
        private System.Windows.Forms.DateTimePicker dateTimePicker1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.ComboBox comboBox1;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel2;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.TabPage tabPage3;
        private System.Windows.Forms.Button button3;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwNoDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo1;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo2;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo3;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo4;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo5;
        private System.Windows.Forms.DataGridViewTextBoxColumn drwtNo6;
        private System.Windows.Forms.DataGridViewTextBoxColumn bnusNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn firstAccumamnt;
        private System.Windows.Forms.DataGridViewTextBoxColumn firstPrzwnerCo;
        private System.Windows.Forms.DataGridViewTextBoxColumn firstWinamnt;
        private System.Windows.Forms.DataGridViewTextBoxColumn totSellamnt;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel3;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Button button4;
        private System.Windows.Forms.TextBox textBox4;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.GroupBox groupBox4;
        private System.Windows.Forms.DataGridView dataGridView3;
        private System.Windows.Forms.CheckBox checkBox1;
        private System.Windows.Forms.Button button5;
        private System.Windows.Forms.CheckBox checkBox2;
        private System.Windows.Forms.TextBox textBox5;
        private System.Windows.Forms.Label label7;
        private Button buttonPredict;
        private CheckBox checkBoxUseML;
        private CheckBox checkBoxDeleteWonOnly;
        private ContextMenuStrip contextMenuStrip1;
        private ToolStripMenuItem 저장ToolStripMenuItem;
        private ContextMenuStrip contextMenuStrip2;
        private ToolStripMenuItem 삭제ToolStripMenuItem;
        private Label label8;
        private TextBox textBox6;
    }
}
