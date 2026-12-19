using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace FusionAssist;

public static class Activation
{
	public static readonly uint Message = RegisterWindowMessage("FusionAssist.ShowSettings.28581d97");

	[DllImport("user32.dll")]
	private static extern bool ShowWindowAsync(IntPtr window, int command);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr window);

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

	private delegate bool EnumWindowsProc(IntPtr window, IntPtr data);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

	private const uint ProcessQueryLimitedInformation = 0x1000;

	/// <summary>
	/// Finds a running copy of the app started from the same folder and brings its window forward.
	/// </summary>
	public static bool RestoreExisting(string root, bool includeLegacy = true)
	{
		var candidates = new System.Collections.Generic.List<IntPtr>();
		var title = new StringBuilder(256);
		EnumWindows(delegate (IntPtr window, IntPtr data)
		{
			title.Clear();
			if (GetWindowText(window, title, title.Capacity) > 0 && AppWindowTitles.Matches(title.ToString(), includeLegacy))
			{
				candidates.Add(window);
			}
			return true;
		}, IntPtr.Zero);
		foreach (IntPtr window in candidates)
		{
			if (RunsFromFolder(window, root))
			{
				RestoreWindow(window);
				return true;
			}
		}
		return false;
	}

	private static bool RunsFromFolder(IntPtr window, string root)
	{
		GetWindowThreadProcessId(window, out var pid);
		IntPtr process = OpenProcess(ProcessQueryLimitedInformation, inherit: false, pid);
		if (process == IntPtr.Zero)
		{
			return false;
		}
		try
		{
			var path = new StringBuilder(4096);
			int size = path.Capacity;
			return QueryFullProcessImageName(process, 0u, path, ref size)
				&& string.Equals(Path.GetDirectoryName(path.ToString()).TrimEnd('\\', '/'), root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
		}
		finally
		{
			CloseHandle(process);
		}
	}

	private const int ShowRestore = 9;

	private const int Show = 5;

	public static void RestoreWindow(IntPtr window)
	{
		PostMessage(window, Message, IntPtr.Zero, IntPtr.Zero);
		ShowWindowAsync(window, ShowRestore);
		ShowWindowAsync(window, Show);
		SetForegroundWindow(window);
	}
}
