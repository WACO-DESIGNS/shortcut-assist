using System;
using System.Collections.Generic;
using System.Linq;

namespace FusionAssist;

public static class WheelAssignments
{
	public static void Ensure(Settings settings)
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (Tool tool in settings.Tools)
		{
			if (string.IsNullOrEmpty(tool.Id) || !hashSet.Add(tool.Id))
			{
				tool.Id = Guid.NewGuid().ToString("N");
				hashSet.Add(tool.Id);
			}
		}
		if (settings.WheelSlots == null)
		{
			settings.WheelSlots = (from t in Ranking.Manual(settings)
				select t.Id).ToList();
		}
		while (settings.WheelSlots.Count < 12)
		{
			settings.WheelSlots.Add(null);
		}
		HashSet<string> hashSet2 = new HashSet<string>();
		for (int i = 0; i < settings.WheelSlots.Count; i++)
		{
			if (!hashSet.Contains(settings.WheelSlots[i] ?? "") || !hashSet2.Add(settings.WheelSlots[i]))
			{
				settings.WheelSlots[i] = null;
			}
		}
	}

	public static List<Tool> Visible(Settings settings)
	{
		Ensure(settings);
		List<Tool> list = new List<Tool>();
		for (int i = 0; i < Math.Max(1, Math.Min(12, settings.Count)); i++)
		{
			string id = settings.WheelSlots[i];
			Tool tool = settings.Tools.FirstOrDefault((Tool t) => t.Id == id && t.Enabled && ShortcutSequence.Parse(t.Shortcut) != null);
			list.Add(tool ?? new Tool
			{
				Label = "Add shortcut",
				Shortcut = "",
				Enabled = false
			});
		}
		return list;
	}

	public static bool Assign(Settings settings, string id, int slot, bool swap = true)
	{
		Ensure(settings);
		Tool tool = settings.Tools.FirstOrDefault((Tool t) => t.Id == id);
		if (tool == null || ShortcutSequence.Parse(tool.Shortcut) == null || slot < 0 || slot >= settings.Count)
		{
			return false;
		}
		int num = settings.WheelSlots.IndexOf(id);
		if (num == slot)
		{
			return true;
		}
		string text = settings.WheelSlots[slot];
		if (num >= 0)
		{
			settings.WheelSlots[num] = (swap ? text : null);
		}
		settings.WheelSlots[slot] = id;
		tool.Enabled = true;
		return true;
	}

	public static void Remove(Settings settings, string id)
	{
		Ensure(settings);
		for (int i = 0; i < settings.WheelSlots.Count; i++)
		{
			if (settings.WheelSlots[i] == id)
			{
				settings.WheelSlots[i] = null;
			}
		}
	}
}
