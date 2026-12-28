using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SylgPortal;

public class MainForm : Form
{
	private ListView lv;

	private TextBox logBox;

	private Button btnQuery;

	private Button btnOnline;

	private Button btnOffline;

	private Button btnSettings;

	private ContextMenuStrip deviceMenu;

	private NotifyIcon trayIcon;

	private System.Windows.Forms.Timer autoTimer;

	private Label lblConn;

	private Label lblOnline;

	private Label lblAccount;

	private Label lblMode;

	private readonly object opLock = new object();

	private bool busy;

	private bool autoChecking;

	private bool exitRequested;

	private bool autoFailureActive;

	private bool startMinimized;

	private bool? onlineState;

	private string lastCampusIp;

	private DateTime lastAutoProbeUtc = DateTime.MinValue;

	private DateTime lastAutoAttemptUtc = DateTime.MinValue;

	private DateTime autoSuppressUntilUtc = DateTime.MinValue;

	public MainForm(bool startMinimized)
	{
		this.startMinimized = startMinimized;
		Text = "沈阳理工校园网助手";
		base.ClientSize = new Size(780, 600);
		MinimumSize = new Size(740, 540);
		Font = new Font("Microsoft YaHei UI", 9f);
		base.StartPosition = FormStartPosition.CenterScreen;
		base.BackColor = Color.FromArgb(248, 250, 252);
		if (startMinimized)
		{
			base.ShowInTaskbar = false;
		}
		TableLayoutPanel root = new TableLayoutPanel();
		root.Dock = DockStyle.Fill;
		root.ColumnCount = 1;
		root.RowCount = 5;
		root.BackColor = Color.FromArgb(248, 250, 252);
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68f));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));
		root.Controls.Add(BuildHeader(), 0, 0);
		root.Controls.Add(BuildInfoBar(), 0, 1);
		root.Controls.Add(BuildListPanel(), 0, 2);
		root.Controls.Add(BuildLogPanel(), 0, 3);
		root.Controls.Add(BuildToolbar(), 0, 4);
		base.Controls.Add(root);
		SetupTrayIcon();
		ConfigStore.Load();
		UpdateModeLabels();
		UpdateCampusStatusUi();
		autoTimer = new System.Windows.Forms.Timer();
		autoTimer.Interval = 5000;
		autoTimer.Tick += delegate
		{
			UpdateCampusStatusUi();
			AutoCheckTick();
		};
		UpdateAutoTimer();
		NetworkChange.NetworkAddressChanged += OnNetworkChanged;
		if (ConfigStore.MigratedFromLegacy)
		{
			Log("已从旧版 config.bin 迁移配置到 .env");
		}
		Log("就绪 | 账号: " + ((ConfigStore.User != null) ? ConfigStore.User : "未配置 (点击设置填写)") + " | 自动无感认证: " + (ConfigStore.AutoAuth ? "开" : "关"));
	}

	private Panel BuildHeader()
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.BackColor = Color.FromArgb(31, 41, 55);
		Label label = new Label();
		label.Text = "沈阳理工校园网助手";
		label.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
		label.ForeColor = Color.White;
		label.AutoSize = true;
		label.Location = new Point(20, 10);
		Label label2 = new Label();
		label2.Text = "校园网 Portal 自动认证工具";
		label2.Font = new Font("Microsoft YaHei UI", 8.5f);
		label2.ForeColor = Color.FromArgb(156, 163, 175);
		label2.AutoSize = true;
		label2.Location = new Point(22, 42);
		lblOnline = new Label();
		lblOnline.Text = "● 状态未知";
		lblOnline.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
		lblOnline.ForeColor = Color.FromArgb(209, 213, 219);
		lblOnline.TextAlign = ContentAlignment.MiddleRight;
		lblOnline.Location = new Point(0, 8);
		lblOnline.Size = new Size(260, 26);
		lblConn = new Label();
		lblConn.Text = "○ 未连接校园网";
		lblConn.Font = new Font("Microsoft YaHei UI", 8.5f);
		lblConn.ForeColor = Color.FromArgb(156, 163, 175);
		lblConn.TextAlign = ContentAlignment.MiddleRight;
		lblConn.Location = new Point(0, 38);
		lblConn.Size = new Size(260, 22);
		Panel panel2 = new Panel();
		panel2.Dock = DockStyle.Right;
		panel2.Width = 280;
		panel2.BackColor = Color.Transparent;
		panel2.Controls.Add(lblConn);
		panel2.Controls.Add(lblOnline);
		panel.Controls.Add(panel2);
		panel.Controls.Add(label);
		panel.Controls.Add(label2);
		return panel;
	}

	private Panel BuildInfoBar()
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.BackColor = Color.FromArgb(243, 244, 246);
		lblAccount = new Label();
		lblAccount.AutoSize = true;
		lblAccount.ForeColor = Color.FromArgb(55, 65, 81);
		lblAccount.Location = new Point(20, 11);
		lblMode = new Label();
		lblMode.AutoSize = true;
		lblMode.ForeColor = Color.FromArgb(107, 114, 128);
		lblMode.Location = new Point(330, 11);
		panel.Controls.Add(lblAccount);
		panel.Controls.Add(lblMode);
		return panel;
	}

	private Panel BuildListPanel()
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.BackColor = Color.FromArgb(248, 250, 252);
		panel.Padding = new Padding(16, 10, 16, 4);
		Label label = new Label();
		label.Text = "在线设备";
		label.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
		label.ForeColor = Color.FromArgb(31, 41, 55);
		label.Dock = DockStyle.Top;
		label.Height = 26;
		lv = new ListView();
		lv.View = View.Details;
		lv.FullRowSelect = true;
		lv.GridLines = false;
		lv.HideSelection = false;
		lv.MultiSelect = false;
		lv.BorderStyle = BorderStyle.FixedSingle;
		lv.BackColor = Color.White;
		lv.Dock = DockStyle.Fill;
		lv.Columns.Add("IP 地址", 150);
		lv.Columns.Add("账号", 230);
		lv.Columns.Add("上线时间", 190);
		lv.Columns.Add("会话 ID", 150);
		deviceMenu = new ContextMenuStrip();
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("下线此设备");
		toolStripMenuItem.Click += delegate
		{
			OfflineSelected();
		};
		deviceMenu.Items.Add(toolStripMenuItem);
		lv.ContextMenuStrip = deviceMenu;
		lv.MouseDown += LvMouseDown;
		panel.Controls.Add(lv);
		panel.Controls.Add(label);
		return panel;
	}

	private Panel BuildLogPanel()
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.BackColor = Color.FromArgb(248, 250, 252);
		panel.Padding = new Padding(16, 4, 16, 8);
		Label label = new Label();
		label.Text = "运行日志";
		label.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
		label.ForeColor = Color.FromArgb(31, 41, 55);
		label.Dock = DockStyle.Top;
		label.Height = 26;
		logBox = new TextBox();
		logBox.Multiline = true;
		logBox.ReadOnly = true;
		logBox.ScrollBars = ScrollBars.Vertical;
		logBox.Dock = DockStyle.Fill;
		logBox.BackColor = Color.FromArgb(17, 24, 39);
		logBox.ForeColor = Color.FromArgb(134, 239, 172);
		logBox.BorderStyle = BorderStyle.FixedSingle;
		logBox.Font = new Font("Consolas", 9f);
		panel.Controls.Add(logBox);
		panel.Controls.Add(label);
		return panel;
	}

	private Panel BuildToolbar()
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.BackColor = Color.White;
		panel.Padding = new Padding(16, 12, 16, 12);
		btnSettings = CreateButton("⚙ 设置", 16, 0, 96, Color.FromArgb(229, 231, 235), Color.FromArgb(31, 41, 55));
		btnQuery = CreateButton("查询在线设备", 122, 0, 150, Color.FromArgb(37, 99, 235), Color.White);
		btnOnline = CreateButton("一键上线", 282, 0, 130, Color.FromArgb(22, 163, 74), Color.White);
		btnOffline = CreateButton("一键下线", 422, 0, 130, Color.FromArgb(220, 38, 38), Color.White);
		btnSettings.Click += delegate
		{
			OpenSettings();
		};
		btnQuery.Click += delegate
		{
			QuerySessions();
		};
		btnOnline.Click += delegate
		{
			GoOnline();
		};
		btnOffline.Click += delegate
		{
			GoOffline();
		};
		panel.Controls.Add(btnSettings);
		panel.Controls.Add(btnQuery);
		panel.Controls.Add(btnOnline);
		panel.Controls.Add(btnOffline);
		return panel;
	}

	private Button CreateButton(string text, int x, int y, int width, Color backColor, Color foreColor)
	{
		Button button = new Button();
		button.Text = text;
		button.Location = new Point(x, y);
		button.Size = new Size(width, 36);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 0;
		button.BackColor = backColor;
		button.ForeColor = foreColor;
		button.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
		button.Cursor = Cursors.Hand;
		return button;
	}

	private void SetupTrayIcon()
	{
		trayIcon = new NotifyIcon();
		trayIcon.Icon = SystemIcons.Application;
		trayIcon.Text = "沈阳理工校园网助手";
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("显示主界面");
		toolStripMenuItem.Click += delegate
		{
			ShowFromTray();
		};
		ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("退出");
		toolStripMenuItem2.Click += delegate
		{
			exitRequested = true;
			trayIcon.Visible = false;
			Close();
		};
		contextMenuStrip.Items.Add(toolStripMenuItem);
		contextMenuStrip.Items.Add(toolStripMenuItem2);
		trayIcon.ContextMenuStrip = contextMenuStrip;
		trayIcon.DoubleClick += delegate
		{
			ShowFromTray();
		};
		trayIcon.Visible = true;
	}

	private void ShowFromTray()
	{
		UiSafe(delegate
		{
			base.ShowInTaskbar = true;
			Show();
			if (base.WindowState == FormWindowState.Minimized)
			{
				base.WindowState = FormWindowState.Normal;
			}
			Activate();
		});
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (startMinimized)
		{
			Hide();
			base.ShowInTaskbar = false;
			trayIcon.ShowBalloonTip(2500, "沈阳理工校园网助手", "已在后台运行" + (ConfigStore.AutoAuth ? "，自动无感认证已开启" : ""), ToolTipIcon.Info);
		}
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if (!exitRequested && e.CloseReason == CloseReason.UserClosing && (ConfigStore.AutoAuth || ConfigStore.AutoStart))
		{
			e.Cancel = true;
			Hide();
			base.ShowInTaskbar = false;
			trayIcon.ShowBalloonTip(2000, "沈阳理工校园网助手", "已最小化到托盘，自动认证仍在后台运行", ToolTipIcon.Info);
			return;
		}
		trayIcon.Visible = false;
		base.OnFormClosing(e);
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
		if (autoTimer != null)
		{
			autoTimer.Stop();
			autoTimer.Dispose();
		}
		if (trayIcon != null)
		{
			trayIcon.Visible = false;
			trayIcon.Dispose();
		}
		base.OnFormClosed(e);
	}

	private void OnNetworkChanged(object sender, EventArgs e)
	{
		UiSafe(delegate
		{
			UpdateCampusStatusUi();
			AutoCheckTick();
		});
	}

	private void UiSafe(Action act)
	{
		if (base.IsDisposed)
		{
			return;
		}
		try
		{
			if (!base.IsHandleCreated)
			{
				act();
			}
			else
			{
				BeginInvoke(act);
			}
		}
		catch
		{
		}
	}

	private void Log(string msg)
	{
		string line = DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine;
		UiSafe(delegate
		{
			logBox.AppendText(line);
			if (logBox.TextLength > 80000)
			{
				logBox.Text = logBox.Text.Substring(logBox.TextLength - 40000);
			}
			logBox.SelectionStart = logBox.TextLength;
			logBox.ScrollToCaret();
		});
	}

	private void UpdateModeLabels()
	{
		lblAccount.Text = "账号: " + (string.IsNullOrEmpty(ConfigStore.User) ? "未配置" : ConfigStore.User);
		lblMode.Text = "开机自启: " + (ConfigStore.AutoStart ? "开" : "关") + "    自动无感认证: " + (ConfigStore.AutoAuth ? "开" : "关");
	}

	private void UpdateCampusStatusUi()
	{
		lastCampusIp = PortalApi.GetLocalCampusIp();
		if (lastCampusIp != null)
		{
			lblConn.Text = "● 校园网: " + lastCampusIp;
			lblConn.ForeColor = Color.FromArgb(134, 239, 172);
		}
		else
		{
			lblConn.Text = "○ 未连接校园网";
			lblConn.ForeColor = Color.FromArgb(156, 163, 175);
		}
		UpdateOnlineLabel();
	}

	private void SetOnlineState(bool? online)
	{
		onlineState = online;
		UpdateOnlineLabel();
	}

	private void UpdateOnlineLabel()
	{
		if (lastCampusIp == null)
		{
			lblOnline.Text = "○ 等待校园网";
			lblOnline.ForeColor = Color.FromArgb(156, 163, 175);
		}
		else if (onlineState == true)
		{
			lblOnline.Text = "● 已在线";
			lblOnline.ForeColor = Color.FromArgb(134, 239, 172);
		}
		else if (onlineState == false)
		{
			lblOnline.Text = "● 未上线";
			lblOnline.ForeColor = Color.FromArgb(252, 165, 165);
		}
		else
		{
			lblOnline.Text = "● 状态未知";
			lblOnline.ForeColor = Color.FromArgb(209, 213, 219);
		}
	}

	private void SetButtons(bool enabled)
	{
		UiSafe(delegate
		{
			btnQuery.Enabled = enabled;
			btnOnline.Enabled = enabled;
			btnOffline.Enabled = enabled;
		});
	}

	private bool TryBeginOp()
	{
		lock (opLock)
		{
			if (busy)
			{
				return false;
			}
			busy = true;
		}
		SetButtons(enabled: false);
		return true;
	}

	private void EndOp()
	{
		lock (opLock)
		{
			busy = false;
		}
		SetButtons(enabled: true);
	}

	private bool IsBusy()
	{
		lock (opLock)
		{
			return busy;
		}
	}

	private void StartOperation(Action work)
	{
		if (!TryBeginOp())
		{
			return;
		}
		Task.Run(delegate
		{
			try
			{
				work();
			}
			catch (Exception ex)
			{
				Log("操作异常: " + ex.Message);
			}
			finally
			{
				EndOp();
			}
		});
	}

	private void UpdateAutoTimer()
	{
		if (autoTimer == null)
		{
			return;
		}
		bool enabled = ConfigStore.AutoAuth && !string.IsNullOrEmpty(ConfigStore.User) && !string.IsNullOrEmpty(ConfigStore.Pass);
		autoTimer.Enabled = enabled;
	}

	private void OpenSettings()
	{
		using SettingsForm settingsForm = new SettingsForm();
		if (settingsForm.ShowDialog(this) == DialogResult.OK && settingsForm.NewUser.Length > 0 && settingsForm.NewPass.Length > 0)
		{
			try
			{
				ConfigStore.Save(settingsForm.NewUser, settingsForm.NewPass, settingsForm.NewAutoStart, settingsForm.NewAutoAuth);
			}
			catch (Exception ex)
			{
				Log("保存配置失败: " + ex.Message);
				MessageBox.Show(this, "保存配置失败:\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			UpdateAutoTimer();
			UpdateModeLabels();
			Log("配置已保存到 .env | 开机自启: " + (settingsForm.NewAutoStart ? "开" : "关") + " | 自动无感认证: " + (settingsForm.NewAutoAuth ? "开" : "关"));
		}
	}

	private void AutoCheckTick()
	{
		if (!ConfigStore.AutoAuth || autoChecking || IsBusy())
		{
			return;
		}
		if (string.IsNullOrEmpty(ConfigStore.User) || string.IsNullOrEmpty(ConfigStore.Pass))
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		if ((utcNow - lastAutoProbeUtc).TotalSeconds < 9.0)
		{
			return;
		}
		lastAutoProbeUtc = utcNow;
		autoChecking = true;
		Task.Run(delegate
		{
			try
			{
				if (IsBusy())
				{
					return;
				}
				string localCampusIp = PortalApi.GetLocalCampusIp();
				if (localCampusIp == null)
				{
					autoFailureActive = false;
					UiSafe(delegate
					{
						SetOnlineState(null);
					});
					return;
				}
				List<SessionInfo> sessions;
				try
				{
					sessions = PortalApi.GetSessions(ConfigStore.User);
				}
				catch
				{
					return;
				}
				foreach (SessionInfo item in sessions)
				{
					if (item.IpAddress == localCampusIp)
					{
						autoFailureActive = false;
						UiSafe(delegate
						{
							UpdateSessionList(sessions);
							SetOnlineState(true);
						});
						return;
					}
				}
				UiSafe(delegate
				{
					UpdateSessionList(sessions);
					SetOnlineState(false);
				});
				DateTime utcNow2 = DateTime.UtcNow;
				if (utcNow2 < autoSuppressUntilUtc)
				{
					return;
				}
				if ((utcNow2 - lastAutoAttemptUtc).TotalSeconds < 20.0)
				{
					return;
				}
				if (autoFailureActive && (utcNow2 - lastAutoAttemptUtc).TotalSeconds < 120.0)
				{
					return;
				}
				if (!TryBeginOp())
				{
					return;
				}
				lastAutoAttemptUtc = DateTime.UtcNow;
				try
				{
					Log("检测到校园网连接，自动认证上线中 (IP=" + localCampusIp + ")...");
					ApiResult apiResult = PortalApi.AccountAuth(ConfigStore.User, ConfigStore.Pass);
					if (apiResult.Code != 0)
					{
						autoFailureActive = true;
						Log("自动上线失败: 账号校验 " + apiResult.Msg);
						return;
					}
					ApiResult apiResult2 = PortalAuthWithRetry(localCampusIp);
					if (apiResult2 == null)
					{
						autoFailureActive = true;
						return;
					}
					if (apiResult2.Code == 200)
					{
						autoFailureActive = false;
						Log("自动上线成功 (IP=" + localCampusIp + ")");
						UiSafe(delegate
						{
							SetOnlineState(true);
						});
						RefreshSessionsInWorker(logCount: false);
					}
					else
					{
						autoFailureActive = true;
						Log("自动上线失败: code=" + apiResult2.Code + " msg=" + apiResult2.Msg);
					}
				}
				finally
				{
					EndOp();
				}
			}
			catch (Exception ex)
			{
				autoFailureActive = true;
				Log("自动上线异常: " + ex.Message);
			}
			finally
			{
				autoChecking = false;
			}
		});
	}

	private ApiResult PortalAuthWithRetry(string userIp)
	{
		ApiResult apiResult = null;
		DateTime now = DateTime.Now;
		while (true)
		{
			apiResult = PortalApi.PortalAuth(ConfigStore.User, ConfigStore.Pass, userIp);
			if (apiResult.Code == 200 || apiResult.Code != 303)
			{
				break;
			}
			double totalSeconds = (DateTime.Now - now).TotalSeconds;
			if (totalSeconds > 120.0)
			{
				Log("等待会话释放超时（120 秒），仍未上线，可稍后重试");
				return null;
			}
			Log("会话尚未释放（code=303），3 秒后重试... [已等待 " + totalSeconds.ToString("0") + " 秒]");
			Thread.Sleep(3000);
		}
		return apiResult;
	}

	private void UpdateSessionList(List<SessionInfo> list)
	{
		lv.Items.Clear();
		foreach (SessionInfo item in list)
		{
			string sessionId = item.SessionId ?? "";
			ListViewItem value = new ListViewItem(item.IpAddress ?? "")
			{
				SubItems = 
				{
					item.Login ?? "",
					DateTimeOffset.FromUnixTimeSeconds(item.StartT).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
					(sessionId.Length > 14) ? sessionId.Substring(0, 14) : sessionId
				}
			};
			lv.Items.Add(value);
		}
	}

	private void RefreshSessionsInWorker(bool logCount)
	{
		if (ConfigStore.User == null)
		{
			return;
		}
		try
		{
			List<SessionInfo> list = PortalApi.GetSessions(ConfigStore.User);
			bool? online = onlineState;
			string localCampusIp = PortalApi.GetLocalCampusIp();
			bool flag = false;
			if (localCampusIp != null)
			{
				foreach (SessionInfo item in list)
				{
					if (item.IpAddress == localCampusIp)
					{
						flag = true;
						break;
					}
				}
				online = flag;
			}
			else
			{
				online = null;
			}
			UiSafe(delegate
			{
				UpdateSessionList(list);
				SetOnlineState(online);
			});
			if (logCount)
			{
				Log((list.Count > 0) ? ("找到 " + list.Count + " 台在线设备") : "暂无在线设备");
			}
		}
		catch (Exception ex)
		{
			Log("刷新会话失败: " + ex.Message);
		}
	}

	private void QuerySessions()
	{
		if (ConfigStore.User == null)
		{
			Log("未配置账号, 请先填写设置");
			OpenSettings();
			return;
		}
		StartOperation(delegate
		{
			try
			{
				Log("查询会话中...");
				List<SessionInfo> list = PortalApi.GetSessions(ConfigStore.User);
				string localCampusIp = PortalApi.GetLocalCampusIp();
				bool? online = null;
				if (localCampusIp != null)
				{
					bool flag = false;
					foreach (SessionInfo item in list)
					{
						if (item.IpAddress == localCampusIp)
						{
							flag = true;
							break;
						}
					}
					online = flag;
				}
				UiSafe(delegate
				{
					UpdateSessionList(list);
					SetOnlineState(online);
				});
				Log((list.Count > 0) ? ("找到 " + list.Count + " 台在线设备") : "暂无在线设备");
			}
			catch (Exception ex)
			{
				Log("查询失败: " + ex.Message);
			}
		});
	}

	private void GoOnline()
	{
		if (ConfigStore.User == null)
		{
			Log("未配置账号, 请先填写设置");
			OpenSettings();
			return;
		}
		StartOperation(delegate
		{
			try
			{
				autoSuppressUntilUtc = DateTime.MinValue;
				autoFailureActive = false;
				if (HasActiveSession())
				{
					Log("当前设备已有活跃会话，已在线上");
					UiSafe(delegate
					{
						SetOnlineState(true);
						RefreshSessionsAfterOnline();
					});
					return;
				}
				Log("账号校验中...");
				ApiResult apiResult = PortalApi.AccountAuth(ConfigStore.User, ConfigStore.Pass);
				if (apiResult.Code != 0)
				{
					Log("校验失败: " + apiResult.Msg);
					return;
				}
				string localCampusIp = PortalApi.GetLocalCampusIp();
				if (localCampusIp == null)
				{
					Log("未找到校园网 IP (172.20.*), 请确认已连接校园网 WiFi");
					return;
				}
				Log("Portal 上线 (IP=" + localCampusIp + ")...");
				ApiResult apiResult2 = PortalAuthWithRetry(localCampusIp);
				if (apiResult2 == null)
				{
					return;
				}
				if (apiResult2.Code == 200)
				{
					Log("上线成功");
					UiSafe(delegate
					{
						SetOnlineState(true);
					});
					RefreshSessionsInWorker(logCount: true);
				}
				else
				{
					UiSafe(delegate
					{
						SetOnlineState(false);
					});
					Log("上线失败: code=" + apiResult2.Code + " msg=" + apiResult2.Msg);
				}
			}
			catch (Exception ex)
			{
				Log("上线异常: " + ex.Message);
			}
		});
	}

	private bool HasActiveSession()
	{
		if (ConfigStore.User == null)
		{
			return false;
		}
		string localCampusIp = PortalApi.GetLocalCampusIp();
		if (localCampusIp == null)
		{
			return false;
		}
		try
		{
			List<SessionInfo> sessions = PortalApi.GetSessions(ConfigStore.User);
			foreach (SessionInfo item in sessions)
			{
				if (item.IpAddress == localCampusIp)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private void RefreshSessionsAfterOnline()
	{
		RefreshSessionsAsync();
	}

	private void RefreshSessionsAsync()
	{
		Task.Run(delegate
		{
			RefreshSessionsInWorker(logCount: true);
		});
	}

	private void OfflineSelected()
	{
		if (lv.SelectedItems.Count == 0)
		{
			Log("请先选中一个设备");
			return;
		}
		ListViewItem listViewItem = lv.SelectedItems[0];
		string ip = ((listViewItem.SubItems.Count > 0) ? listViewItem.SubItems[0].Text : listViewItem.Text);
		if (string.IsNullOrEmpty(ip) || ip == "IP")
		{
			Log("未获取到设备 IP");
			return;
		}
		string user = ConfigStore.User;
		StartOperation(delegate
		{
			try
			{
				Log("下线 " + ip + " ...");
				ApiResult apiResult = PortalApi.Offline(ip);
				if (apiResult.Code == 200)
				{
					Log("已下线 " + ip);
					autoSuppressUntilUtc = DateTime.UtcNow.AddMinutes(3.0);
					string localCampusIp = PortalApi.GetLocalCampusIp();
					if (localCampusIp != null && localCampusIp == ip)
					{
						UiSafe(delegate
						{
							SetOnlineState(false);
						});
					}
				}
				else
				{
					Log("下线失败 " + ip + " code=" + apiResult.Code + " msg=" + apiResult.Msg);
				}
				Thread.Sleep(600);
				if (user != null)
				{
					RefreshSessionsInWorker(logCount: true);
				}
			}
			catch (Exception ex)
			{
				Log("下线异常: " + ex.Message);
			}
		});
	}

	private void LvMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			ListViewItem itemAt = lv.GetItemAt(e.X, e.Y);
			if (itemAt != null)
			{
				itemAt.Selected = true;
			}
		}
	}

	private void GoOffline()
	{
		StartOperation(delegate
		{
			try
			{
				if (ConfigStore.User == null)
				{
					string localCampusIp = PortalApi.GetLocalCampusIp();
					if (localCampusIp == null)
					{
						Log("未找到校园网 IP");
					}
					else
					{
						ApiResult apiResult = PortalApi.Offline(localCampusIp);
						if (apiResult.Code == 200)
						{
							autoSuppressUntilUtc = DateTime.UtcNow.AddMinutes(3.0);
							UiSafe(delegate
							{
								SetOnlineState(false);
							});
						}
						Log((apiResult.Code == 200) ? ("本机已下线 (" + localCampusIp + ")") : ("下线结果: code=" + apiResult.Code + " msg=" + apiResult.Msg));
					}
				}
				else
				{
					List<SessionInfo> sessions = PortalApi.GetSessions(ConfigStore.User);
					if (sessions.Count == 0)
					{
						Log("暂无在线设备可下线");
					}
					else
					{
						foreach (SessionInfo item in sessions)
						{
							ApiResult apiResult = PortalApi.Offline(item.IpAddress);
							if (apiResult.Code == 200)
							{
								autoSuppressUntilUtc = DateTime.UtcNow.AddMinutes(3.0);
							}
							Log((apiResult.Code == 200) ? ("已下线 " + item.IpAddress) : ("下线失败 " + item.IpAddress + " code=" + apiResult.Code));
						}
						UiSafe(delegate
						{
							lv.Items.Clear();
							SetOnlineState(false);
						});
					}
				}
				if (ConfigStore.AutoAuth)
				{
					Log("自动无感认证已暂停 3 分钟（手动上线可立即恢复）");
				}
			}
			catch (Exception ex)
			{
				Log("下线异常: " + ex.Message);
			}
		});
	}
}
