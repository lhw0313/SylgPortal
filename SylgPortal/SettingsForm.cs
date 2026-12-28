using System;
using System.Drawing;
using System.Windows.Forms;

namespace SylgPortal;

public class SettingsForm : Form
{
	private TextBox tbUser;

	private TextBox tbPass;

	private CheckBox cbShowPass;

	private CheckBox cbAutoStart;

	private CheckBox cbAutoAuth;

	private Button btnSave;

	private Button btnCancel;

	public string NewUser => tbUser.Text.Trim();

	public string NewPass => tbPass.Text;

	public bool NewAutoStart => cbAutoStart.Checked;

	public bool NewAutoAuth => cbAutoAuth.Checked;

	public SettingsForm()
	{
		Text = "账号与启动设置";
		base.ClientSize = new Size(440, 388);
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterParent;
		base.ShowInTaskbar = false;
		base.Font = new Font("Microsoft YaHei UI", 9.5f);
		base.BackColor = Color.FromArgb(248, 250, 252);
		GroupBox groupBox = new GroupBox();
		groupBox.Text = "账号信息";
		groupBox.Location = new Point(16, 14);
		groupBox.Size = new Size(408, 150);
		groupBox.ForeColor = Color.FromArgb(31, 41, 55);
		Label label = new Label();
		label.Text = "校园网账号";
		label.Location = new Point(24, 34);
		label.AutoSize = true;
		tbUser = new TextBox();
		tbUser.Location = new Point(125, 30);
		tbUser.Size = new Size(258, 26);
		tbUser.BorderStyle = BorderStyle.FixedSingle;
		Label label2 = new Label();
		label2.Text = "密码";
		label2.Location = new Point(24, 74);
		label2.AutoSize = true;
		tbPass = new TextBox();
		tbPass.Location = new Point(125, 70);
		tbPass.Size = new Size(258, 26);
		tbPass.BorderStyle = BorderStyle.FixedSingle;
		tbPass.PasswordChar = '●';
		cbShowPass = new CheckBox();
		cbShowPass.Text = "显示密码";
		cbShowPass.Location = new Point(125, 106);
		cbShowPass.AutoSize = true;
		cbShowPass.ForeColor = Color.FromArgb(107, 114, 128);
		cbShowPass.CheckedChanged += delegate
		{
			tbPass.PasswordChar = (cbShowPass.Checked ? '\0' : '●');
		};
		groupBox.Controls.Add(label);
		groupBox.Controls.Add(tbUser);
		groupBox.Controls.Add(label2);
		groupBox.Controls.Add(tbPass);
		groupBox.Controls.Add(cbShowPass);
		GroupBox groupBox2 = new GroupBox();
		groupBox2.Text = "自动化";
		groupBox2.Location = new Point(16, 174);
		groupBox2.Size = new Size(408, 100);
		groupBox2.ForeColor = Color.FromArgb(31, 41, 55);
		cbAutoStart = new CheckBox();
		cbAutoStart.Text = "开机自启（登录 Windows 后后台运行）";
		cbAutoStart.Location = new Point(24, 28);
		cbAutoStart.AutoSize = true;
		cbAutoAuth = new CheckBox();
		cbAutoAuth.Text = "自动无感认证（检测到校园网自动上线）";
		cbAutoAuth.Location = new Point(24, 58);
		cbAutoAuth.AutoSize = true;
		groupBox2.Controls.Add(cbAutoStart);
		groupBox2.Controls.Add(cbAutoAuth);
		Label label3 = new Label();
		label3.Text = "配置文件: " + ConfigStore.EnvFilePath + Environment.NewLine + "提示: .env 为明文存储，请勿分享给他人。";
		label3.Location = new Point(20, 284);
		label3.Size = new Size(404, 40);
		label3.ForeColor = Color.FromArgb(107, 114, 128);
		label3.Font = new Font("Microsoft YaHei UI", 8f);
		btnSave = new Button();
		btnSave.Text = "保存";
		btnSave.Location = new Point(220, 340);
		btnSave.Size = new Size(95, 32);
		btnSave.FlatStyle = FlatStyle.Flat;
		btnSave.FlatAppearance.BorderSize = 0;
		btnSave.BackColor = Color.FromArgb(37, 99, 235);
		btnSave.ForeColor = Color.White;
		btnSave.Cursor = Cursors.Hand;
		btnSave.Click += delegate
		{
			if (tbUser.Text.Trim().Length == 0 || tbPass.Text.Length == 0)
			{
				MessageBox.Show(this, "请填写校园网账号和密码。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			base.DialogResult = DialogResult.OK;
			Close();
		};
		btnCancel = new Button();
		btnCancel.Text = "取消";
		btnCancel.Location = new Point(325, 340);
		btnCancel.Size = new Size(95, 32);
		btnCancel.FlatStyle = FlatStyle.Flat;
		btnCancel.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
		btnCancel.BackColor = Color.White;
		btnCancel.ForeColor = Color.FromArgb(31, 41, 55);
		btnCancel.Cursor = Cursors.Hand;
		btnCancel.DialogResult = DialogResult.Cancel;
		tbUser.Text = ConfigStore.User ?? "";
		tbPass.Text = ConfigStore.Pass ?? "";
		cbAutoStart.Checked = ConfigStore.AutoStart;
		cbAutoAuth.Checked = ConfigStore.AutoAuth;
		base.Controls.Add(groupBox);
		base.Controls.Add(groupBox2);
		base.Controls.Add(label3);
		base.Controls.Add(btnSave);
		base.Controls.Add(btnCancel);
		base.AcceptButton = btnSave;
		base.CancelButton = btnCancel;
	}
}
