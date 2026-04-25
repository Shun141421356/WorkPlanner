using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WorkPlanApp.Services;

namespace WorkPlanApp.Forms
{
    public class HomeForm : Form
    {
        private FlowLayoutPanel panelTemplates = null!;

        public HomeForm()
        {
            InitializeComponent();
            RefreshTemplateList();
        }

        // ─── 新規作成 ───
        private void btnNew_Click(object? sender, EventArgs e)
        {
            var editor = new EditorForm();
            editor.Show();
            Hide();
            editor.FormClosed += (_, _) => { Show(); RefreshTemplateList(); };
        }

        // ─── テンプレート読み込み（ファイル選択ダイアログ）───
        private void btnLoadTemplate_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Title = "テンプレートを選択",
                Filter = "作業計画書テンプレート|*.json|すべてのファイル|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            var plan = TemplateService.LoadTemplate(ofd.FileName);
            if (plan == null) { MessageBox.Show("読み込みに失敗しました。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }

            var editor = new EditorForm(plan);
            editor.Show();
            Hide();
            editor.FormClosed += (_, _) => { Show(); RefreshTemplateList(); };
        }

        // ─── テンプレート一覧を再描画 ───
        private void RefreshTemplateList()
        {
            panelTemplates.Controls.Clear();
            var templates = TemplateService.GetTemplates();

            if (templates.Count == 0)
            {
                panelTemplates.Controls.Add(new Label
                {
                    Text = "保存済みテンプレートはありません",
                    AutoSize = true,
                    ForeColor = Color.Gray,
                    Margin = new Padding(8)
                });
                return;
            }

            foreach (var t in templates)
            {
                var localT = t;
                var row = new Panel { Width = panelTemplates.ClientSize.Width - 20, Height = 48, Margin = new Padding(2), BackColor = Color.White };
                row.Paint += (s, e) =>
                {
                    e.Graphics.DrawRectangle(new Pen(Color.FromArgb(208, 213, 224), 1), 0, 0, row.Width - 1, row.Height - 1);
                };

                var lblName = new Label
                {
                    Text = localT.Name,
                    Left = 10, Top = 6, AutoSize = false, Width = 260, Height = 20,
                    Font = new Font("Meiryo UI", 10, FontStyle.Bold),
                    ForeColor = Color.FromArgb(26, 37, 64)
                };
                var lblDate = new Label
                {
                    Text = localT.SavedAt,
                    Left = 10, Top = 26, AutoSize = false, Width = 200, Height = 16,
                    Font = new Font("Meiryo UI", 8),
                    ForeColor = Color.Gray
                };
                var btnLoad = new Button
                {
                    Text = "読み込む",
                    Left = row.Width - 148, Top = 10, Width = 72, Height = 28,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(232, 241, 252),
                    ForeColor = Color.FromArgb(46, 125, 224)
                };
                btnLoad.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
                btnLoad.Click += (_, _) =>
                {
                    var plan = TemplateService.LoadTemplate(localT.FilePath);
                    if (plan == null) { MessageBox.Show("読み込みに失敗しました。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                    var editor = new EditorForm(plan);
                    editor.Show();
                    Hide();
                    editor.FormClosed += (_, _) => { Show(); RefreshTemplateList(); };
                };

                var btnDel = new Button
                {
                    Text = "削除",
                    Left = row.Width - 72, Top = 10, Width = 60, Height = 28,
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.Crimson
                };
                btnDel.FlatAppearance.BorderSize = 0;
                btnDel.Click += (_, _) =>
                {
                    if (MessageBox.Show($"「{localT.Name}」を削除しますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        TemplateService.DeleteTemplate(localT.FilePath);
                        RefreshTemplateList();
                    }
                };

                row.Controls.AddRange(new Control[] { lblName, lblDate, btnLoad, btnDel });
                panelTemplates.Controls.Add(row);
            }
        }

        private void InitializeComponent()
        {
            Text = "作業計画書ツール";
            Size = new Size(560, 620);
            MinimumSize = new Size(480, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(244, 245, 248);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            // ── ヘッダー ──
            var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.FromArgb(26, 37, 64) };
            var lblAppTitle = new Label
            {
                Text = "📋  作業計画書ツール",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Meiryo UI", 16, FontStyle.Bold),
                ForeColor = Color.White
            };
            header.Controls.Add(lblAppTitle);

            // ── カード：新規作成 ──
            var cardNew = CreateTopCard("✨ 新規作成", "空白から新しい\n作業計画書を作成", Color.FromArgb(46, 125, 224));
            cardNew.Click += btnNew_Click;
            foreach (Control c in cardNew.Controls) c.Click += btnNew_Click;

            var cardLoad = CreateTopCard("📂 テンプレート読み込み", "デスクトップ等の\nファイルを選択", Color.FromArgb(38, 51, 84));
            cardLoad.Click += btnLoadTemplate_Click;
            foreach (Control c in cardLoad.Controls) c.Click += btnLoadTemplate_Click;

            var cardRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(16, 10, 16, 0),
                WrapContents = false
            };
            cardRow.Controls.Add(cardNew);
            cardRow.Controls.Add(cardLoad);

            // ── テンプレート一覧 ──
            var lblRecent = new Label
            {
                Text = "保存済みテンプレート",
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(16, 6, 0, 0),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(90, 98, 128)
            };

            panelTemplates = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10, 4, 10, 4),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            Controls.Add(panelTemplates);
            Controls.Add(lblRecent);
            Controls.Add(cardRow);
            Controls.Add(header);
        }

        private static Panel CreateTopCard(string title, string subtitle, Color accent)
        {
            var card = new Panel
            {
                Width = 230, Height = 110,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 10, 0),
                Cursor = Cursors.Hand
            };

            card.Paint += (s, e) =>
            {
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(208, 213, 224), 1.5f), 0, 0, card.Width - 1, card.Height - 1);
                e.Graphics.FillRectangle(new SolidBrush(accent), 0, 0, 5, card.Height);
            };

            var lblTitle = new Label
            {
                Text = title, Left = 14, Top = 22, AutoSize = true,
                Font = new Font("Meiryo UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(26, 37, 64)
            };
            var lblSub = new Label
            {
                Text = subtitle, Left = 14, Top = 55, AutoSize = false, Width = 200, Height = 40,
                Font = new Font("Meiryo UI", 9),
                ForeColor = Color.Gray
            };
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblSub);
            return card;
        }
    }
}
