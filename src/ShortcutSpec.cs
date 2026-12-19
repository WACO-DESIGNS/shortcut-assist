using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace FusionAssist;

public class ShortcutSpec
{
	private static readonly Regex WrittenPlus = new Regex("\\s+plus\\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly char[] Spacing = new char[2] { ' ', '\t' };

	public List<int> Modifiers = new List<int>();

	public int Key;

	public static ShortcutSpec Parse(string text)
	{
		if (string.IsNullOrWhiteSpace(text) || text.IndexOfAny(ShortcutSequence.Separators) >= 0)
		{
			return null;
		}
		text = text.Trim();
		if (text.IndexOf(' ') >= 0 || text.IndexOf('\t') >= 0)
		{
			text = WrittenPlus.Replace(text, "+");
		}
		string[] array = ((text.IndexOf('+') >= 0) ? text.Split('+') : text.Split(Spacing, StringSplitOptions.RemoveEmptyEntries));
		ShortcutSpec shortcutSpec = new ShortcutSpec();
		bool flag = false;
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text2 = array2[i].Trim();
			int num = ModifierCode(text2);
			if (array.Length == 1 && num != 0)
			{
				shortcutSpec.Key = num;
				return shortcutSpec;
			}
			if (num != 0)
			{
				if (flag || shortcutSpec.Modifiers.Contains(num))
				{
					return null;
				}
				shortcutSpec.Modifiers.Add(num);
				continue;
			}
			if (flag || string.IsNullOrEmpty(text2))
			{
				return null;
			}
			if (text2 == "`" || text2 == "~")
			{
				text2 = "Oemtilde";
			}
			if (text2.Length == 1 && char.IsDigit(text2[0]))
			{
				text2 = "D" + text2;
			}
			if (text2.Equals("Esc", StringComparison.OrdinalIgnoreCase))
			{
				text2 = "Escape";
			}
			if (text2.StartsWith("Arrow", StringComparison.OrdinalIgnoreCase))
			{
				text2 = text2.Substring(5);
			}
			if (!Enum.TryParse<Keys>(text2, ignoreCase: true, out var result))
			{
				return null;
			}
			int num2 = (int)result;
			if ((num2 < 65 || num2 > 90) && (num2 < 48 || num2 > 57) && (num2 < 96 || num2 > 111) && (num2 < 112 || num2 > 135) && (num2 < 166 || num2 > 183) && !new int[30]
			{
				8, 9, 13, 19, 20, 27, 32, 33, 34, 35,
				36, 37, 38, 39, 40, 44, 45, 46, 145, 186,
				187, 188, 189, 190, 191, 192, 219, 220, 221, 222
			}.Contains(num2))
			{
				return null;
			}
			shortcutSpec.Key = num2;
			flag = true;
		}
		if (!flag)
		{
			return null;
		}
		return shortcutSpec;
	}

	private static int ModifierCode(string name)
	{
		if (name.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || name.Equals("Control", StringComparison.OrdinalIgnoreCase))
		{
			return VirtualKey.Control;
		}
		if (name.Equals("Alt", StringComparison.OrdinalIgnoreCase))
		{
			return VirtualKey.Alt;
		}
		if (name.Equals("Shift", StringComparison.OrdinalIgnoreCase))
		{
			return VirtualKey.Shift;
		}
		return 0;
	}
}
