namespace FusionAssist;

public class HudPlacement
{
	public double X { get; set; }

	public double Y { get; set; }

	public string Anchor { get; set; }

	public HudPlacement()
	{
		X = 0.0;
		Y = 1.0;
		Anchor = "Bottom right";
	}
}
