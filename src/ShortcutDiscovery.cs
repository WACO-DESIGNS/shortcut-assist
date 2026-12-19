using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FusionAssist;

internal static class ShortcutDiscovery
{
	internal sealed class Result
	{
		internal readonly List<ShortcutPreset> Shortcuts = new List<ShortcutPreset>();

		internal string Message;

		internal int FileShortcuts;
	}

	private const int MaximumItems = 500;

	private static int scanning;

	private static readonly int CurrentProcessId = GetCurrentProcessId();

	[DllImport("user32.dll")]
	private static extern IntPtr GetMenu(IntPtr window);

	[DllImport("user32.dll")]
	private static extern IntPtr GetSubMenu(IntPtr menu, int index);

	[DllImport("user32.dll")]
	private static extern int GetMenuItemCount(IntPtr menu);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetMenuString(IntPtr menu, uint index, StringBuilder text, int capacity, uint flags);

	internal static async Task<Result> Scan(string processName, string executable)
	{
		if (Interlocked.CompareExchange(ref scanning, 1, 0) != 0)
		{
			return new Result
			{
				Message = "A shortcut scan is still finishing. Try again in a moment."
			};
		}
		CancellationTokenSource cancellation = new CancellationTokenSource();
		Task<Result> worker = Task.Run(delegate
		{
			try
			{
				return ScanProgram(processName, executable, cancellation.Token);
			}
			catch (Exception ex)
			{
				if (!Unavailable(ex))
				{
					throw;
				}
				return new Result
				{
					Message = "Windows could not read this program’s shortcuts."
				};
			}
			finally
			{
				Interlocked.Exchange(ref scanning, 0);
			}
		});
		using (CancellationTokenSource timer = new CancellationTokenSource())
		{
			if (await Task.WhenAny(worker, Task.Delay(5000, timer.Token)) == worker)
			{
				timer.Cancel();
				cancellation.Dispose();
				return await worker;
			}
		}
		cancellation.Cancel();
		_ = worker.ContinueWith(delegate(Task<Result> task)
		{
			_ = task.Exception;
			cancellation.Dispose();
		}, TaskScheduler.Default);
		return new Result
		{
			Message = "The program did not respond in time. Try again once it is ready."
		};
	}

	private static Result ScanProgram(string processName, string executable, CancellationToken cancellation)
	{
		Result result = new Result();
		string text = executable;
		bool flag = false;
		Process[] processesByName = Process.GetProcessesByName(processName);
		try
		{
			Process[] array = processesByName;
			foreach (Process process in array)
			{
				if (cancellation.IsCancellationRequested)
				{
					break;
				}
				try
				{
					if (process.Id == CurrentProcessId)
					{
						continue;
					}
					string fileName = process.MainModule.FileName;
					if (Native.IsLocalDrivePath(fileName) && (string.IsNullOrEmpty(executable) || string.Equals(fileName, executable, StringComparison.OrdinalIgnoreCase)))
					{
						text = fileName;
						IntPtr mainWindowHandle = process.MainWindowHandle;
						if (OwnedWindow(mainWindowHandle, process.Id))
						{
							flag = true;
							int remaining = 500;
							ReadMenu(GetMenu(mainWindowHandle), result.Shortcuts, ref remaining, 0);
							break;
						}
					}
				}
				catch (Exception ex)
				{
					if (!Unavailable(ex))
					{
						throw;
					}
				}
			}
		}
		finally
		{
			Process[] array = processesByName;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
		if (!cancellation.IsCancellationRequested)
		{
			if (text == null && string.Equals(processName, "Photoshop", StringComparison.OrdinalIgnoreCase))
			{
				text = FindSinglePhotoshopInstallation();
			}
			List<ShortcutPreset> list = (string.Equals(processName, "Fusion360", StringComparison.OrdinalIgnoreCase) ? ShortcutFiles.ReadFusion() : ShortcutFiles.ReadInstallation(text, cancellation));
			result.FileShortcuts = list.Count;
			result.Shortcuts.AddRange(list);
		}
		if (!flag && result.Shortcuts.Count == 0)
		{
			result.Message = "No shortcuts were found automatically. Open the program and try again.";
		}
		return result;
	}

	private static string FindSinglePhotoshopInstallation()
	{
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Adobe");
		if (!Native.IsLocalDrivePath(path) || !Directory.Exists(path))
		{
			return null;
		}
		try
		{
			List<string> list = (from folder in Directory.EnumerateDirectories(path, "Adobe Photoshop *").Take(20)
				select Path.Combine(folder, "Photoshop.exe")).Where(File.Exists).Take(2).ToList();
			return (list.Count == 1) ? list[0] : null;
		}
		catch (IOException)
		{
			return null;
		}
		catch (UnauthorizedAccessException)
		{
			return null;
		}
	}

	private static int GetCurrentProcessId()
	{
		using Process process = Process.GetCurrentProcess();
		return process.Id;
	}

	private static bool OwnedWindow(IntPtr window, int processId)
	{
		if (window != IntPtr.Zero && Native.GetWindowThreadProcessId(window, out var pid) != 0)
		{
			return pid == (uint)processId;
		}
		return false;
	}

	private static bool Unavailable(Exception ex)
	{
		if (!(ex is Win32Exception) && !(ex is UnauthorizedAccessException) && !(ex is InvalidOperationException) && !(ex is NotSupportedException))
		{
			return ex is COMException;
		}
		return true;
	}

	private static void ReadMenu(IntPtr menu, List<ShortcutPreset> items, ref int remaining, int depth)
	{
		if (menu == IntPtr.Zero || depth >= 12)
		{
			return;
		}
		int menuItemCount = GetMenuItemCount(menu);
		StringBuilder stringBuilder = new StringBuilder(512);
		for (int i = 0; i < menuItemCount; i++)
		{
			if (remaining <= 0)
			{
				break;
			}
			remaining--;
			if (GetMenuString(menu, (uint)i, stringBuilder, stringBuilder.Capacity, 1024u) > 0)
			{
				Add(items, stringBuilder.ToString(), null);
			}
			ReadMenu(GetSubMenu(menu, i), items, ref remaining, depth + 1);
		}
	}

	private static void Add(List<ShortcutPreset> items, string label, string shortcut)
	{
		ShortcutPreset shortcutPreset = FromMenu(label, shortcut);
		if (shortcutPreset != null)
		{
			items.Add(shortcutPreset);
		}
	}

	internal static ShortcutPreset FromMenu(string label, string shortcut)
	{
		if (string.IsNullOrWhiteSpace(label))
		{
			return null;
		}
		string[] array = label.Split('\t');
		label = ((shortcut == null) ? array[0].Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&") : array[0]);
		label = label.Trim().TrimEnd('.', '…').TrimEnd();
		if (string.IsNullOrWhiteSpace(shortcut) && array.Length == 2)
		{
			shortcut = array[1];
		}
		if (shortcut != null)
		{
			shortcut = shortcut.Trim().Replace("Page Up", "PageUp").Replace("Page Down", "PageDown");
		}
		ShortcutSpec shortcutSpec = ShortcutSpec.Parse(shortcut);
		if (shortcutSpec == null || label.Length == 0 || label.Length > 100)
		{
			return null;
		}
		string text = ((shortcutSpec.Key >= 48 && shortcutSpec.Key <= 57) ? ((char)shortcutSpec.Key).ToString() : ShortcutInput.KeyName((Keys)shortcutSpec.Key));
		return new ShortcutPreset(label, (shortcutSpec.Modifiers.Contains(VirtualKey.Control) ? "Ctrl+" : "") + (shortcutSpec.Modifiers.Contains(VirtualKey.Alt) ? "Alt+" : "") + (shortcutSpec.Modifiers.Contains(VirtualKey.Shift) ? "Shift+" : "") + text);
	}

	internal static List<ShortcutPreset> NewShortcuts(Settings settings, IEnumerable<ShortcutPreset> discovered)
	{
		HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Action<string, string> action = delegate(string label, string chord)
		{
			ShortcutPreset shortcutPreset2 = FromMenu(label, chord);
			if (shortcutPreset2 != null)
			{
				existing.Add(ToolChoice.PresetIdentity(shortcutPreset2.Name, shortcutPreset2.Chord));
			}
		};
		foreach (Tool tool in settings.Tools)
		{
			action(tool.Label, tool.Shortcut);
		}
		ShortcutPreset[] array = ShortcutPreset.ForApp(settings.AppId);
		foreach (ShortcutPreset shortcutPreset in array)
		{
			if (settings.HiddenPresets == null || !settings.HiddenPresets.Contains(ToolChoice.PresetIdentity(shortcutPreset.Name, shortcutPreset.Chord), StringComparer.OrdinalIgnoreCase))
			{
				action(shortcutPreset.Name, shortcutPreset.Chord);
			}
		}
		return discovered.Where((ShortcutPreset preset) => existing.Add(ToolChoice.PresetIdentity(preset.Name, preset.Chord))).OrderBy((ShortcutPreset preset) => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
	}
}
