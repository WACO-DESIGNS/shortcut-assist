using System;
using System.Collections.Generic;
using System.Linq;

namespace FusionAssist;

public static class StarterTools
{
	public static List<Tool> For(string id)
	{
		string[,] array;
		switch (id)
		{
		case "photoshop":
			array = new string[13, 2]
			{
				{ "Undo", "Ctrl+Z" },
				{ "Redo", "Ctrl+Shift+Z" },
				{ "Move", "V" },
				{ "Brush", "B" },
				{ "Eraser", "E" },
				{ "Selection tools", "W" },
				{ "Crop", "C" },
				{ "Free Transform", "Ctrl+T" },
				{ "Deselect", "Ctrl+D" },
				{ "New Layer via Copy", "Ctrl+J" },
				{ "Lasso", "L" },
				{ "Zoom", "Z" },
				{ "Path Selection", "A" }
			};
			break;
		case "illustrator":
			array = new string[12, 2]
			{
				{ "Selection", "V" },
				{ "Direct Selection", "A" },
				{ "Pen", "P" },
				{ "Rectangle", "M" },
				{ "Shape Builder", "Shift+M" },
				{ "Type", "T" },
				{ "Ellipse", "L" },
				{ "Rotate", "R" },
				{ "Eyedropper", "I" },
				{ "Zoom", "Z" },
				{ "Undo", "Ctrl+Z" },
				{ "Redo", "Ctrl+Shift+Z" }
			};
			break;
		case "solidworks":
			array = new string[11, 2]
			{
				{ "Rebuild", "Ctrl+B" },
				{ "Zoom to Fit", "F" },
				{ "Normal To", "Ctrl+8" },
				{ "Isometric", "Ctrl+7" },
				{ "Shortcut Bar", "S" },
				{ "View Orientation", "Space" },
				{ "Line", "L" },
				{ "Force Rebuild", "Ctrl+Q" },
				{ "Front View", "Ctrl+1" },
				{ "Save", "Ctrl+S" },
				{ "Undo", "Ctrl+Z" }
			};
			break;
		default:
			return new List<Tool>();
		}
		List<Tool> list = new List<Tool>();
		for (int i = 0; i < array.GetLength(0); i++)
		{
			list.Add(new Tool
			{
				Label = array[i, 0],
				Shortcut = array[i, 1],
				Priority = 100 - i,
				Command = "Starter:" + id + ":" + i
			});
		}
		return list;
	}

	public static void Seed(AppProfile profile)
	{
		if (profile.StarterToolsVersion >= 1 || profile.Id == "fusion")
		{
			return;
		}
		Settings preferences = profile.Preferences;
		WheelAssignments.Ensure(preferences);
		foreach (Tool tool in For(profile.Id))
		{
			List<Tool> tools = preferences.Tools;
			Func<Tool, bool> predicate = (Tool t) => string.Equals(t.Shortcut, tool.Shortcut, StringComparison.OrdinalIgnoreCase) || string.Equals(t.Label, tool.Label, StringComparison.OrdinalIgnoreCase);
			if (tools.FirstOrDefault(predicate) == null)
			{
				preferences.Tools.Add(tool);
				int num = preferences.WheelSlots.FindIndex((string id) => id == null);
				if (num >= 0 && num < preferences.Count)
				{
					WheelAssignments.Assign(preferences, tool.Id, num);
				}
			}
		}
		profile.StarterToolsVersion = 1;
	}

	public static string Conflict(Settings s)
	{
		if (s.Ctrl || s.Alt || s.Shift || s.Trigger == null)
		{
			return null;
		}
		Tool tool = For(s.AppId).FirstOrDefault((Tool t) => string.Equals(t.Shortcut, s.Trigger, StringComparison.OrdinalIgnoreCase));
		if (tool != null)
		{
			return s.Trigger + " is also " + tool.Label + " in this app. The trigger reaches the app too.";
		}
		return null;
	}
}
