using System;
using System.Linq;

namespace FusionAssist;

public static class SupportedApps
{
	public static readonly AppDefinition[] All = new AppDefinition[4]
	{
		new AppDefinition("fusion", "Fusion 360", "Fusion360", "F"),
		new AppDefinition("solidworks", "SolidWorks", "SLDWORKS", "SW"),
		new AppDefinition("photoshop", "Photoshop", "Photoshop", "Ps"),
		new AppDefinition("illustrator", "Illustrator", "Illustrator", "Ai")
	};

	public static AppDefinition ById(string id)
	{
		return All.FirstOrDefault((AppDefinition a) => string.Equals(a.Id, id, StringComparison.Ordinal));
	}

	public static AppDefinition ByProcess(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			name = name.Substring(0, name.Length - 4);
		}
		return All.FirstOrDefault((AppDefinition a) => string.Equals(a.Process, name, StringComparison.OrdinalIgnoreCase));
	}
}
