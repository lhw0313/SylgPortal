using System;
using System.Threading;
using System.Windows.Forms;

namespace SylgPortal;

internal static class Program
{
	[STAThread]
	private static void Main()
	{
		bool startMinimized = false;
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		for (int i = 1; i < commandLineArgs.Length; i++)
		{
			if (string.Equals(commandLineArgs[i], "--autostart", StringComparison.OrdinalIgnoreCase) || string.Equals(commandLineArgs[i], "--minimized", StringComparison.OrdinalIgnoreCase))
			{
				startMinimized = true;
			}
		}
		bool createdNew;
		using (Mutex mutex = new Mutex(initiallyOwned: true, "SylgPortal_SingleInstance", out createdNew))
		{
			if (!createdNew)
			{
				if (!startMinimized)
				{
					MessageBox.Show("程序已在运行，请在系统托盘双击图标打开主界面。", "沈阳理工校园网助手", MessageBoxButtons.OK, MessageBoxIcon.Information);
				}
				return;
			}
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(defaultValue: false);
			Application.Run(new MainForm(startMinimized));
		}
	}
}
