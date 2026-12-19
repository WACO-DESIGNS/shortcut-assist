using System;
using System.Collections.Generic;

namespace FusionAssist;

internal static class ShortcutSequence
{
	internal const int MaximumSteps = 64;

	internal static readonly char[] Separators = new char[3] { ',', '\r', '\n' };

	internal static List<ShortcutSpec> Parse(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		List<ShortcutSpec> list = new List<ShortcutSpec>();
		string[] array = text.Trim().Split(new string[3] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
		foreach (string text2 in array)
		{
			if (string.IsNullOrWhiteSpace(text2))
			{
				continue;
			}
			string[] array2 = text2.Split(',');
			for (int j = 0; j < array2.Length; j++)
			{
				ShortcutSpec shortcutSpec = ShortcutSpec.Parse(array2[j]);
				if (shortcutSpec == null || list.Count == 64)
				{
					return null;
				}
				list.Add(shortcutSpec);
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list;
	}

	internal static string Badge(string shortcut)
	{
		if (shortcut == null || shortcut.IndexOfAny(Separators) < 0)
		{
			return shortcut;
		}
		return "Macro";
	}
}
