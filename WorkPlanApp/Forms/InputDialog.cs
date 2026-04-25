using System.Drawing;
using System.Windows.Forms;

namespace WorkPlanApp.Forms
{
    // テンプレート名などを入力させるシンプルなダイアログ
    public class InputDialog : Form
    {
        private TextBox txtInput = null!;
        public string InputValue => txtInput.Text;

        public InputDialog(string title, string prompt, string defaultValue = "")
        {
            Text = title;
            Size = new Size(380, 150);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var lbl = new Label { Text = prompt, Left = 12, Top = 12, AutoSize = true };
            txtInput = new TextBox { Text = defaultValue, Left = 12, Top = 34, Width = 340, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            txtInput.SelectAll();

            var btnOk = new Button { Text = "OK", Left = 188, Top = 70, Width = 80, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "キャンセル", Left = 276, Top = 70, Width = 80, DialogResult = DialogResult.Cancel };

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[] { lbl, txtInput, btnOk, btnCancel });
        }
    }
}
