using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WorkPlanApp.Models;
using WorkPlanApp.Services;

namespace WorkPlanApp.Forms
{
    public partial class EditorForm : Form
    {
        private WorkPlan _plan;

        public EditorForm(WorkPlan? template = null)
        {
            InitializeComponent();
            _plan = template != null ? DeepCopy(template) : new WorkPlan();
            LoadPlanToUI();
        }

        // ═══════════════════════════════════════
        //  DATA → UI
        // ═══════════════════════════════════════
        private void LoadPlanToUI()
        {
            // DC情報
            txtDcName.Text = _plan.DcInfo.DcName;
            dtpWorkDate.Text = _plan.DcInfo.WorkDateTime;
            txtWorker.Text = _plan.DcInfo.Worker;
            txtApprover.Text = _plan.DcInfo.Approver;
            txtSummary.Text = _plan.DcInfo.Summary;
            txtFloor.Text = _plan.DcInfo.FloorZone;
            txtEmergency.Text = _plan.DcInfo.Emergency;

            // チェックリスト
            RefreshChecklist();

            // 手順
            RefreshSteps();

            // ラック
            RefreshRacks();

            // デバイス
            RefreshDevices();
        }

        // ═══════════════════════════════════════
        //  UI → DATA
        // ═══════════════════════════════════════
        private void ReadFieldsToModel()
        {
            _plan.DcInfo.DcName = txtDcName.Text;
            _plan.DcInfo.WorkDateTime = dtpWorkDate.Text;
            _plan.DcInfo.Worker = txtWorker.Text;
            _plan.DcInfo.Approver = txtApprover.Text;
            _plan.DcInfo.Summary = txtSummary.Text;
            _plan.DcInfo.FloorZone = txtFloor.Text;
            _plan.DcInfo.Emergency = txtEmergency.Text;
        }

        // ═══════════════════════════════════════
        //  CHECKLIST
        // ═══════════════════════════════════════
        private void RefreshChecklist()
        {
            panelChecklist.Controls.Clear();
            for (int i = 0; i < _plan.Checklist.Count; i++)
                panelChecklist.Controls.Add(CreateChecklistRow(i));
        }

        private Panel CreateChecklistRow(int idx)
        {
            var item = _plan.Checklist[idx];
            var row = new Panel { Height = 34, Dock = DockStyle.Top, Padding = new Padding(2) };
            row.BringToFront();

            var cbDone = new CheckBox { Checked = item.Checked, Width = 20, Top = 7, Left = 4 };
            cbDone.CheckedChanged += (_, _) => _plan.Checklist[idx].Checked = cbDone.Checked;

            var txtName = new TextBox { Text = item.Name, Left = 28, Top = 5, Width = 260, PlaceholderText = "持ち物名" };
            txtName.TextChanged += (_, _) => _plan.Checklist[idx].Name = txtName.Text;

            var txtQty = new TextBox { Text = item.Quantity, Left = 296, Top = 5, Width = 70, PlaceholderText = "数量" };
            txtQty.TextChanged += (_, _) => _plan.Checklist[idx].Quantity = txtQty.Text;

            var btnDel = new Button { Text = "✕", Left = 374, Top = 4, Width = 28, Height = 26, FlatStyle = FlatStyle.Flat, ForeColor = Color.Crimson };
            btnDel.FlatAppearance.BorderSize = 0;
            btnDel.Click += (_, _) => { _plan.Checklist.RemoveAt(idx); RefreshChecklist(); };

            row.Controls.AddRange(new Control[] { cbDone, txtName, txtQty, btnDel });
            return row;
        }

        private void btnAddChecklist_Click(object? sender, EventArgs e)
        {
            _plan.Checklist.Add(new ChecklistItem());
            RefreshChecklist();
        }

        // ═══════════════════════════════════════
        //  STEPS
        // ═══════════════════════════════════════
        private void RefreshSteps()
        {
            panelSteps.SuspendLayout();
            panelSteps.Controls.Clear();
            const int ROW_H = 64;
            const int GAP   = 6;
            for (int i = 0; i < _plan.Steps.Count; i++)
            {
                var row = CreateStepRow(i, ROW_H);
                row.Top  = i * (ROW_H + GAP);
                row.Left = 0;
                row.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                panelSteps.Controls.Add(row);
            }
            panelSteps.ResumeLayout();
        }

        private Panel CreateStepRow(int idx, int rowH)
        {
            var step = _plan.Steps[idx];
            // Dock=None で絶対座標配置。幅はパネルリサイズ時に追従させる
            var row = new Panel { Height = rowH, Left = 0, Width = panelSteps.ClientSize.Width,
                                  Padding = new Padding(2), BackColor = Color.White };
            row.Paint += (s, e) =>
            {
                var r = new System.Drawing.Rectangle(0, 0, row.Width - 1, row.Height - 1);
                e.Graphics.DrawRectangle(new System.Drawing.Pen(System.Drawing.Color.FromArgb(208, 213, 224)), r);
            };
            panelSteps.SizeChanged += (_, _) => row.Width = panelSteps.ClientSize.Width;

            // ── 番号バッジ（左側・縦中央）──
            var numLabel = new Label
            {
                Text = (idx + 1).ToString(),
                Width = 32, Height = 32,
                Top  = (rowH - 32) / 2,
                Left = 6,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(46, 125, 224),
                ForeColor = Color.White,
                Font = new Font("Meiryo UI", 11, FontStyle.Bold)
            };

            // ── テキストボックス（バッジの右〜削除ボタンの左）──
            var txtDesc = new TextBox
            {
                Text = step.Description,
                Left = 46, Top = 4,
                Height = rowH - 10,
                Multiline = true, ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "手順の詳細を入力...",
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom
            };
            // Width は後で設定（削除ボタンとの隙間を確保）
            row.SizeChanged += (_, _) => txtDesc.Width = row.Width - 46 - 38;
            txtDesc.Width = Math.Max(10, panelSteps.ClientSize.Width - 46 - 38);
            txtDesc.TextChanged += (_, _) => _plan.Steps[idx].Description = txtDesc.Text;

            // ── 削除ボタン（右端）──
            var btnDel = new Button
            {
                Text = "✕",
                Width = 28, Height = 28,
                Top  = (rowH - 28) / 2,
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.Crimson,
                Font = new Font("Meiryo UI", 10)
            };
            btnDel.FlatAppearance.BorderSize = 0;
            row.SizeChanged += (_, _) => btnDel.Left = row.Width - 34;
            btnDel.Left = Math.Max(0, panelSteps.ClientSize.Width - 34);
            btnDel.Click += (_, _) =>
            {
                _plan.Steps.RemoveAt(idx);
                for (int j = 0; j < _plan.Steps.Count; j++) _plan.Steps[j].Order = j + 1;
                RefreshSteps();
            };

            row.Controls.AddRange(new Control[] { numLabel, txtDesc, btnDel });
            return row;
        }

        private void btnAddStep_Click(object? sender, EventArgs e)
        {
            _plan.Steps.Add(new WorkStep { Order = _plan.Steps.Count + 1, Description = "" });
            RefreshSteps();
        }

        // ═══════════════════════════════════════
        //  RACKS
        // ═══════════════════════════════════════
        private void RefreshRacks()
        {
            panelRacks.Controls.Clear();
            for (int i = 0; i < _plan.Racks.Count; i++)
                panelRacks.Controls.Add(CreateRackPanel(i));
        }

        private GroupBox CreateRackPanel(int idx)
        {
            var rack = _plan.Racks[idx];
            var grp = new GroupBox
            {
                Text = $"ラック {idx + 1}",
                Dock = DockStyle.Top,
                Height = 310,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 6)
            };
            grp.BringToFront();

            // 入力フィールド（上部、固定高さ）
            var tblLayout = new TableLayoutPanel
            {
                Left = 8, Top = 20, Height = 128,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                ColumnCount = 2, RowCount = 3
            };
            tblLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tblLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grp.SizeChanged += (_, _) => tblLayout.Width = grp.ClientSize.Width - 16;

            void AddRow(int row, string label, Control ctrl)
            {
                tblLayout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
                tblLayout.Controls.Add(ctrl, 1, row);
            }

            var txtId = new TextBox { Text = rack.RackId, Dock = DockStyle.Fill, PlaceholderText = "例: R-A01" };
            txtId.TextChanged += (_, _) => _plan.Racks[idx].RackId = txtId.Text;
            var txtName = new TextBox { Text = rack.Name, Dock = DockStyle.Fill, PlaceholderText = "例: WEBサーバ群" };
            txtName.TextChanged += (_, _) => _plan.Racks[idx].Name = txtName.Text;
            var txtMemo = new TextBox { Text = rack.Memo, Dock = DockStyle.Fill, Multiline = true, Height = 40, PlaceholderText = "備考・注意事項" };
            txtMemo.TextChanged += (_, _) => _plan.Racks[idx].Memo = txtMemo.Text;
            AddRow(0, "ラック番号", txtId);
            AddRow(1, "名称 / 用途", txtName);
            AddRow(2, "メモ", txtMemo);

            // 写真エリア（入力フィールドの下に独立配置）
            var lblPhoto = new Label { Text = "写真", Left = 8, Top = 155, Width = 92, Height = 20, TextAlign = ContentAlignment.MiddleLeft };
            var photoPanel = CreatePhotoPanel("rack", idx, rack.Photos);
            photoPanel.Left = 108; photoPanel.Top = 152; photoPanel.Height = 98;
            photoPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            grp.SizeChanged += (_, _) => photoPanel.Width = grp.ClientSize.Width - 120;

            // 削除ボタン
            var btnDel = new Button { Text = "このラックを削除", Dock = DockStyle.Bottom, Height = 26, FlatStyle = FlatStyle.Flat, ForeColor = Color.Crimson };
            btnDel.Click += (_, _) => { _plan.Racks.RemoveAt(idx); RefreshRacks(); };

            grp.Controls.Add(tblLayout);
            grp.Controls.Add(lblPhoto);
            grp.Controls.Add(photoPanel);
            grp.Controls.Add(btnDel);
            return grp;
        }

        private void btnAddRack_Click(object? sender, EventArgs e)
        {
            _plan.Racks.Add(new RackInfo());
            RefreshRacks();
        }

        // ═══════════════════════════════════════
        //  DEVICES
        // ═══════════════════════════════════════
        private void RefreshDevices()
        {
            panelDevices.SuspendLayout();
            panelDevices.Controls.Clear();
            int yPos = 0;
            for (int i = 0; i < _plan.Devices.Count; i++)
            {
                var panel = CreateDevicePanel(i);
                panel.Dock = DockStyle.None;
                panel.Top  = yPos;
                panel.Left = 0;
                panel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                panelDevices.Controls.Add(panel);
                yPos += panel.Height + 6;
            }
            panelDevices.ResumeLayout();
            // mapCanvas が生成済みの場合のみ更新
            if (mapCanvas != null) RefreshConnectionMap();
        }

        private GroupBox CreateDevicePanel(int idx)
        {
            var dev = _plan.Devices[idx];
            // grp 幅を panelDevices の現在幅で初期化（スクロールバー分を引く）
            int initialW = panelDevices.ClientSize.Width > 0
                ? panelDevices.ClientSize.Width : 600;
            var grp = new GroupBox
            {
                Text = $"デバイス {idx + 1}",
                Width = initialW,
                Height = 480,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 6)
            };
            // panelDevices のリサイズに追従
            panelDevices.SizeChanged += (_, _) => grp.Width = panelDevices.ClientSize.Width;

            // ── 入力フィールド ──
            var tbl = new TableLayoutPanel
            {
                Left = 8, Top = 20,
                Width = initialW - 16,   // 初期幅を明示
                Height = 162,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                ColumnCount = 2, RowCount = 4
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            // grp.SizeChanged は photoPanel 宣言後に登録（下で定義）

            void AddRow(int row, string label, Control ctrl)
            {
                tbl.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
                tbl.Controls.Add(ctrl, 1, row);
            }

            var txtName = new TextBox { Text = dev.DeviceName, Dock = DockStyle.Fill, PlaceholderText = "例: SW-CORE-01" };
            txtName.TextChanged += (_, _) => _plan.Devices[idx].DeviceName = txtName.Text;
            var txtModel = new TextBox { Text = dev.ModelSerial, Dock = DockStyle.Fill, PlaceholderText = "例: Catalyst 9300" };
            txtModel.TextChanged += (_, _) => _plan.Devices[idx].ModelSerial = txtModel.Text;
            var txtIp = new TextBox { Text = dev.PortInfo, Dock = DockStyle.Fill, PlaceholderText = "例: Gi0/1, Gi0/2" };
            txtIp.TextChanged += (_, _) => _plan.Devices[idx].PortInfo = txtIp.Text;
            var txtMemo = new TextBox { Text = dev.Memo, Dock = DockStyle.Fill, Multiline = true, Height = 36 };
            txtMemo.TextChanged += (_, _) => _plan.Devices[idx].Memo = txtMemo.Text;

            AddRow(0, "デバイス名", txtName);
            AddRow(1, "型番 / シリアル", txtModel);
            AddRow(2, "ポート情報", txtIp);
            AddRow(3, "備考", txtMemo);

            // ── 写真エリア ──
            var lblPhoto = new Label { Text = "写真", Left = 8, Width = 92, Height = 20,
                TextAlign = ContentAlignment.MiddleLeft };
            var photoPanel = CreatePhotoPanel("device", idx, dev.Photos);
            photoPanel.Left = 108; photoPanel.Height = 98;
            photoPanel.Width = Math.Max(10, initialW - 120);
            photoPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            // photoPanel 宣言後に SizeChanged を登録
            grp.SizeChanged += (_, _) =>
            {
                tbl.Width = Math.Max(10, grp.ClientSize.Width - 16);
                if (grp.ClientSize.Width > 120)
                    photoPanel.Width = grp.ClientSize.Width - 120;
            };

            // tbl の実高さが確定した後に写真位置とGroupBox高さを更新
            void UpdateLayout()
            {
                int photoTop = tbl.Top + tbl.Height + 8;
                lblPhoto.Top   = photoTop + 2;
                photoPanel.Top = photoTop;
                grp.Height = photoTop + 98 + 30 + 8;
            }
            // HandleCreated 後に一度だけレイアウトを確定（SizeChanged は使わない）
            grp.HandleCreated += (_, _) => UpdateLayout();
            // 初期値（HandleCreated 前の仮配置）
            UpdateLayout();

            var btnDel = new Button { Text = "このデバイスを削除", Dock = DockStyle.Bottom, Height = 26, FlatStyle = FlatStyle.Flat, ForeColor = Color.Crimson };
            btnDel.Click += (_, _) => { _plan.Devices.RemoveAt(idx); RefreshDevices(); };

            grp.Controls.Add(tbl);
            grp.Controls.Add(lblPhoto);
            grp.Controls.Add(photoPanel);
            grp.Controls.Add(btnDel);
            return grp;
        }

        private void btnAddDevice_Click(object? sender, EventArgs e)
        {
            _plan.Devices.Add(new DeviceInfo());
            RefreshDevices();
        }

        // ═══════════════════════════════════════
        //  PHOTO PANEL
        // ═══════════════════════════════════════
        private FlowLayoutPanel CreatePhotoPanel(string section, int idx, List<PhotoItem> photos)
        {
            // THUMB_W: 画像+ボタン2つが並ぶ幅。注釈(52)+✕(26)+間隔 = 84px 以上必要
            const int THUMB_W  = 100;  // サムネイル全体幅
            const int IMG_H    = 68;   // 画像部分の高さ
            const int BTN_H    = 24;   // ボタン行の高さ
            const int THUMB_H  = IMG_H + BTN_H + 2; // 合計 94px

            var panel = new FlowLayoutPanel
            {
                AutoScroll   = false,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Height = THUMB_H + 4,
                BackColor = Color.Transparent
            };

            for (int pi = 0; pi < photos.Count; pi++)
            {
                var photo = photos[pi];
                var thumb = new Panel { Width = THUMB_W, Height = THUMB_H, Margin = new Padding(2, 0, 4, 0) };

                var pb = new PictureBox
                {
                    Width = THUMB_W, Height = IMG_H, Top = 0, Left = 0,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand,
                    BackColor = Color.WhiteSmoke
                };
                try
                {
                    if (!string.IsNullOrEmpty(photo.AnnotatedBase64))
                    {
                        var b64 = photo.AnnotatedBase64;
                        int ci = b64.IndexOf(',');
                        if (ci >= 0) b64 = b64[(ci + 1)..];
                        using var ms = new MemoryStream(Convert.FromBase64String(b64));
                        pb.Image = Image.FromStream(ms).GetThumbnailImage(THUMB_W, IMG_H, null, IntPtr.Zero);
                    }
                    else if (File.Exists(photo.FilePath))
                    {
                        using var tmp = Image.FromFile(photo.FilePath);
                        pb.Image = tmp.GetThumbnailImage(THUMB_W, IMG_H, null, IntPtr.Zero);
                    }
                }
                catch { pb.BackColor = Color.LightGray; }

                var localPi = pi;

                // ── ボタン行: 注釈(左寄せ・余白)＋✕(右端) ──
                var btnAnn = new Button
                {
                    Text = "注釈",
                    Left = 0, Top = IMG_H + 1,
                    Width = 66, Height = BTN_H,
                    Font = new Font("Meiryo UI", 8), FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(232, 241, 252),
                    ForeColor = Color.FromArgb(46, 125, 224)
                };
                btnAnn.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
                btnAnn.Click += (_, _) => OpenAnnotation(section, idx, localPi);

                var btnDel = new Button
                {
                    Text = "✕",
                    Left = 68, Top = IMG_H + 1,
                    Width = 30, Height = BTN_H,
                    Font = new Font("Meiryo UI", 9), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.Crimson
                };
                btnDel.FlatAppearance.BorderSize = 0;
                btnDel.Click += (_, _) =>
                {
                    if (section == "rack") _plan.Racks[idx].Photos.RemoveAt(localPi);
                    else _plan.Devices[idx].Photos.RemoveAt(localPi);
                    RefreshSection(section);
                };

                thumb.Controls.AddRange(new Control[] { pb, btnAnn, btnDel });
                panel.Controls.Add(thumb);
            }

            // ── 写真追加ボタン ──
            var btnUpload = new Button
            {
                Text = "+ 写真追加",
                Width = THUMB_W, Height = THUMB_H,
                Margin = new Padding(2, 0, 2, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = Color.FromArgb(46, 125, 224),
                Font = new Font("Meiryo UI", 8, FontStyle.Bold)
            };
            btnUpload.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
            btnUpload.Click += (_, _) => UploadPhoto(section, idx);
            panel.Controls.Add(btnUpload);

            return panel;
        }

        private void UploadPhoto(string section, int idx)
        {
            using var ofd = new OpenFileDialog
            {
                Title = "写真を選択",
                Filter = "画像ファイル|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff|すべてのファイル|*.*",
                Multiselect = true
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            var photoList = section == "rack" ? _plan.Racks[idx].Photos : _plan.Devices[idx].Photos;
            foreach (var path in ofd.FileNames)
                photoList.Add(new PhotoItem { FilePath = path });

            RefreshSection(section);
        }

        private void OpenAnnotation(string section, int idx, int photoIdx)
        {
            var photoList = section == "rack" ? _plan.Racks[idx].Photos : _plan.Devices[idx].Photos;
            var photo = photoList[photoIdx];

            AnnotationForm annForm;
            if (!string.IsNullOrEmpty(photo.AnnotatedBase64))
            {
                var base64 = photo.AnnotatedBase64;
                int ci = base64.IndexOf(',');
                if (ci >= 0) base64 = base64[(ci + 1)..];
                annForm = new AnnotationForm(Convert.FromBase64String(base64));
            }
            else if (File.Exists(photo.FilePath))
            {
                annForm = new AnnotationForm(photo.FilePath);
            }
            else
            {
                MessageBox.Show("画像ファイルが見つかりません。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (annForm.ShowDialog(this) == DialogResult.OK && annForm.ResultBitmap != null)
            {
                using var ms = new MemoryStream();
                annForm.ResultBitmap.Save(ms, ImageFormat.Png);
                photo.AnnotatedBase64 = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
                RefreshSection(section);
            }
        }

        private void RefreshSection(string section)
        {
            if (section == "rack") RefreshRacks();
            else RefreshDevices();
        }

        // ═══════════════════════════════════════
        //  SAVE / EXPORT
        // ═══════════════════════════════════════
        private void btnSaveTemplate_Click(object? sender, EventArgs e)
        {
            ReadFieldsToModel();
            using var dlg = new InputDialog("テンプレートとして保存", "テンプレート名:", _plan.DcInfo.DcName.Length > 0 ? _plan.DcInfo.DcName : "作業計画書");
            if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.InputValue)) return;

            try
            {
                TemplateService.SaveTemplate(_plan, dlg.InputValue);
                MessageBox.Show($"「{dlg.InputValue}」として保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存に失敗しました: " + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExportPdf_Click(object? sender, EventArgs e)
        {
            ReadFieldsToModel();
            using var sfd = new SaveFileDialog
            {
                Title = "PDF出力先を選択",
                Filter = "PDF|*.pdf",
                FileName = $"作業計画書_{_plan.DcInfo.DcName}_{DateTime.Now:yyyyMMdd}.pdf"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                Cursor = Cursors.WaitCursor;
                var mapBmp = _plan.Connections.Count > 0 ? RenderConnectionMapBitmap() : null;
                PdfExportService.Export(_plan, sfd.FileName, mapBmp);
                Cursor = Cursors.Default;
                if (MessageBox.Show("PDFを出力しました。\n開きますか？", "完了", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show("PDF出力に失敗しました: " + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnPreview_Click(object? sender, EventArgs e)
        {
            ReadFieldsToModel();
            var tempPath = Path.Combine(Path.GetTempPath(), $"WorkPlanPreview_{Guid.NewGuid()}.pdf");
            try
            {
                var mapBmp = _plan.Connections.Count > 0 ? RenderConnectionMapBitmap() : null;
            PdfExportService.Export(_plan, tempPath, mapBmp);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tempPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("プレビューに失敗しました: " + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ═══════════════════════════════════════
        //  UTILS
        // ═══════════════════════════════════════
        private static WorkPlan DeepCopy(WorkPlan plan)
        {
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(plan);
            return Newtonsoft.Json.JsonConvert.DeserializeObject<WorkPlan>(json)!;
        }

        // ═══════════════════════════════════════
        //  InitializeComponent
        // ═══════════════════════════════════════
        private void InitializeComponent()
        {
            Text = "作業計画書作成";
            Size = new Size(820, 750);
            MinimumSize = new Size(700, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(244, 245, 248);

            // ── タブコントロール ──
            var tabs = new TabControl { Dock = DockStyle.Fill };

            tabs.TabPages.Add(CreateDcTab());
            tabs.TabPages.Add(CreateChecklistTab());
            tabs.TabPages.Add(CreateStepsTab());
            tabs.TabPages.Add(CreateRacksTab());
            tabs.TabPages.Add(CreateDevicesTab());
            tabs.TabPages.Add(CreateConnectionMapTab());

            // ── ボトムバー ──
            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Color.White,
                Padding = new Padding(8)
            };
            bottomBar.Paint += (s, e) =>
            {
                e.Graphics.DrawLine(new Pen(Color.FromArgb(208, 213, 224)), 0, 0, ((Control)s!).Width, 0);
            };

            var btnPreview = new Button { Text = "👁 プレビュー", Width = 110, Height = 34, Left = 8, Top = 8, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 51, 84), ForeColor = Color.White };
            btnPreview.FlatAppearance.BorderSize = 0;
            btnPreview.Click += btnPreview_Click;

            var btnSaveTemplate = new Button { Text = "💾 テンプレート保存", Width = 140, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 60, 80), ForeColor = Color.White };
            btnSaveTemplate.FlatAppearance.BorderSize = 0;
            btnSaveTemplate.Click += btnSaveTemplate_Click;

            var btnExportPdf = new Button { Text = "📄 PDF出力", Width = 110, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(26, 140, 92), ForeColor = Color.White };
            btnExportPdf.FlatAppearance.BorderSize = 0;
            btnExportPdf.Click += btnExportPdf_Click;

            var flowRight = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 310, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(4) };
            flowRight.Controls.AddRange(new Control[] { btnPreview, btnSaveTemplate, btnExportPdf });

            bottomBar.Controls.Add(flowRight);

            Controls.Add(tabs);
            Controls.Add(bottomBar);
        }

        // ── タブ生成ヘルパー ──
        private TabPage CreateDcTab()
        {
            var tab = new TabPage("🏢 DC情報");
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10), AutoScroll = true };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void AddRow(string label, Control ctrl, bool fullWidth = false)
            {
                tbl.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Font = new Font("Meiryo UI", 9, FontStyle.Bold) }, 0, tbl.RowCount);
                if (fullWidth) { tbl.SetColumnSpan(ctrl, 2); tbl.Controls.Add(ctrl, 0, tbl.RowCount); }
                else tbl.Controls.Add(ctrl, 1, tbl.RowCount);
                tbl.RowCount++;
            }

            txtDcName = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 東京DC 第3棟" };
            dtpWorkDate = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 2025/01/15 10:00" };
            txtWorker = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 山田 太郎" };
            txtApprover = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 鈴木 部長" };
            txtFloor = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 3F エリアB" };
            txtEmergency = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "例: 080-XXXX-XXXX" };
            txtSummary = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 80, PlaceholderText = "作業の目的・概要を入力" };

            AddRow("DC / 局舎名", txtDcName);
            AddRow("作業日時", dtpWorkDate);
            AddRow("作業者", txtWorker);
            AddRow("承認者", txtApprover);
            AddRow("フロア / ゾーン", txtFloor);
            AddRow("緊急連絡先", txtEmergency);
            AddRow("作業概要", txtSummary);

            tab.Controls.Add(tbl);
            return tab;
        }

        private TabPage CreateChecklistTab()
        {
            var tab = new TabPage("🎒 チェックリスト");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            panelChecklist = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            btnAddChecklist = new Button
            {
                Text = "＋ 持ち物を追加",
                Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = Color.FromArgb(46, 125, 224),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            btnAddChecklist.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
            btnAddChecklist.Click += btnAddChecklist_Click;

            layout.Controls.Add(panelChecklist, 0, 0);
            layout.Controls.Add(btnAddChecklist, 0, 1);
            tab.Controls.Add(layout);
            return tab;
        }

        private TabPage CreateStepsTab()
        {
            var tab = new TabPage("📝 作業手順");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            panelSteps = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            btnAddStep = new Button
            {
                Text = "＋ 手順を追加",
                Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = Color.FromArgb(46, 125, 224),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            btnAddStep.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
            btnAddStep.Click += btnAddStep_Click;

            layout.Controls.Add(panelSteps, 0, 0);
            layout.Controls.Add(btnAddStep, 0, 1);
            tab.Controls.Add(layout);
            return tab;
        }

        private TabPage CreateRacksTab()
        {
            var tab = new TabPage("🗄️ ラック情報");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            panelRacks = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            btnAddRack = new Button
            {
                Text = "＋ ラックを追加",
                Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = Color.FromArgb(46, 125, 224),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            btnAddRack.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
            btnAddRack.Click += btnAddRack_Click;

            layout.Controls.Add(panelRacks, 0, 0);
            layout.Controls.Add(btnAddRack, 0, 1);
            tab.Controls.Add(layout);
            return tab;
        }

        private TabPage CreateDevicesTab()
        {
            var tab = new TabPage("💻 デバイス情報");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            panelDevices = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            btnAddDevice = new Button
            {
                Text = "＋ デバイスを追加",
                Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = Color.FromArgb(46, 125, 224),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            btnAddDevice.FlatAppearance.BorderColor = Color.FromArgb(46, 125, 224);
            btnAddDevice.Click += btnAddDevice_Click;

            layout.Controls.Add(panelDevices, 0, 0);
            layout.Controls.Add(btnAddDevice, 0, 1);
            tab.Controls.Add(layout);
            return tab;
        }

        private TabPage CreateConnectionMapTab()
        {
            var tab = new TabPage("🔗 接続マップ");

            // ── ツールバー ──
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White, Padding = new Padding(6,4,6,4) };
            toolbar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(208,213,224)), 0, toolbar.Height-1, toolbar.Width, toolbar.Height-1);

            var btnReset = new Button
            {
                Text = "↺ 配置リセット", Left = 8, Top = 6, Width = 110, Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(244,245,248),
                ForeColor = Color.FromArgb(26,37,64),
                Font = new Font("Meiryo UI", 8, FontStyle.Bold)
            };
            btnReset.FlatAppearance.BorderColor = Color.FromArgb(200,208,220);
            btnReset.Click += (_, _) => { _devicePositions.Clear(); RefreshConnectionMap(); };
            toolbar.Controls.Add(btnReset);

            var lblHint = new Label
            {
                Text = "ボックスをドラッグして自由に配置できます　／　PDF出力に自動で含まれます",
                Left = 126, Top = 12, AutoSize = true,
                ForeColor = Color.Gray, Font = new Font("Meiryo UI", 8)
            };
            toolbar.Controls.Add(lblHint);

            // ── 接続リスト（キャンバス右側） ──
            var rightPanel = new Panel { Dock = DockStyle.Right, Width = 300, BackColor = Color.White };
            rightPanel.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(208,213,224)), 0, 0, 0, rightPanel.Height);

            var connListPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6) };
            var btnAddLink = new Button
            {
                Text = "＋ 接続を追加", Dock = DockStyle.Bottom, Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232,241,252), ForeColor = Color.FromArgb(46,125,224),
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            btnAddLink.FlatAppearance.BorderColor = Color.FromArgb(46,125,224);
            btnAddLink.Click += (_, _) =>
            {
                _plan.Connections.Add(new WorkPlanApp.Models.DeviceLink());
                RefreshLinkList(connListPanel);
                RefreshConnectionMap();
            };

            void RefreshLinkList(Panel panel)
            {
                panel.Controls.Clear();
                const int ROW_H = 120;
                for (int li = 0; li < _plan.Connections.Count; li++)
                {
                    var link = _plan.Connections[li];
                    int localLi = li;
                    var card = new Panel
                    {
                        Left = 0, Top = li * (ROW_H + 4), Width = panel.ClientSize.Width - 2,
                        Height = ROW_H, BackColor = Color.FromArgb(248,250,253),
                        Padding = new Padding(6)
                    };
                    card.Paint += (s, e) =>
                        e.Graphics.DrawRectangle(new Pen(Color.FromArgb(200,210,228)), 0, 0, card.Width-1, card.Height-1);
                    panel.SizeChanged += (_, _) => card.Width = panel.ClientSize.Width - 2;

                    // 行ラベルと入力
                    void AddField(string lbl, string val, int top, Action<string> setter)
                    {
                        card.Controls.Add(new Label { Text = lbl, Left=2, Top=top, Width=60, Height=18,
                            Font=new Font("Meiryo UI",7,FontStyle.Bold), ForeColor=Color.FromArgb(80,100,130) });
                        var tb = new TextBox { Text=val, Left=64, Top=top, Width=card.Width-70, Height=20,
                            Font=new Font("Meiryo UI",8), BorderStyle=BorderStyle.FixedSingle,
                            Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top };
                        tb.TextChanged += (_, _) => { setter(tb.Text); RefreshConnectionMap(); };
                        card.SizeChanged += (_, _) => tb.Width = card.Width - 70;
                        card.Controls.Add(tb);
                    }

                    var devNames = _plan.Devices.Select(d => d.DeviceName).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();

                    // DeviceA（コンボ）
                    card.Controls.Add(new Label { Text="デバイスA", Left=2, Top=4, Width=60, Height=18,
                        Font=new Font("Meiryo UI",7,FontStyle.Bold), ForeColor=Color.FromArgb(80,100,130) });
                    var cbA = new ComboBox { Left=64, Top=4, Width=card.Width-70, Height=22,
                        Font=new Font("Meiryo UI",8), DropDownStyle=ComboBoxStyle.DropDown,
                        Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top };
                    cbA.Items.AddRange(devNames); cbA.Text = link.DeviceA;
                    cbA.TextChanged += (_, _) => { _plan.Connections[localLi].DeviceA = cbA.Text; RefreshConnectionMap(); };
                    card.SizeChanged += (_, _) => cbA.Width = card.Width - 70;
                    card.Controls.Add(cbA);

                    AddField("ポートA", link.PortA,  28, v => _plan.Connections[localLi].PortA = v);

                    // DeviceB（コンボ）
                    card.Controls.Add(new Label { Text="デバイスB", Left=2, Top=52, Width=60, Height=18,
                        Font=new Font("Meiryo UI",7,FontStyle.Bold), ForeColor=Color.FromArgb(80,100,130) });
                    var cbB = new ComboBox { Left=64, Top=52, Width=card.Width-70, Height=22,
                        Font=new Font("Meiryo UI",8), DropDownStyle=ComboBoxStyle.DropDown,
                        Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top };
                    cbB.Items.AddRange(devNames); cbB.Text = link.DeviceB;
                    cbB.TextChanged += (_, _) => { _plan.Connections[localLi].DeviceB = cbB.Text; RefreshConnectionMap(); };
                    card.SizeChanged += (_, _) => cbB.Width = card.Width - 70;
                    card.Controls.Add(cbB);

                    AddField("ポートB", link.PortB,  76, v => _plan.Connections[localLi].PortB = v);
                    AddField("備考",   link.Memo,    100, v => _plan.Connections[localLi].Memo  = v);

                    var btnDel = new Button { Text="✕", Left=card.Width-22, Top=2, Width=20, Height=20,
                        FlatStyle=FlatStyle.Flat, ForeColor=Color.Crimson, Font=new Font("Meiryo UI",8) };
                    btnDel.FlatAppearance.BorderSize = 0;
                    btnDel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
                    btnDel.Click += (_, _) => { _plan.Connections.RemoveAt(localLi); RefreshLinkList(panel); RefreshConnectionMap(); };
                    card.Controls.Add(btnDel);

                    panel.Controls.Add(card);
                }
            }

            tab.Enter += (_, _) => { RefreshLinkList(connListPanel); RefreshConnectionMap(); };
            btnAddLink.Click += (_, _) => RefreshLinkList(connListPanel); // 追加後も再描画

            rightPanel.Controls.Add(connListPanel);
            rightPanel.Controls.Add(btnAddLink);

            // ── キャンバス（スクロール可能な大きなPanel） ──
            var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(240,242,246) };

            mapCanvas = new Panel
            {
                Left = 0, Top = 0, Width = 1400, Height = 1000,
                BackColor = Color.White
            };
            mapCanvas.Paint += MapCanvas_Paint;
            scrollPanel.Controls.Add(mapCanvas);

            tab.Controls.Add(rightPanel);
            tab.Controls.Add(scrollPanel);
            tab.Controls.Add(toolbar);
            return tab;
        }

        // キャンバスのPaint：接続線のみ描画（ボックスはControl）
        private void MapCanvas_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            const int BOX_W = 160, BOX_H = 52;
            using var linePen   = new Pen(Color.FromArgb(46,125,224), 2f);
            using var labelFont = new Font("Meiryo UI", 7.5f);
            using var labelBg   = new SolidBrush(Color.FromArgb(220,232,241,252));
            using var labelFg   = new SolidBrush(Color.FromArgb(26,37,64));
            using var memoFg    = new SolidBrush(Color.FromArgb(140,100,30));

            var devices = _plan.Devices.Where(d => !string.IsNullOrWhiteSpace(d.DeviceName)).ToList();

            // デバイス名→中心座標マップ
            var centers = new Dictionary<string, PointF>();
            foreach (var dev in devices)
            {
                if (_devicePositions.TryGetValue(dev.DeviceName, out var pos))
                    centers[dev.DeviceName] = new PointF(pos.X + BOX_W / 2f, pos.Y + BOX_H / 2f);
            }

            // 接続線（ペア単位）
            foreach (var link in _plan.Connections)
            {
                if (!centers.TryGetValue(link.DeviceA, out var src)) continue;
                if (!centers.TryGetValue(link.DeviceB, out var dst)) continue;
                g.DrawLine(linePen, src, dst);

                // 方向ベクトルを正規化（src→dst）
                float dx = dst.X - src.X, dy = dst.Y - src.Y;
                float len = MathF.Sqrt(dx*dx + dy*dy);
                if (len < 1f) continue;
                float ux = dx/len, uy = dy/len;

                // ボックスの実際の縁から OFFSET px 外側にラベルを配置
                const float OFFSET = 14f;
                var p1 = BoxEdgePoint(src.X, src.Y, BOX_W, BOX_H,  ux,  uy, OFFSET); // src縁 → dst方向
                var p2 = BoxEdgePoint(dst.X, dst.Y, BOX_W, BOX_H, -ux, -uy, OFFSET); // dst縁 → src方向

                float midDist = MathF.Sqrt((p2.X-p1.X)*(p2.X-p1.X)+(p2.Y-p1.Y)*(p2.Y-p1.Y));

                if (!string.IsNullOrWhiteSpace(link.PortA)) DrawPortLabel(g, link.PortA, p1.X, p1.Y, labelFont, labelBg, labelFg);
                if (!string.IsNullOrWhiteSpace(link.PortB)) DrawPortLabel(g, link.PortB, p2.X, p2.Y, labelFont, labelBg, labelFg);
                if (!string.IsNullOrWhiteSpace(link.Memo) && midDist > 40f)
                    DrawPortLabel(g, link.Memo, (src.X+dst.X)/2f, (src.Y+dst.Y)/2f - 12, labelFont, labelBg, memoFg);
            }
        }



        // ── 接続マップ再構築（ドラッグ可能ボックスをキャンバスに配置） ──
        public void RefreshConnectionMap()
        {
            if (mapCanvas == null || mapCanvas.IsDisposed) return;
            // UIスレッド以外からの呼び出し対策
            if (mapCanvas.InvokeRequired) { mapCanvas.Invoke(RefreshConnectionMap); return; }

            var devices = _plan.Devices.Where(d => !string.IsNullOrWhiteSpace(d.DeviceName)).ToList();

            // キャンバスから既存ボックスをすべて除去
            mapCanvas.Controls.Clear();

            if (!devices.Any() && _plan.Connections.Count == 0) { mapCanvas.Invalidate(); return; }

            const int BOX_W = 160, BOX_H = 56, H_GAP = 80, V_GAP = 60, COLS = 3, MARGIN = 24;

            // デフォルト位置（辞書にない場合に割り当て）
            for (int i = 0; i < devices.Count; i++)
            {
                var name = devices[i].DeviceName;
                if (!_devicePositions.ContainsKey(name))
                {
                    int col = i % COLS, row = i / COLS;
                    _devicePositions[name] = new Point(MARGIN + col * (BOX_W + H_GAP),
                                                        MARGIN + row * (BOX_H + V_GAP));
                }
            }

            // キャンバスサイズをボックスの最大座標に合わせて拡張
            int maxX = 400, maxY = 300;
            foreach (var pos in _devicePositions.Values)
            {
                maxX = Math.Max(maxX, pos.X + BOX_W + MARGIN * 2);
                maxY = Math.Max(maxY, pos.Y + BOX_H + MARGIN * 2);
            }
            mapCanvas.Width  = Math.Max(mapCanvas.Width,  maxX);
            mapCanvas.Height = Math.Max(mapCanvas.Height, maxY);
            // デバイスボックス（ドラッグ可能Panel）を生成
            foreach (var dev in devices)
            {
                var pos = _devicePositions[dev.DeviceName];
                var box = CreateDraggableDeviceBox(dev, pos, BOX_W, BOX_H);
                mapCanvas.Controls.Add(box);
                box.BringToFront(); // ボックスを線の前面に
            }

            mapCanvas.Invalidate();
        }

        // ── ドラッグ可能なデバイスボックスを生成 ──
        private Panel CreateDraggableDeviceBox(WorkPlanApp.Models.DeviceInfo dev, Point pos, int w, int h)
        {
            var box = new Panel
            {
                Left = pos.X, Top = pos.Y, Width = w, Height = h,
                BackColor = Color.FromArgb(232, 241, 252),
                Cursor = Cursors.SizeAll,
                Tag = dev.DeviceName
            };

            // 上帯（デバイス名）
            var header = new Panel
            {
                Dock = DockStyle.Top, Height = 22,
                BackColor = Color.FromArgb(26, 37, 64)
            };
            var lblName = new Label
            {
                Text = dev.DeviceName, Dock = DockStyle.Fill,
                ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Meiryo UI", 9, FontStyle.Bold)
            };
            header.Controls.Add(lblName);

            // 本体（型番・ポート）
            var lblModel = new Label
            {
                Text = dev.ModelSerial, Dock = DockStyle.Top, Height = 18,
                ForeColor = Color.FromArgb(80, 98, 128), TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Meiryo UI", 7.5f)
            };
            var lblPort = new Label
            {
                Text = string.IsNullOrWhiteSpace(dev.PortInfo) ? "" : $"Port: {dev.PortInfo}",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(100, 100, 150), TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Meiryo UI", 7f)
            };
            box.Controls.Add(lblPort);
            box.Controls.Add(lblModel);
            box.Controls.Add(header);

            // 影を親Paintで描画
            box.Paint += (s, e) =>
            {
                var rc = new Rectangle(0, 0, box.Width - 1, box.Height - 1);
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(26, 37, 64), 1.5f), rc);
            };

            // ── ドラッグ処理 ──
            Point dragStart = Point.Empty;
            bool dragging = false;

            MouseEventHandler onDown = (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                dragStart = e.Location;
                box.BringToFront();
            };
            MouseEventHandler onMove = (s, e) =>
            {
                if (!dragging) return;
                int nx = Math.Max(0, box.Left + e.X - dragStart.X);
                int ny = Math.Max(0, box.Top  + e.Y - dragStart.Y);
                box.Left = nx; box.Top = ny;
                _devicePositions[dev.DeviceName] = new Point(nx, ny);
                // ドラッグ先がキャンバスを超えたら拡張
                if (nx + box.Width  + 16 > mapCanvas.Width)  mapCanvas.Width  = nx + box.Width  + 100;
                if (ny + box.Height + 16 > mapCanvas.Height) mapCanvas.Height = ny + box.Height + 100;
                mapCanvas.Invalidate(); // 接続線を再描画
            };
            MouseEventHandler onUp = (s, e) => { dragging = false; };

            // ボックス本体と全子コントロールにドラッグイベントを登録
            foreach (Control c in new Control[]{ box, header, lblName, lblModel, lblPort })
            {
                c.MouseDown += onDown;
                c.MouseMove += onMove;
                c.MouseUp   += onUp;
                c.Cursor = Cursors.SizeAll;
            }

            return box;
        }

        // PDF生成用：現在の_devicePositionsを使ってビットマップを返す
        public Bitmap RenderConnectionMapBitmap()
        {
            var devices = _plan.Devices.Where(d => !string.IsNullOrWhiteSpace(d.DeviceName)).ToList();
            const int BOX_W = 160, BOX_H = 56;

            // キャンバスの全ボックスが収まるサイズを計算
            int maxX = 400, maxY = 200;
            foreach (var dev in devices)
            {
                if (_devicePositions.TryGetValue(dev.DeviceName, out var p))
                {
                    maxX = Math.Max(maxX, p.X + BOX_W + 20);
                    maxY = Math.Max(maxY, p.Y + BOX_H + 40);
                }
            }

            var bmp = new Bitmap(maxX, maxY);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);

            var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // 接続線（先に描画）
            using var linePen   = new Pen(Color.FromArgb(46,125,224), 2f);
            using var labelFont = new Font("Meiryo UI", 7.5f);
            using var labelBg   = new SolidBrush(Color.FromArgb(220,232,241,252));
            using var labelFg   = new SolidBrush(Color.FromArgb(26,37,64));
            using var memoFg    = new SolidBrush(Color.FromArgb(140,100,30));

            var centers = new Dictionary<string, PointF>();
            foreach (var dev in devices)
                if (_devicePositions.TryGetValue(dev.DeviceName, out var p))
                    centers[dev.DeviceName] = new PointF(p.X + BOX_W/2f, p.Y + BOX_H/2f);

            foreach (var link in _plan.Connections)
            {
                if (!centers.TryGetValue(link.DeviceA, out var src)) continue;
                if (!centers.TryGetValue(link.DeviceB, out var dst)) continue;
                g.DrawLine(linePen, src, dst);
                float dx=dst.X-src.X, dy=dst.Y-src.Y;
                float len=MathF.Sqrt(dx*dx+dy*dy); if(len<1f) continue;
                float ux=dx/len, uy=dy/len;
                const float OFF=14f;
                var p1=BoxEdgePoint(src.X,src.Y,BOX_W,BOX_H, ux, uy,OFF);
                var p2=BoxEdgePoint(dst.X,dst.Y,BOX_W,BOX_H,-ux,-uy,OFF);
                float midDist=MathF.Sqrt((p2.X-p1.X)*(p2.X-p1.X)+(p2.Y-p1.Y)*(p2.Y-p1.Y));
                if (!string.IsNullOrWhiteSpace(link.PortA)) DrawPortLabel(g,link.PortA,p1.X,p1.Y,labelFont,labelBg,labelFg);
                if (!string.IsNullOrWhiteSpace(link.PortB)) DrawPortLabel(g,link.PortB,p2.X,p2.Y,labelFont,labelBg,labelFg);
                if (!string.IsNullOrWhiteSpace(link.Memo) && midDist>40f)
                    DrawPortLabel(g,link.Memo,(src.X+dst.X)/2f,(src.Y+dst.Y)/2f-12,labelFont,labelBg,memoFg);
            }

            // ── ボックス描画（接続線の上に重ねる）──
            using var hdrBrush  = new SolidBrush(Color.FromArgb(26, 37, 64));
            using var bodyBrush = new SolidBrush(Color.FromArgb(232, 241, 252));
            using var boxPen    = new Pen(Color.FromArgb(26, 37, 64), 1.5f);
            using var shadowBr  = new SolidBrush(Color.FromArgb(25, 0, 0, 0));
            using var nameFont  = new Font("Meiryo UI", 9f, FontStyle.Bold);
            using var subFont   = new Font("Meiryo UI", 7.5f);
            using var portFont  = new Font("Meiryo UI", 7f);
            using var whiteBr   = new SolidBrush(Color.White);
            using var grayBr    = new SolidBrush(Color.FromArgb(80, 98, 128));
            using var portBr    = new SolidBrush(Color.FromArgb(100, 100, 150));

            foreach (var dev in devices)
            {
                if (!_devicePositions.TryGetValue(dev.DeviceName, out var p)) continue;
                // 影
                g.FillRectangle(shadowBr, new Rectangle(p.X + 3, p.Y + 3, BOX_W, BOX_H));
                // 本体
                g.FillRectangle(bodyBrush, new Rectangle(p.X, p.Y, BOX_W, BOX_H));
                g.DrawRectangle(boxPen,    new Rectangle(p.X, p.Y, BOX_W, BOX_H));
                // ヘッダー帯（上22px）
                g.FillRectangle(hdrBrush, new Rectangle(p.X, p.Y, BOX_W, 22));
                g.DrawString(dev.DeviceName, nameFont, whiteBr,
                    new RectangleF(p.X, p.Y, BOX_W, 22), sfC);
                // 型番
                g.DrawString(dev.ModelSerial, subFont, grayBr,
                    new RectangleF(p.X + 4, p.Y + 24, BOX_W - 8, 16), sfC);
                // ポート情報
                if (!string.IsNullOrWhiteSpace(dev.PortInfo))
                    g.DrawString($"Port: {dev.PortInfo}", portFont, portBr,
                        new RectangleF(p.X + 4, p.Y + 40, BOX_W - 8, 14), sfC);
            }

            return bmp;
        }

        // 中心(cx,cy)のボックス(w×h)から方向(ux,uy)に出た縁の座標を返す
        private static PointF BoxEdgePoint(float cx, float cy, float w, float h, float ux, float uy, float offset)
        {
            // 方向ベクトルがゼロなら中心を返す
            if (MathF.Abs(ux) < 0.0001f && MathF.Abs(uy) < 0.0001f)
                return new PointF(cx, cy);

            float hw = w / 2f, hh = h / 2f;
            // 各辺までの距離を計算して最小を選ぶ
            float tX = ux != 0 ? (ux > 0 ? hw : -hw) / ux : float.MaxValue;
            float tY = uy != 0 ? (uy > 0 ? hh : -hh) / uy : float.MaxValue;
            float t = MathF.Min(MathF.Abs(tX), MathF.Abs(tY));
            // 縁の座標 + offset だけ外側へ
            return new PointF(cx + ux * (t + offset), cy + uy * (t + offset));
        }

        private static void DrawPortLabel(Graphics g, string text, float x, float y,
            Font font, SolidBrush bgBrush, SolidBrush fgBrush)
        {
            var sz = g.MeasureString(text, font);
            var bgRect = new RectangleF(x - sz.Width / 2 - 2, y - sz.Height / 2 - 1, sz.Width + 4, sz.Height + 2);
            g.FillRectangle(bgBrush, bgRect);
            g.DrawString(text, font, fgBrush, new PointF(x - sz.Width / 2, y - sz.Height / 2));
        }

        // ─── フィールド ───
        private TextBox txtDcName = null!, dtpWorkDate = null!, txtWorker = null!, txtApprover = null!;
        private TextBox txtSummary = null!, txtFloor = null!, txtEmergency = null!;
        private Panel panelChecklist = null!, panelSteps = null!, panelRacks = null!, panelDevices = null!;
        private Button btnAddChecklist = null!, btnAddStep = null!, btnAddRack = null!, btnAddDevice = null!;
        private Panel mapCanvas = null!;
        // デバイス名 → キャンバス上の位置（ドラッグで更新）
        private readonly Dictionary<string, Point> _devicePositions = new();
    }

    // マウスを透過しつつ最前面に描画するパネル（接続線・ラベル専用）
    internal class OverlayPanel : Panel
    {
        public OverlayPanel()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { /* 透明のため何もしない */ }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084) // WM_NCHITTEST
            {
                m.Result = (IntPtr)(-1); // HTTRANSPARENT
                return;
            }
            base.WndProc(ref m);
        }
    }
}
