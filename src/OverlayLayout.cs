using System;
using System.Drawing;

namespace FusionAssist;

public static class OverlayLayout
{
	public static Point DesktopHud(Rectangle workArea, Size size, string anchor)
	{
		return new Point((anchor == "Bottom left") ? (workArea.Left + 12) : Math.Max(workArea.Left, workArea.Right - size.Width - 12), Math.Max(workArea.Top, workArea.Bottom - size.Height - 10));
	}

	private static double Unit(double value)
	{
		if (!double.IsNaN(value) && !double.IsInfinity(value))
		{
			return Math.Max(0.0, Math.Min(1.0, value));
		}
		return 0.0;
	}

	public static Point HudPoint(Rectangle bounds, Size size, HudPlacement placement)
	{
		int num = Math.Max(0, bounds.Width - size.Width);
		int num2 = Math.Max(0, bounds.Height - size.Height);
		return new Point(bounds.Left + (int)Math.Round((double)num * Unit(placement.X)), bounds.Top + (int)Math.Round((double)num2 * Unit(placement.Y)));
	}

	public static HudPlacement HudPosition(Rectangle bounds, Size size, Point location)
	{
		return new HudPlacement
		{
			X = Unit((double)(location.X - bounds.Left) / (double)Math.Max(1, bounds.Width - size.Width)),
			Y = Unit((double)(location.Y - bounds.Top) / (double)Math.Max(1, bounds.Height - size.Height))
		};
	}

	public static Point? Below(Rectangle bounds, Size size, Point cursor)
	{
		if (size.Width > bounds.Width || cursor.Y + 12 + size.Height > bounds.Bottom)
		{
			return null;
		}
		return new Point(Math.Max(bounds.Left, Math.Min(bounds.Right - size.Width, cursor.X - size.Width / 2)), Math.Max(bounds.Top, cursor.Y + 12));
	}
}
