using System.Drawing;

namespace FusionAssist;

public class DismissalTracker
{
	private double outsideSince = -1.0;

	public void Reset()
	{
		outsideSince = -1.0;
	}

	public bool Expired(Point cursor, Point origin, double radius, double now, int delay)
	{
		double num = (double)cursor.X - (double)origin.X;
		double num2 = (double)cursor.Y - (double)origin.Y;
		if (num * num + num2 * num2 <= radius * radius)
		{
			Reset();
			return false;
		}
		if (outsideSince < 0.0)
		{
			outsideSince = now;
		}
		return (now - outsideSince) * 1000.0 >= (double)delay;
	}
}
