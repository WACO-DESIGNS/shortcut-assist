using System;
using System.Collections.Generic;
using System.Linq;

namespace FusionAssist;

internal static class ShortcutSuggestions
{
	private static readonly Dictionary<string, string[]> ProgramTools = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
	{
		{
			"blender",
			new string[6] { "Move@G", "Rotate@R", "Resize|Scale@S", "Edit Mesh Extrude Move Normal|Extrude Region Move|Extrude@E", "Loopcut Slide|Loop Cut@Ctrl+R", "Duplicate Move|Duplicate@Shift+D" }
		},
		{
			"blender-launcher",
			new string[6] { "Move@G", "Rotate@R", "Resize|Scale@S", "Edit Mesh Extrude Move Normal|Extrude Region Move|Extrude@E", "Loopcut Slide|Loop Cut@Ctrl+R", "Duplicate Move|Duplicate@Shift+D" }
		},
		{
			"Fusion360",
			new string[8] { "Create Sketch", "Line", "Extrude", "Fillet", "Press Pull", "Move Copy|Move / Copy", "Measure", "Hole" }
		},
		{
			"Photoshop",
			new string[7] { "Move|Move Tool", "Brush|Brush Tool", "Crop|Crop Tool", "Free Transform", "Deselect", "Liquify", "Camera Raw Filter" }
		},
		{
			"Illustrator",
			new string[7] { "Selection", "Direct Selection", "Pen", "Rectangle", "Shape Builder", "Type", "Eyedropper" }
		},
		{
			"Arduino IDE",
			new string[6] { "Verify Sketch|Verify", "Upload Sketch|Upload", "Auto Format", "Serial Monitor|Toggle Serial Monitor", "Toggle Comment", "Go To Line" }
		},
		{
			"SLDWORKS",
			new string[6] { "Rebuild", "Zoom to Fit", "Normal To", "Isometric", "Line", "Front View" }
		},
		{
			"Rhino",
			new string[6] { "Move", "Rotate", "Scale", "Line", "Extrude Curve", "Zoom Extents" }
		}
	};

	private static readonly string[] CommonTools = new string[6] { "Undo@Ctrl+Z", "Redo@Ctrl+Y", "Save|Save Project@Ctrl+S", "Find|Search@Ctrl+F", "Copy@Ctrl+C", "Paste@Ctrl+V" };

	internal static List<ShortcutPreset> For(AppProfile profile, IEnumerable<ShortcutPreset> candidates)
	{
		Settings preferences = profile.Preferences;
		List<string> slots = preferences.WheelSlots.Take(preferences.Count).ToList();
		int num = slots.Count((string slot) => slot == null);
		List<ShortcutPreset> list = new List<ShortcutPreset>();
		if (num == 0)
		{
			return list;
		}
		List<ShortcutPreset> source = (from tool in preferences.Tools
			where slots.Contains(tool.Id)
			select ShortcutDiscovery.FromMenu(tool.Label, tool.Shortcut) into tool
			where tool != null
			select tool).ToList();
		HashSet<string> hashSet = new HashSet<string>(source.Select((ShortcutPreset tool) => tool.Chord), StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(source.Select((ShortcutPreset tool) => tool.Name), StringComparer.OrdinalIgnoreCase);
		ILookup<string, ShortcutPreset> byName = candidates.ToLookup((ShortcutPreset tool) => tool.Name, StringComparer.OrdinalIgnoreCase);
		ProgramTools.TryGetValue(profile.Definition().Process, out var value);
		foreach (string item2 in (value ?? new string[0]).Concat(CommonTools))
		{
			string[] rule = item2.Split('@');
			string[] array = rule[0].Split('|');
			if (array.Any(hashSet2.Contains))
			{
				continue;
			}
			List<IGrouping<string, ShortcutPreset>> list2 = array.SelectMany((string label) => byName[label]).GroupBy((ShortcutPreset tool) => tool.Chord, StringComparer.OrdinalIgnoreCase).ToList();
			if (rule.Length == 2 && list2.Count > 1)
			{
				list2 = list2.Where((IGrouping<string, ShortcutPreset> group) => string.Equals(group.Key, rule[1], StringComparison.OrdinalIgnoreCase)).ToList();
			}
			if (list2.Count == 1 && hashSet.Add(list2[0].Key))
			{
				list.Add(list2[0].First());
				string[] array2 = array;
				foreach (string item in array2)
				{
					hashSet2.Add(item);
				}
				if (list.Count == num)
				{
					break;
				}
			}
		}
		return list;
	}
}
