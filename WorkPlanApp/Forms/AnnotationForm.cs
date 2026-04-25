using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WorkPlanApp.Forms
{
    public partial class AnnotationForm : Form
    {
        // ── 注釈モード ──
        public enum Tool { Pen, Arrow, Rectangle, Text }

        private Bitmap _baseBitmap = null!;
        private Bitmap _drawBitmap = null!;
        private Tool _currentTool = Tool.Pen;
        private Color _currentColor = Color.Red;
        private int _strokeWidth = 3;
        private bool _isDrawing;
        private Point _startPoint;
        private Graphics _g = null!;

        // Undo用スタック
        private readonly System.Collections.Generic.Stack<Bitmap> _undoStack = new();

        public Bitmap? ResultBitmap { get; private set; }

        public AnnotationForm(string imagePath)
        {
            InitializeComponent();
            LoadImage(imagePath);
        }

        public AnnotationForm(byte[] imageBytes)
        {
            InitializeComponent();
            using var ms = new MemoryStream(imageBytes);
            var src = new Bitmap(ms);
            _baseBitmap = new Bitmap(src);
            _drawBitmap = new Bitmap(_baseBitmap);
            SetupCanvas();
        }

        private void LoadImage(string path)
        {
            _baseBitmap = new Bitmap(path);
            _drawBitmap = new Bitmap(_baseBitmap);
            SetupCanvas();
        }

        private void SetupCanvas()
        {
            _g = Graphics.FromImage(_drawBitmap);
            _g.SmoothingMode = SmoothingMode.AntiAlias;

            // PictureBoxのサイズをスクリーンに合わせてスケール
            int maxW = Screen.PrimaryScreen!.WorkingArea.Width - 200;
            int maxH = Screen.PrimaryScreen.WorkingArea.Height - 200;
            float scale = Math.Min((float)maxW / _drawBitmap.Width, (float)maxH / _drawBitmap.Height);
            scale = Math.Min(scale, 1f);

            pictureBox.Width = (int)(_drawBitmap.Width * scale);
            pictureBox.Height = (int)(_drawBitmap.Height * scale);
            pictureBox.Image = _drawBitmap;
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;

            ClientSize = new Size(pictureBox.Width + 20, pictureBox.Height + toolStrip.Height + 20 + statusStrip.Height);
        }

        // ─── マウスイベント ───
        private void pictureBox_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            SaveUndoState();
            _isDrawing = true;
            _startPoint = ScaleToImage(e.Location);

            if (_currentTool == Tool.Text)
            {
                _isDrawing = false;
                using var dlg = new InputDialog("テキスト注釈", "テキストを入力:", "");
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.InputValue))
                {
                    using var font = new Font("Meiryo UI", _strokeWidth * 4 + 8, FontStyle.Bold);
                    using var brush = new SolidBrush(_currentColor);
                    _g.DrawString(dlg.InputValue, font, brush, _startPoint);
                    pictureBox.Invalidate();
                }
            }
        }

        private void pictureBox_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!_isDrawing) return;
            var cur = ScaleToImage(e.Location);

            switch (_currentTool)
            {
                case Tool.Pen:
                    using (var pen = new Pen(_currentColor, _strokeWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        _g.DrawLine(pen, _startPoint, cur);
                    _startPoint = cur;
                    break;
                case Tool.Arrow:
                case Tool.Rectangle:
                    // プレビュー：最後のUndoステートから再描画
                    if (_undoStack.TryPeek(out var snap))
                    {
                        _g.DrawImage(snap, 0, 0);
                        DrawShape(_g, _currentTool, _startPoint, cur);
                    }
                    break;
            }
            pictureBox.Invalidate();
        }

        private void pictureBox_MouseUp(object? sender, MouseEventArgs e)
        {
            if (!_isDrawing) return;
            _isDrawing = false;
            var end = ScaleToImage(e.Location);
            if (_currentTool == Tool.Arrow || _currentTool == Tool.Rectangle)
                DrawShape(_g, _currentTool, _startPoint, end);
            pictureBox.Invalidate();
        }

        // ─── 図形描画 ───
        private void DrawShape(Graphics g, Tool tool, Point start, Point end)
        {
            using var pen = new Pen(_currentColor, _strokeWidth);
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.ArrowAnchor;

            if (tool == Tool.Arrow)
            {
                pen.CustomEndCap = new AdjustableArrowCap(_strokeWidth * 2.5f, _strokeWidth * 2.5f);
                g.DrawLine(pen, start, end);
            }
            else if (tool == Tool.Rectangle)
            {
                pen.EndCap = LineCap.Round;
                int x = Math.Min(start.X, end.X);
                int y = Math.Min(start.Y, end.Y);
                int w = Math.Abs(end.X - start.X);
                int h = Math.Abs(end.Y - start.Y);
                g.DrawRectangle(pen, x, y, w, h);
            }
        }

        // ─── Undo ───
        private void SaveUndoState()
        {
            _undoStack.Push(new Bitmap(_drawBitmap));
            if (_undoStack.Count > 20) // 最大20ステップ
            {
                var tmp = _undoStack.ToArray();
                _undoStack.Clear();
                for (int i = tmp.Length - 1; i >= 1; i--) _undoStack.Push(tmp[i]);
            }
        }

        private void btnUndo_Click(object? sender, EventArgs e)
        {
            if (_undoStack.TryPop(out var prev))
            {
                _g.Dispose();
                var old = _drawBitmap;
                _drawBitmap = prev;
                old.Dispose();
                _g = Graphics.FromImage(_drawBitmap);
                _g.SmoothingMode = SmoothingMode.AntiAlias;
                pictureBox.Image = _drawBitmap;
                pictureBox.Invalidate();
            }
        }

        private void btnClear_Click(object? sender, EventArgs e)
        {
            if (MessageBox.Show("すべての注釈をクリアしますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                SaveUndoState();
                _g.DrawImage(_baseBitmap, 0, 0);
                pictureBox.Invalidate();
            }
        }

        // ─── ツール選択 ───
        private void SetTool(Tool t)
        {
            _currentTool = t;
            btnPen.Checked = t == Tool.Pen;
            btnArrow.Checked = t == Tool.Arrow;
            btnRect.Checked = t == Tool.Rectangle;
            btnText.Checked = t == Tool.Text;
        }

        private void btnPen_Click(object? sender, EventArgs e) => SetTool(Tool.Pen);
        private void btnArrow_Click(object? sender, EventArgs e) => SetTool(Tool.Arrow);
        private void btnRect_Click(object? sender, EventArgs e) => SetTool(Tool.Rectangle);
        private void btnText_Click(object? sender, EventArgs e) => SetTool(Tool.Text);

        private void btnColor_Click(object? sender, EventArgs e)
        {
            using var dlg = new ColorDialog { Color = _currentColor, FullOpen = true };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _currentColor = dlg.Color;
                btnColor.BackColor = _currentColor;
            }
        }

        private void trackWidth_Scroll(object? sender, EventArgs e)
        {
            _strokeWidth = trackWidth.Value;
            lblWidth.Text = $"太さ: {_strokeWidth}";
        }

        // ─── 座標変換（PictureBox Zoom → 実画像座標）───
        private Point ScaleToImage(Point p)
        {
            float scaleX = (float)_drawBitmap.Width / pictureBox.Width;
            float scaleY = (float)_drawBitmap.Height / pictureBox.Height;
            return new Point((int)(p.X * scaleX), (int)(p.Y * scaleY));
        }

        // ─── OK / Cancel ───
        private void btnOk_Click(object? sender, EventArgs e)
        {
            ResultBitmap = new Bitmap(_drawBitmap);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _g?.Dispose();
            base.OnFormClosed(e);
        }

        // ─── InitializeComponent ───
        private void InitializeComponent()
        {
            toolStrip = new ToolStrip();
            btnPen = new ToolStripButton();
            btnArrow = new ToolStripButton();
            btnRect = new ToolStripButton();
            btnText = new ToolStripButton();
            btnColor = new ToolStripButton();
            trackWidth = new TrackBar();
            lblWidth = new Label();
            btnUndo = new ToolStripButton();
            btnClear = new ToolStripButton();
            pictureBox = new PictureBox();
            statusStrip = new StatusStrip();
            var btnOkBottom = new Button { Text = "✔ 適用", DialogResult = DialogResult.OK, Width = 90, Height = 30 };
            var btnCancelBottom = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, Width = 90, Height = 30 };
            btnOkBottom.Click += btnOk_Click;
            btnCancelBottom.Click += btnCancel_Click;

            // ToolStrip
            toolStrip.Items.AddRange(new ToolStripItem[] {
                new ToolStripLabel("ツール:"),
                btnPen, btnArrow, btnRect, btnText,
                new ToolStripSeparator(),
                btnColor,
                new ToolStripSeparator(),
                btnUndo, btnClear
            });

            btnPen.Text = "✏ ペン"; btnPen.CheckOnClick = true; btnPen.Checked = true;
            btnPen.Click += btnPen_Click;
            btnArrow.Text = "➡ 矢印"; btnArrow.CheckOnClick = true;
            btnArrow.Click += btnArrow_Click;
            btnRect.Text = "⬜ 矩形"; btnRect.CheckOnClick = true;
            btnRect.Click += btnRect_Click;
            btnText.Text = "T テキスト"; btnText.CheckOnClick = true;
            btnText.Click += btnText_Click;
            btnColor.Text = "色"; btnColor.BackColor = Color.Red; btnColor.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnColor.Click += btnColor_Click;
            btnUndo.Text = "↩ Undo"; btnUndo.Click += btnUndo_Click;
            btnClear.Text = "🗑 クリア"; btnClear.Click += btnClear_Click;

            // TrackBar（Panelに入れてToolStripに追加）
            trackWidth.Minimum = 1; trackWidth.Maximum = 20; trackWidth.Value = 3;
            trackWidth.Width = 80; trackWidth.Height = 25; trackWidth.TickFrequency = 5;
            trackWidth.Scroll += trackWidth_Scroll;
            var trackHost = new ToolStripControlHost(trackWidth);
            lblWidth = new Label { Text = "太さ: 3", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft };
            var lblHost = new ToolStripControlHost(lblWidth);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(lblHost);
            toolStrip.Items.Add(trackHost);

            // PictureBox
            pictureBox.Location = new Point(10, toolStrip.Height + 5);
            pictureBox.Cursor = Cursors.Cross;
            pictureBox.MouseDown += pictureBox_MouseDown;
            pictureBox.MouseMove += pictureBox_MouseMove;
            pictureBox.MouseUp += pictureBox_MouseUp;

            // Bottom buttons
            var bottomPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                Height = 40,
                Padding = new Padding(4)
            };
            bottomPanel.Controls.Add(btnOkBottom);
            bottomPanel.Controls.Add(btnCancelBottom);

            Controls.Add(pictureBox);
            Controls.Add(toolStrip);
            Controls.Add(bottomPanel);
            Controls.Add(statusStrip);

            Text = "写真注釈";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(400, 300);
        }

        // ─── Controls ───
        private ToolStrip toolStrip = null!;
        private ToolStripButton btnPen = null!, btnArrow = null!, btnRect = null!, btnText = null!;
        private ToolStripButton btnColor = null!, btnUndo = null!, btnClear = null!;
        private TrackBar trackWidth = null!;
        private Label lblWidth = null!;
        private PictureBox pictureBox = null!;
        private StatusStrip statusStrip = null!;
    }
}
