using System.Collections.Generic;

namespace FusionAssist;

public class Settings
{
	public string Trigger { get; set; }

	public bool Ctrl { get; set; }

	public bool Alt { get; set; }

	public bool Shift { get; set; }

	public int Count { get; set; }

	public int Radius { get; set; }

	public List<Tool> Tools { get; set; }

	public string UiTheme { get; set; }

	public string AppId { get; set; }

	public List<string> WheelSlots { get; set; }

	public List<string> HiddenPresets { get; set; }

	public Settings()
	{
		Trigger = "Z";
		Count = 6;
		Radius = 190;
		AppId = "fusion";
		UiTheme = "Dark";
		Tools = new List<Tool>
		{
			new Tool
			{
				Label = "Extrude",
				Command = "Extrude",
				Shortcut = "E",
				Priority = 10
			},
			new Tool
			{
				Label = "Fillet",
				Command = "Fillet",
				Shortcut = "F",
				Priority = 9
			},
			new Tool
			{
				Label = "Measure",
				Command = "Measure",
				Shortcut = "I",
				Priority = 8
			},
			new Tool
			{
				Label = "Move / Copy",
				Command = "MoveCopy",
				Shortcut = "M",
				Priority = 7
			},
			new Tool
			{
				Label = "Press Pull",
				Command = "PressPull",
				Shortcut = "Q",
				Priority = 6
			},
			new Tool
			{
				Label = "Hole",
				Command = "Hole",
				Shortcut = "H",
				Priority = 5
			}
		};
	}
}
