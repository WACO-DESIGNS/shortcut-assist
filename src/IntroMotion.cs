using System;

namespace FusionAssist;

internal static class IntroMotion
{
	internal const double FadeStart = 1.45;

	internal const double Duration = 2.0;

	internal static bool Winking(double elapsed)
	{
		if (elapsed >= 0.55)
		{
			return elapsed < 1.05;
		}
		return false;
	}

	internal static double Opacity(double elapsed)
	{
		double num = Math.Max(0.0, Math.Min(1.0, (elapsed - 1.45) / 0.55));
		return 1.0 - num * num * (3.0 - 2.0 * num);
	}
}
