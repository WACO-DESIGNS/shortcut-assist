using System;

namespace FusionAssist;

public class SharedWheel
{
	public int Count;

	public int Radius;

	public static SharedWheel From(Settings settings)
	{
		return new SharedWheel
		{
			Count = settings.Count,
			Radius = settings.Radius
		};
	}

	public void Apply(Settings settings)
	{
		settings.Radius = Math.Max(80, Math.Min(400, Radius));
	}
}
