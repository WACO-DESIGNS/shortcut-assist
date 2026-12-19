using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace FusionAssist;

public static class Activation
{
	public static readonly uint Message = RegisterWindowMessage("FusionAssist.ShowSettings.28581d97");

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindow(string cls, string title);

	[DllImport("user32.dll")]
	private static extern bool ShowWindowAsync(IntPtr window, int command);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr window);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr window);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern uint RegisterWindowMessage(string name);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr window, uint message, IntPtr wp, IntPtr lp);

	[DllImport("kernel32.dll")]
	private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path, ref int size);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr handle);

	public static bool RestoreExisting(string root, bool includeLegacy = true)
	{
		string[] array = ((!includeLegacy) ? new string[46]
		{
			"Shortcut Assist  /  v1.6", "Shortcut Assist  /  v1.5", "Shortcut Assist  /  v1.1.16", "Shortcut Assist  /  v1.1.15", "Shortcut Assist  /  v1.1.14", "Shortcut Assist  /  v1.1.13", "Shortcut Assist  /  v1.1.12", "Shortcut Assist  /  v1.1.11", "Shortcut Assist  /  v1.1.10", "Shortcut Assist  /  v1.1.9",
			"Shortcut Assist  /  v1.1.8", "Shortcut Assist  /  v1.1.7", "Shortcut Assist  /  v1.1.6", "Shortcut Assist  /  v1.1.5", "Shortcut Assist  /  v1.1.4", "Shortcut Assist  /  v1.1.3", "Shortcut Assist  /  v1.1.2", "Shortcut Assist  /  v1.1.1", "Shortcut Assist  /  v1.1", "Shortcut Assist  /  v1.0",
			"Shortcut Assist  /  v0.8.16", "Shortcut Assist  /  v0.8.15", "Shortcut Assist  /  v0.8.14", "Shortcut Assist  /  v0.8.13", "Shortcut Assist  /  v0.8.12", "Shortcut Assist  /  v0.8.11", "Shortcut Assist  /  v0.8.10", "Shortcut Assist  /  v0.8.9", "Shortcut Assist  /  v0.8.8", "Shortcut Assist  /  v0.8.7",
			"Shortcut Assist  /  v0.8.6", "Shortcut Assist  /  v0.8.5", "Shortcut Assist  /  v0.8.4", "Shortcut Assist  /  v0.8.3", "Shortcut Assist  /  v0.8.2", "Shortcut Assist  /  v0.8.1", "Shortcut Assist  /  v0.8", "Shortcut Assist  /  v0.7", "Shortcut Assist  /  v0.6.1", "Shortcut Assist  /  v0.6",
			"Fusion Assist  /  v0.5", "Fusion Assist  /  v0.4", "Fusion Assist  /  v0.3 - Shortcuts", "Fusion Assist  /  v0.2.2 - Shortcuts", "Fusion Assist  /  v0.2.1 - Shortcuts", "Fusion Assist  /  v0.2 - Shortcuts"
		} : new string[49]
		{
			"Shortcut Assist  /  v1.6", "Shortcut Assist  /  v1.5", "Shortcut Assist  /  v1.1.16", "Shortcut Assist  /  v1.1.15", "Shortcut Assist  /  v1.1.14", "Shortcut Assist  /  v1.1.13", "Shortcut Assist  /  v1.1.12", "Shortcut Assist  /  v1.1.11", "Shortcut Assist  /  v1.1.10", "Shortcut Assist  /  v1.1.9",
			"Shortcut Assist  /  v1.1.8", "Shortcut Assist  /  v1.1.7", "Shortcut Assist  /  v1.1.6", "Shortcut Assist  /  v1.1.5", "Shortcut Assist  /  v1.1.4", "Shortcut Assist  /  v1.1.3", "Shortcut Assist  /  v1.1.2", "Shortcut Assist  /  v1.1.1", "Shortcut Assist  /  v1.1", "Shortcut Assist  /  v1.0",
			"Shortcut Assist  /  v0.8.16", "Shortcut Assist  /  v0.8.15", "Shortcut Assist  /  v0.8.14", "Shortcut Assist  /  v0.8.13", "Shortcut Assist  /  v0.8.12", "Shortcut Assist  /  v0.8.11", "Shortcut Assist  /  v0.8.10", "Shortcut Assist  /  v0.8.9", "Shortcut Assist  /  v0.8.8", "Shortcut Assist  /  v0.8.7",
			"Shortcut Assist  /  v0.8.6", "Shortcut Assist  /  v0.8.5", "Shortcut Assist  /  v0.8.4", "Shortcut Assist  /  v0.8.3", "Shortcut Assist  /  v0.8.2", "Shortcut Assist  /  v0.8.1", "Shortcut Assist  /  v0.8", "Shortcut Assist  /  v0.7", "Shortcut Assist  /  v0.6.1", "Shortcut Assist  /  v0.6",
			"Fusion Assist  /  v0.5", "Fusion Assist  /  v0.4", "Fusion Assist  /  v0.3 - Shortcuts", "Fusion Assist  /  v0.2.2 - Shortcuts", "Fusion Assist  /  v0.2.1 - Shortcuts", "Fusion Assist  /  v0.2 - Shortcuts", "Fusion Assist  /  v0.1.2", "Fusion Assist  /  v0.1.1", "Fusion Assist  /  v0.1"
		});
		foreach (string title in array)
		{
			IntPtr intPtr = FindWindow(null, title);
			if (intPtr == IntPtr.Zero)
			{
				continue;
			}
			GetWindowThreadProcessId(intPtr, out var pid);
			IntPtr intPtr2 = OpenProcess(4096u, inherit: false, pid);
			if (!(intPtr2 == IntPtr.Zero))
			{
				bool flag = false;
				try
				{
					StringBuilder stringBuilder = new StringBuilder(4096);
					int size = stringBuilder.Capacity;
					flag = QueryFullProcessImageName(intPtr2, 0u, stringBuilder, ref size) && string.Equals(Path.GetDirectoryName(stringBuilder.ToString()).TrimEnd('\\', '/'), root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
				}
				finally
				{
					CloseHandle(intPtr2);
				}
				if (flag)
				{
					RestoreWindow(intPtr);
					return true;
				}
			}
		}
		return false;
	}

	public static void RestoreWindow(IntPtr window)
	{
		PostMessage(window, Message, IntPtr.Zero, IntPtr.Zero);
		ShowWindowAsync(window, 9);
		ShowWindowAsync(window, 5);
		SetForegroundWindow(window);
	}
}
