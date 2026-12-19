using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace FusionAssist;

internal static class ShortcutFiles
{
	private delegate bool ResourceVisitor(IntPtr module, IntPtr type, IntPtr name, IntPtr parameter);

	private const int MaxFileBytes = 1048576;

	private const int MaxDirectories = 240;

	private const int MaxFiles = 48;

	private const int MaxResults = 1000;

	private static readonly JavaScriptSerializer Json = new JavaScriptSerializer
	{
		MaxJsonLength = 1048576
	};

	private static List<ShortcutPreset> ReadBundledDefinitions(string executable, DirectoryInfo directory, CancellationToken cancellation)
	{
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(executable);
		List<ShortcutPreset> list = new List<ShortcutPreset>();
		try
		{
			if (fileNameWithoutExtension.Equals("blender", StringComparison.OrdinalIgnoreCase) || fileNameWithoutExtension.Equals("blender-launcher", StringComparison.OrdinalIgnoreCase))
			{
				foreach (DirectoryInfo item in from folder in directory.EnumerateDirectories().Take(30)
					where Regex.IsMatch(folder.Name, "^\\d+\\.\\d+$")
					select folder)
				{
					string path = Path.Combine(item.FullName, "scripts", "presets", "keyconfig", "keymap_data", "blender_default.py");
					string text = ReadBundledText(directory, path);
					if (text != null)
					{
						list.AddRange((from @group in ReadBlenderBindings(text, cancellation).GroupBy((ShortcutPreset binding) => ToolChoice.PresetIdentity(binding.Name, binding.Chord), StringComparer.OrdinalIgnoreCase)
							select @group.First()).Take(1000));
						break;
					}
				}
			}
			if (fileNameWithoutExtension.Equals("Arduino IDE", StringComparison.OrdinalIgnoreCase))
			{
				string path2 = Path.Combine(directory.FullName, "resources", "app", "lib", "frontend", "bundle.js");
				string text2 = ReadBundledText(directory, path2, 20971520);
				if (text2 != null)
				{
					list.AddRange(ReadTheiaBindings(text2, cancellation));
				}
			}
			if (!cancellation.IsCancellationRequested)
			{
				list.AddRange(ReadExecutableBindings(executable, cancellation).Take(1000 - list.Count));
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		return list;
	}

	private static string ReadBundledText(DirectoryInfo root, string path, int maxBytes = 1048576)
	{
		FileInfo fileInfo = new FileInfo(path);
		if (!fileInfo.Exists)
		{
			return null;
		}
		for (DirectoryInfo directoryInfo = fileInfo.Directory; directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != 0)
			{
				return null;
			}
			if (directoryInfo.FullName.Equals(root.FullName, StringComparison.OrdinalIgnoreCase))
			{
				return ReadText(fileInfo, maxBytes);
			}
		}
		return null;
	}

	private static IEnumerable<ShortcutPreset> ReadBlenderBindings(string text, CancellationToken cancellation)
	{
		MatchCollection matchCollection = Regex.Matches(text, "\\(\\s*[\"']([a-z][a-z0-9_]*)\\.([a-z0-9_]+)[\"']\\s*,\\s*\\{([^{}]{1,300})\\}", RegexOptions.CultureInvariant);
		foreach (Match item in matchCollection)
		{
			if (cancellation.IsCancellationRequested)
			{
				break;
			}
			string value = item.Groups[3].Value;
			Match match2 = Regex.Match(value, "[\"']type[\"']\\s*:\\s*[\"']([A-Z0-9_]+)[\"']");
			if (!match2.Success || !Regex.IsMatch(value, "[\"']value[\"']\\s*:\\s*[\"']PRESS[\"']") || Regex.IsMatch(value, "[\"'](?:any|oskey|key_modifier)[\"']"))
			{
				continue;
			}
			string text2 = BlenderKey(match2.Groups[1].Value);
			if (text2 != null)
			{
				string shortcut = (Flag(value, "ctrl") ? "Ctrl+" : "") + (Flag(value, "alt") ? "Alt+" : "") + (Flag(value, "shift") ? "Shift+" : "") + text2;
				string text3 = item.Groups[2].Value;
				switch (text3)
				{
				case "translate":
					text3 = "Move";
					break;
				case "save_mainfile":
					text3 = "Save";
					break;
				case "open_mainfile":
					text3 = "Open";
					break;
				case "save_as_mainfile":
					text3 = "Save As";
					break;
				}
				ShortcutPreset shortcutPreset = ShortcutDiscovery.FromMenu(FriendlyCommand(text3), shortcut);
				if (shortcutPreset != null)
				{
					yield return shortcutPreset;
				}
			}
		}
	}

	private static bool Flag(string options, string key)
	{
		return Regex.IsMatch(options, "[\"']" + key + "[\"']\\s*:\\s*True\\b");
	}

	private static string BlenderKey(string name)
	{
		if (Regex.IsMatch(name, "^(?:[A-Z]|F(?:[1-9]|1[0-9]|2[0-4]))$"))
		{
			return name;
		}
		switch (name)
		{
		case "SPACE":
			return "Space";
		case "RET":
			return "Enter";
		case "TAB":
			return "Tab";
		case "ESC":
			return "Escape";
		case "DEL":
			return "Delete";
		case "BACK_SPACE":
			return "Backspace";
		case "LEFT_ARROW":
			return "Left";
		case "RIGHT_ARROW":
			return "Right";
		case "UP_ARROW":
			return "Up";
		case "DOWN_ARROW":
			return "Down";
		case "PAGE_UP":
			return "PageUp";
		case "PAGE_DOWN":
			return "PageDown";
		case "NUMPAD_ENTER":
			return null;
		default:
		{
			int num = Array.IndexOf(new string[10] { "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE" }, name);
			if (num >= 0)
			{
				return num.ToString();
			}
			if (Regex.IsMatch(name, "^NUMPAD_[0-9]$"))
			{
				return "NumPad" + name.Substring(7);
			}
			return null;
		}
		}
	}

	private static IEnumerable<ShortcutPreset> ReadTheiaBindings(string text, CancellationToken cancellation)
	{
		MatchCollection matchCollection = Regex.Matches(text, "\\.registerKeybinding\\(\\{\\s*command\\s*:\\s*(?:[\"']([\\w.\\-]+)[\"']|[\\w.$]+\\.([A-Z][A-Z0-9_]+)\\.id)\\s*,\\s*keybinding\\s*:\\s*\"((?:\\\\.|[^\"\\\\]){1,70})\"\\s*[,}]", RegexOptions.CultureInvariant);
		foreach (Match item in matchCollection)
		{
			if (cancellation.IsCancellationRequested)
			{
				break;
			}
			string text2 = item.Groups[3].Value.Replace("\\\\", "\\");
			if (!text2.Any(char.IsWhiteSpace))
			{
				text2 = Regex.Replace(text2, "\\bctrlcmd\\b", "Ctrl", RegexOptions.IgnoreCase);
				text2 = Regex.Replace(text2, "\\bdel\\b", "Delete", RegexOptions.IgnoreCase);
				ShortcutPreset shortcutPreset = ShortcutDiscovery.FromMenu(FriendlyCommand(Regex.Replace(item.Groups[1].Success ? item.Groups[1].Value : item.Groups[2].Value.ToLowerInvariant(), "^(?:arduino[.-]|workbench\\.action\\.)", "")), NormalizeChord(text2));
				if (shortcutPreset != null)
				{
					yield return shortcutPreset;
				}
			}
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr LoadLibraryEx(string path, IntPtr unused, uint flags);

	[DllImport("kernel32.dll")]
	private static extern bool FreeLibrary(IntPtr module);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern bool EnumResourceNames(IntPtr module, IntPtr type, ResourceVisitor visitor, IntPtr parameter);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);

	[DllImport("kernel32.dll")]
	private static extern uint SizeofResource(IntPtr module, IntPtr resource);

	[DllImport("kernel32.dll")]
	private static extern IntPtr LoadResource(IntPtr module, IntPtr resource);

	[DllImport("kernel32.dll")]
	private static extern IntPtr LockResource(IntPtr resource);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr LoadMenu(IntPtr module, IntPtr name);

	[DllImport("user32.dll")]
	private static extern bool DestroyMenu(IntPtr menu);

	[DllImport("user32.dll")]
	private static extern int GetMenuItemCount(IntPtr menu);

	[DllImport("user32.dll")]
	private static extern uint GetMenuItemID(IntPtr menu, int index);

	[DllImport("user32.dll")]
	private static extern IntPtr GetSubMenu(IntPtr menu, int index);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetMenuString(IntPtr menu, uint index, StringBuilder text, int capacity, uint flags);

	private static List<ShortcutPreset> ReadExecutableBindings(string executable, CancellationToken cancellation)
	{
		List<ShortcutPreset> list = new List<ShortcutPreset>();
		string directoryName = Path.GetDirectoryName(executable);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(executable);
		string[] array = new string[3]
		{
			executable,
			Path.Combine(directoryName, fileNameWithoutExtension + "Core.dll"),
			Path.Combine(directoryName, fileNameWithoutExtension + ".dll")
		};
		foreach (string path in array)
		{
			if (cancellation.IsCancellationRequested)
			{
				break;
			}
			if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				continue;
			}
			IntPtr intPtr = LoadLibraryEx(path, IntPtr.Zero, 34u);
			if (!(intPtr == IntPtr.Zero))
			{
				try
				{
					ReadResourceBindings(intPtr, list, cancellation);
				}
				finally
				{
					FreeLibrary(intPtr);
				}
			}
		}
		return list;
	}

	private static void ReadResourceBindings(IntPtr module, List<ShortcutPreset> results, CancellationToken cancellation)
	{
		Dictionary<uint, HashSet<string>> names = new Dictionary<uint, HashSet<string>>();
		int remainingMenus = 30;
		int remainingItems = 2500;
		EnumResourceNames(module, (IntPtr)4, delegate(IntPtr library, IntPtr type, IntPtr name, IntPtr parameter)
		{
			if (remainingMenus-- <= 0 || remainingItems <= 0 || cancellation.IsCancellationRequested)
			{
				return false;
			}
			IntPtr intPtr3 = LoadMenu(library, name);
			if (intPtr3 == IntPtr.Zero)
			{
				return true;
			}
			try
			{
				CollectResourceMenu(intPtr3, names, ref remainingItems, 0);
			}
			finally
			{
				DestroyMenu(intPtr3);
			}
			return true;
		}, IntPtr.Zero);
		if (names.Count == 0)
		{
			return;
		}
		int remainingTables = 25;
		EnumResourceNames(module, (IntPtr)9, delegate(IntPtr library, IntPtr type, IntPtr name, IntPtr parameter)
		{
			if (remainingTables-- <= 0 || results.Count >= 1000 || cancellation.IsCancellationRequested)
			{
				return false;
			}
			IntPtr intPtr = FindResource(library, name, type);
			if (intPtr == IntPtr.Zero)
			{
				return true;
			}
			uint num = SizeofResource(library, intPtr);
			if (num < 8 || num > 65536 || num % 8 != 0)
			{
				return true;
			}
			IntPtr intPtr2 = LockResource(LoadResource(library, intPtr));
			if (intPtr2 == IntPtr.Zero)
			{
				return true;
			}
			for (int i = 0; i < num; i += 8)
			{
				if (results.Count >= 1000)
				{
					break;
				}
				int num2 = (ushort)Marshal.ReadInt16(intPtr2, i);
				int num3 = (ushort)Marshal.ReadInt16(intPtr2, i + 2);
				uint key = (ushort)Marshal.ReadInt16(intPtr2, i + 4);
				if (((uint)num2 & (true ? 1u : 0u)) != 0 && names.TryGetValue(key, out var value) && value.Count == 1)
				{
					string text = ((num3 >= 48 && num3 <= 57) ? ((char)num3).ToString() : ShortcutInput.KeyName((Keys)num3));
					string shortcut = ((((uint)num2 & 8u) != 0) ? "Ctrl+" : "") + ((((uint)num2 & 0x10u) != 0) ? "Alt+" : "") + ((((uint)num2 & 4u) != 0) ? "Shift+" : "") + text;
					ShortcutPreset shortcutPreset = ShortcutDiscovery.FromMenu(value.First(), shortcut);
					if (shortcutPreset != null)
					{
						results.Add(shortcutPreset);
					}
				}
				if (((uint)num2 & 0x80u) != 0)
				{
					break;
				}
			}
			return true;
		}, IntPtr.Zero);
	}

	private static void CollectResourceMenu(IntPtr menu, Dictionary<uint, HashSet<string>> names, ref int remaining, int depth)
	{
		if (menu == IntPtr.Zero || depth >= 12)
		{
			return;
		}
		int menuItemCount = GetMenuItemCount(menu);
		StringBuilder stringBuilder = new StringBuilder(256);
		for (int i = 0; i < menuItemCount && remaining > 0; i++)
		{
			remaining--;
			uint menuItemID = GetMenuItemID(menu, i);
			if (menuItemID != uint.MaxValue && menuItemID != 0 && GetMenuString(menu, (uint)i, stringBuilder, stringBuilder.Capacity, 1024u) > 0)
			{
				string text = stringBuilder.ToString().Split(new string[4] { "\t", "\b", "\\b", "\\t" }, StringSplitOptions.None)[0].Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&")
					.Trim();
				if (text.Length == 0)
				{
					continue;
				}
				if (!names.TryGetValue(menuItemID, out var value))
				{
					HashSet<string> hashSet2 = (names[menuItemID] = new HashSet<string>(StringComparer.OrdinalIgnoreCase));
					value = hashSet2;
				}
				value.Add(text);
			}
			CollectResourceMenu(GetSubMenu(menu, i), names, ref remaining, depth + 1);
		}
	}

	internal static List<ShortcutPreset> ReadInstallation(string executable, CancellationToken cancellation)
	{
		if (!Native.IsLocalDrivePath(executable) || !File.Exists(executable))
		{
			return new List<ShortcutPreset>();
		}
		DirectoryInfo directoryInfo = new DirectoryInfo(Path.GetDirectoryName(executable));
		for (int i = 0; i < 3; i++)
		{
			if (directoryInfo.Parent == null)
			{
				break;
			}
			if (!Regex.IsMatch(directoryInfo.Name, "^(?:windows|contents|support files|bin|x64)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
			{
				break;
			}
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != 0)
			{
				return new List<ShortcutPreset>();
			}
			directoryInfo = directoryInfo.Parent;
		}
		if (directoryInfo.Parent == null || IsBroadFolder(directoryInfo.FullName))
		{
			return new List<ShortcutPreset>();
		}
		List<ShortcutPreset> list = ReadBundledDefinitions(executable, directoryInfo, cancellation);
		Queue<DirectoryInfo> queue = new Queue<DirectoryInfo>();
		queue.Enqueue(directoryInfo);
		List<FileInfo> list2 = new List<FileInfo>();
		int num = 0;
		while (queue.Count > 0 && num++ < 240 && list2.Count < 48 && !cancellation.IsCancellationRequested)
		{
			DirectoryInfo directoryInfo2 = queue.Dequeue();
			try
			{
				if ((directoryInfo2.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					continue;
				}
				foreach (FileInfo item in directoryInfo2.EnumerateFiles().Take(1500))
				{
					if (list2.Count < 48 && !cancellation.IsCancellationRequested)
					{
						if (IsShortcutFile(item))
						{
							list2.Add(item);
						}
						continue;
					}
					break;
				}
				foreach (DirectoryInfo item2 in from d in directoryInfo2.EnumerateDirectories().Take(240).Where(ShortcutDirectory)
					orderby IsShortcutName(d.Name) descending, English(d.Name) descending
					select d)
				{
					if (queue.Count < 240)
					{
						queue.Enqueue(item2);
						continue;
					}
					break;
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
		foreach (FileInfo item3 in from @group in list2.OrderByDescending((FileInfo f) => f.FullName.Split(Path.DirectorySeparatorChar).Any(English)).GroupBy((FileInfo f) => f.Name, StringComparer.OrdinalIgnoreCase)
			select @group.First())
		{
			if (!cancellation.IsCancellationRequested && list.Count < 1000)
			{
				string text = ReadText(item3);
				if (text != null)
				{
					list.AddRange(ParseShortcutFile(item3.Extension, text).Take(1000 - list.Count));
				}
				continue;
			}
			break;
		}
		return list;
	}

	private static bool IsBroadFolder(string folder)
	{
		return new string[7]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.Windows),
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
			Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
			Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
			Environment.GetFolderPath(Environment.SpecialFolder.Personal),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
		}.Any((string path) => !string.IsNullOrEmpty(path) && string.Equals(folder, path, StringComparison.OrdinalIgnoreCase));
	}

	private static bool English(string name)
	{
		if (!name.Equals("en_US", StringComparison.OrdinalIgnoreCase))
		{
			return name.Equals("en", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool ShortcutDirectory(DirectoryInfo directory)
	{
		string name = directory.Name;
		if (!IsShortcutName(name))
		{
			return Regex.IsMatch(name, "^(?:app|bin|contents|share|presets|locales|resources|support files|settings|config(?:uration)?|win(?:dows)?|x64|[a-z]{2}(?:[_-][a-z]{2})?)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		}
		return true;
	}

	private static bool IsShortcutName(string name)
	{
		return Regex.IsMatch(name, "shortcut|hotkey|keybindings?|keymaps?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private static bool IsShortcutFile(FileInfo file)
	{
		switch (file.Extension.ToLowerInvariant())
		{
		case ".json":
		case ".xml":
			return IsShortcutName(file.Name);
		default:
			return false;
		case ".kys":
			return true;
		}
	}

	private static string ReadText(FileInfo file, int maxBytes = 1048576)
	{
		try
		{
			if ((file.Attributes & FileAttributes.ReparsePoint) != 0 || file.Length > maxBytes)
			{
				return null;
			}
			using FileStream stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			using StreamReader streamReader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
			char[] array = new char[maxBytes + 1];
			int num = streamReader.ReadBlock(array, 0, array.Length);
			return (num <= maxBytes) ? new string(array, 0, num) : null;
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

	internal static List<ShortcutPreset> ParseShortcutFile(string extension, string text)
	{
		try
		{
			if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
			{
				return ParseJson(text);
			}
			if (text.TrimStart().StartsWith("<", StringComparison.Ordinal))
			{
				XElement xElement = ReadXml(text);
				if (xElement.Name.LocalName != "photoshop-keyboard-shortcuts")
				{
					return new List<ShortcutPreset>();
				}
				return (from preset in xElement.Elements("command").SelectMany((XElement command) => from chord in command.Elements("shortcut")
						select ShortcutDiscovery.FromMenu((string)command.Attribute("name"), NormalizeChord(chord.Value)))
					where preset != null
					select preset).Take(1000).ToList();
			}
			if (extension.Equals(".kys", StringComparison.OrdinalIgnoreCase))
			{
				return ParseIllustrator(text);
			}
		}
		catch (XmlException)
		{
		}
		catch (ArgumentException)
		{
		}
		catch (InvalidOperationException)
		{
		}
		return new List<ShortcutPreset>();
	}

	private static XElement ReadXml(string text)
	{
		using XmlReader reader = XmlReader.Create(new StringReader(text), new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			MaxCharactersInDocument = 1048576L
		});
		return XElement.Load(reader);
	}

	private static List<ShortcutPreset> ParseJson(string text)
	{
		object obj = Json.DeserializeObject(text);
		if (!(((!(obj is Dictionary<string, object> values)) ? obj : (Field(values, "shortcuts") ?? Field(values, "keybindings"))) is object[] source))
		{
			return new List<ShortcutPreset>();
		}
		return (from row in source.OfType<Dictionary<string, object>>()
			select ShortcutDiscovery.FromMenu((Field(row, "name") as string) ?? FriendlyCommand(Field(row, "command") as string), NormalizeChord((Field(row, "shortcut") ?? Field(row, "key")) as string)) into preset
			where preset != null
			select preset).Take(1000).ToList();
	}

	private static object Field(Dictionary<string, object> values, string key)
	{
		if (!values.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static List<ShortcutPreset> ParseIllustrator(string text)
	{
		List<ShortcutPreset> list = new List<ShortcutPreset>();
		if (!text.TrimStart().StartsWith("/Menus", StringComparison.Ordinal) && !text.TrimStart().StartsWith("/Tools", StringComparison.Ordinal))
		{
			return list;
		}
		foreach (Match item in Regex.Matches(text, "(?m)^[ \\t]*/([^\\r\\n{}]+?)[ \\t]*\\{\\s*/Context (\\d+)\\s*/Modifiers (\\d+)\\s*/Represent (\\d+)\\s*/Key (\\d+)\\s*\\}"))
		{
			if (!(item.Groups[2].Value != "0") && int.TryParse(item.Groups[3].Value, out var result) && (result & -225) == 0 && int.TryParse(item.Groups[4].Value, out var result2) && int.TryParse(item.Groups[5].Value, out var result3) && result3 == result2 && ((result3 >= 48 && result3 <= 57) || (result3 >= 65 && result3 <= 90) || (result3 >= 97 && result3 <= 122)))
			{
				string text2 = item.Groups[1].Value.Replace("\\ ", " ").Trim();
				if (text2.StartsWith("Adobe ", StringComparison.Ordinal))
				{
					text2 = text2.Substring(6);
				}
				if (text2.EndsWith(" Tool", StringComparison.Ordinal))
				{
					text2 = text2.Substring(0, text2.Length - 5);
				}
				string shortcut = ((((uint)result & 0x40u) != 0) ? "Ctrl+" : "") + ((((uint)result & 0x80u) != 0) ? "Alt+" : "") + ((((uint)result & 0x20u) != 0) ? "Shift+" : "") + char.ToUpperInvariant((char)result3);
				ShortcutPreset shortcutPreset = ShortcutDiscovery.FromMenu(FriendlyCommand(text2), shortcut);
				if (shortcutPreset != null)
				{
					list.Add(shortcutPreset);
				}
				if (list.Count >= 1000)
				{
					break;
				}
			}
		}
		return list;
	}

	internal static List<ShortcutPreset> ReadFusion()
	{
		string path2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Neutron Platform", "Options");
		if (!Native.IsLocalDrivePath(path2) || !Directory.Exists(path2))
		{
			return new List<ShortcutPreset>();
		}
		try
		{
			foreach (FileInfo item in from path in Directory.EnumerateDirectories(path2).Take(30)
				where (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0
				select new FileInfo(Path.Combine(path, "NGlobalOptions.xml")) into file
				where file.Exists
				orderby file.LastWriteTimeUtc descending
				select file)
			{
				string text = ReadText(item);
				if (text != null)
				{
					List<ShortcutPreset> list = ParseFusion(text);
					if (list.Count > 0)
					{
						return list;
					}
				}
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		return new List<ShortcutPreset>();
	}

	internal static List<ShortcutPreset> ParseFusion(string text)
	{
		List<ShortcutPreset> list = new List<ShortcutPreset>();
		Match match = Regex.Match(text, "<HotKeyGroup\\b[^>]*>[\\s\\S]*?</HotKeyGroup>");
		if (!match.Success)
		{
			return list;
		}
		try
		{
			XElement xElement = ReadXml(match.Value).Element("HotKeyJSONString");
			string text2 = ((xElement == null) ? null : ((string)xElement.Attribute("Value")));
			if (string.IsNullOrWhiteSpace(text2))
			{
				return list;
			}
			object[] array = ((!(Json.DeserializeObject(text2) is Dictionary<string, object> values)) ? null : (Field(values, "hotkeys") as object[]));
			if (array == null)
			{
				return list;
			}
			foreach (Dictionary<string, object> item in array.OfType<Dictionary<string, object>>())
			{
				string text3 = NormalizeChord(Field(item, "hotkey_sequence") as string);
				object[] array2 = Field(item, "commands") as object[];
				if (text3 == null || array2 == null)
				{
					continue;
				}
				foreach (Dictionary<string, object> item2 in array2.OfType<Dictionary<string, object>>())
				{
					ShortcutPreset shortcutPreset = ShortcutDiscovery.FromMenu(FriendlyCommand(Field(item2, "command_id") as string), text3);
					if (shortcutPreset != null)
					{
						list.Add(shortcutPreset);
					}
					if (list.Count >= 1000)
					{
						return list;
					}
				}
			}
		}
		catch (XmlException)
		{
		}
		catch (ArgumentException)
		{
		}
		catch (InvalidOperationException)
		{
		}
		return list;
	}

	private static string FriendlyCommand(string name)
	{
		if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
		{
			return null;
		}
		switch (name)
		{
		case "DrawPolyline":
			return "Line";
		case "SketchCreate":
			return "Create Sketch";
		case "FusionFilletEdgesCommand":
			return "Fillet";
		case "FusionHoleCommand":
			return "Hole";
		case "FusionPressPullCommand":
			return "Press Pull";
		case "FusionMoveCommand":
			return "Move Copy";
		case "selectall":
			return "Select all";
		case "saveas":
			return "Save As";
		case "Select":
			return "Selection";
		case "Direct Select":
			return "Direct Selection";
		default:
			name = Regex.Replace(name, "(?:Command|Cmd)$", "");
			name = Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])|::|[_-]+", " ").Trim();
			if (name.Length != 0)
			{
				return char.ToUpperInvariant(name[0]) + name.Substring(1);
			}
			return null;
		}
	}

	private static string NormalizeChord(string chord)
	{
		if (string.IsNullOrWhiteSpace(chord))
		{
			return null;
		}
		string[] array = chord.Trim().Split('+');
		int num = array.Length - 1;
		switch (array[num].Trim())
		{
		case "-":
			array[num] = "OemMinus";
			break;
		case "=":
			array[num] = "Oemplus";
			break;
		case "[":
			array[num] = "OemOpenBrackets";
			break;
		case "]":
			array[num] = "OemCloseBrackets";
			break;
		case ",":
			array[num] = "Oemcomma";
			break;
		case ".":
			array[num] = "OemPeriod";
			break;
		case "/":
			array[num] = "OemQuestion";
			break;
		case ";":
			array[num] = "OemSemicolon";
			break;
		case "'":
			array[num] = "OemQuotes";
			break;
		case "\\":
			array[num] = "OemPipe";
			break;
		}
		return string.Join("+", array);
	}
}
