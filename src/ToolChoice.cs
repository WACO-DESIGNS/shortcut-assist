namespace FusionAssist;

internal sealed class ToolChoice
{
	internal readonly string Id;

	internal readonly string Label;

	internal readonly string Shortcut;

	internal string PresetKey => PresetIdentity(Label, Shortcut);

	internal ToolChoice(string id, string label, string shortcut)
	{
		Id = id;
		Label = label;
		Shortcut = shortcut;
	}

	internal static string PresetIdentity(string label, string shortcut)
	{
		return label + "\u001f" + shortcut;
	}

	public override string ToString()
	{
		return Label + "  ·  " + Shortcut;
	}
}
