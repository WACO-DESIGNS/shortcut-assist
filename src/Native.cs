using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FusionAssist;

public static class Native
{
	public struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

#pragma warning disable CS0649 // Interop structs: fields are laid out for SendInput, not all are set.
	private struct MouseInput
	{
		public int x;

		public int y;

		public uint data;

		public uint flags;

		public uint time;

		public UIntPtr extra;
	}

	private struct KeyInput
	{
		public ushort key;

		public ushort scan;

		public uint flags;

		public uint time;

		public UIntPtr extra;
	}
#pragma warning restore CS0649

	[StructLayout(LayoutKind.Explicit)]
	private struct InputUnion
	{
		[FieldOffset(0)]
		public MouseInput mouse;

		[FieldOffset(0)]
		public KeyInput key;
	}

	private struct Input
	{
		public uint type;

		public InputUnion value;
	}

	public delegate void WinEvent(IntPtr h, uint ev, IntPtr window, int obj, int child, uint thread, uint time);

	public struct Point
	{
		public int X;

		public int Y;
	}

	private static readonly uint currentProcessId = ProcessId();

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

	internal static void RaiseTopmostWithoutActivation(IntPtr window)
	{
		SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, 531u);
	}

	[DllImport("user32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll")]
	public static extern bool GetCursorPos(out Point p);

	[DllImport("user32.dll")]
	public static extern bool IsIconic(IntPtr hwnd);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(IntPtr hwnd);

	[DllImport("user32.dll")]
	public static extern bool SetProcessDPIAware();

	[DllImport("user32.dll")]
	public static extern bool DestroyIcon(IntPtr icon);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

	public static void TitleTheme(IntPtr window, string mode)
	{
		try
		{
			UiPalette uiPalette = UiPalette.For(mode);
			int value = (uiPalette.Dark ? 1 : 0);
			DwmSetWindowAttribute(window, 20, ref value, 4);
			int value2 = ColorTranslator.ToWin32(uiPalette.Background);
			int value3 = ColorTranslator.ToWin32(uiPalette.Ink);
			DwmSetWindowAttribute(window, 35, ref value2, 4);
			DwmSetWindowAttribute(window, 36, ref value3, 4);
		}
		catch
		{
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool MoveFileEx(string from, string to, int flags);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetDriveType(string root);

	internal static bool IsLocalDrivePath(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || path.Length < 3 || path[1] != ':' || (path[2] != '\\' && path[2] != '/'))
		{
			return false;
		}
		uint driveType = GetDriveType(path.Substring(0, 2) + "\\");
		if (driveType != 2 && driveType != 3 && driveType != 5)
		{
			return driveType == 6;
		}
		return true;
	}

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint SendInput(uint count, Input[] inputs, int size);

	public static bool SendShortcut(string text, IntPtr target, string profileId = null, ProfileCatalog catalog = null)
	{
		return SendChord(ShortcutSpec.Parse(text), target, profileId, catalog);
	}

	internal static bool SendChord(ShortcutSpec spec, IntPtr target, string profileId, ProfileCatalog catalog)
	{
		if (spec == null || !IsForegroundTarget(target, profileId, catalog))
		{
			return false;
		}
		int[] array = new int[5] { VirtualKey.Shift, VirtualKey.Control, VirtualKey.Alt, VirtualKey.LeftWindows, VirtualKey.RightWindows };
		for (int i = 0; i < array.Length; i++)
		{
			if (Down(array[i], target, profileId, catalog))
			{
				return false;
			}
		}
		List<Input> inputs = new List<Input>();
		Action<int, bool> action = delegate(int key, bool up)
		{
			uint flags = (((key >= 33 && key <= 40) || key == 45 || key == 46 || key == 111) ? 1u : 0u) | (up ? 2u : 0u);
			inputs.Add(new Input
			{
				type = 1u,
				value = new InputUnion
				{
					key = new KeyInput
					{
						key = (ushort)key,
						flags = flags
					}
				}
			});
		};
		foreach (int modifier in spec.Modifiers)
		{
			action(modifier, arg2: false);
		}
		action(spec.Key, arg2: false);
		action(spec.Key, arg2: true);
		for (int num = spec.Modifiers.Count - 1; num >= 0; num--)
		{
			action(spec.Modifiers[num], arg2: true);
		}
		if (!IsForegroundTarget(target, profileId, catalog))
		{
			return false;
		}
		return SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(Input))) == inputs.Count;
	}

	[DllImport("user32.dll")]
	public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEvent callback, uint pid, uint thread, uint flags);

	[DllImport("user32.dll")]
	public static extern bool UnhookWinEvent(IntPtr hook);

	public static FocusedApplication ForegroundApplication(ProfileCatalog catalog = null)
	{
		IntPtr foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero || IsIconic(foregroundWindow) || !IsWindowVisible(foregroundWindow))
		{
			return null;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid);
		string text;
		try
		{
			Process p = Process.GetProcessById((int)pid);
			try
			{
				if (pid == currentProcessId)
				{
					return null;
				}
				string processName = p.ProcessName;
				text = ((catalog != null) ? catalog.MatchProcess(processName, () => p.MainModule.FileName) : SupportedApps.ByProcess(processName)?.Id);
				if (text == null)
				{
					return null;
				}
			}
			finally
			{
				if (p != null)
				{
					((IDisposable)p).Dispose();
				}
			}
		}
		catch
		{
			return null;
		}
		if (!(GetForegroundWindow() == foregroundWindow))
		{
			return null;
		}
		return new FocusedApplication
		{
			Window = foregroundWindow,
			ProfileId = text,
			ProcessId = pid
		};
	}

	private static uint ProcessId()
	{
		using Process process = Process.GetCurrentProcess();
		return (uint)process.Id;
	}

	public static bool IsForegroundTarget(IntPtr target, string profileId, ProfileCatalog catalog = null)
	{
		if (target == IntPtr.Zero || ((catalog == null) ? (SupportedApps.ById(profileId) == null) : (catalog.Find(profileId) == null)))
		{
			return false;
		}
		FocusedApplication focusedApplication = ForegroundApplication(catalog);
		if (focusedApplication != null && focusedApplication.Window == target)
		{
			return focusedApplication.ProfileId == profileId;
		}
		return false;
	}

	public static int TriggerCode(string s)
	{
		switch (s)
		{
		case "Ctrl":
			return VirtualKey.Control;
		case "Alt":
			return VirtualKey.Alt;
		case "Shift":
			return VirtualKey.Shift;
		case "`":
			return 192;
		case "Mouse middle":
			return 4;
		case "Mouse side 1":
			return 5;
		case "Mouse side 2":
			return 6;
		case "Mouse left":
			return 1;
		case "Mouse right":
			return 2;
		default:
		{
			if (!Enum.TryParse<Keys>(s, ignoreCase: true, out var result))
			{
				return 0;
			}
			return (int)result;
		}
		}
	}

	public static bool Down(int key, IntPtr target, string profileId = null, ProfileCatalog catalog = null)
	{
		if (key != 0 && IsForegroundTarget(target, profileId, catalog))
		{
			return (GetAsyncKeyState(key) & 0x8000) != 0;
		}
		return false;
	}
}
