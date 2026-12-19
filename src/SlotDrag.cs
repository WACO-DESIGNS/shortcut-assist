namespace FusionAssist;

internal sealed class SlotDrag
{
	internal readonly Settings Profile;

	internal readonly ToolChoice Choice;

	internal readonly int SourceSlot;

	internal SlotDrag(Settings profile, ToolChoice choice, int sourceSlot = -1)
	{
		Profile = profile;
		Choice = choice;
		SourceSlot = sourceSlot;
	}
}
