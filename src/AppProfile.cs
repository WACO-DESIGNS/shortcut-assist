using System.IO;

namespace FusionAssist;

public class AppProfile
{
	public string ProgramName { get; set; }

	public string ExecutablePath { get; set; }

	public bool Removed { get; set; }

	public string Id { get; set; }

	public bool WheelEnabled { get; set; }

	public Settings Preferences { get; set; }

	public int StarterToolsVersion { get; set; }

	internal AppDefinition Definition()
	{
		AppDefinition appDefinition = SupportedApps.ById(Id);
		if (appDefinition != null)
		{
			return appDefinition;
		}
		if (string.IsNullOrWhiteSpace(ProgramName) || string.IsNullOrWhiteSpace(ExecutablePath))
		{
			return null;
		}
		return new AppDefinition(Id, ProgramName, Path.GetFileNameWithoutExtension(ExecutablePath), ProgramName.Substring(0, 1).ToUpperInvariant());
	}
}
