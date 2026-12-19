using System;
using System.Collections.Generic;
using System.Linq;

namespace FusionAssist;

public static class Ranking
{
	public static List<Tool> Wheel(Settings settings)
	{
		if (settings.WheelSlots != null)
		{
			return WheelAssignments.Visible(settings);
		}
		int num = Math.Max(1, Math.Min(12, settings.Count));
		List<Tool> list = Manual(settings).Take(num).ToList();
		while (list.Count < num)
		{
			list.Add(new Tool
			{
				Label = "Add shortcut",
				Shortcut = "",
				Enabled = false
			});
		}
		return list;
	}

	public static List<Tool> Manual(Settings settings)
	{
		return (from t in settings.Tools
			where t.Enabled && ShortcutSequence.Parse(t.Shortcut) != null
			orderby t.Priority descending
			select t).Take(settings.Count).ToList();
	}
}
