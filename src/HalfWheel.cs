using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FusionAssist;

public class HalfWheel
{
	public int Count;

	public int Radius;

	public int InnerRadius;

	public double Gap;

	public Size Size;

	public PointF Center;

	internal readonly WheelLabelLayout[] Labels;

	public HalfWheel(int count, int radius, int innerRadius = -1)
	{
		Count = Math.Max(1, Math.Min(12, count));
		Radius = Math.Max(80, radius);
		InnerRadius = ((innerRadius < 0) ? ((int)Math.Round((double)Radius * 53.0 / 190.0)) : Math.Max(0, Math.Min(Radius - 15, innerRadius)));
		Labels = new WheelLabelLayout[Count];
		Gap = Math.Min(1.2, 180.0 / (double)Count * 0.08);
		Size = new Size(Radius * 2 + 4, Radius + 4);
		Center = new PointF(Radius + 2, 2f);
	}

	public GraphicsPath Path(int index)
	{
		double num = 180.0 / (double)Count;
		float num2 = (float)(180.0 - (double)(index + 1) * num + Gap / 2.0);
		float num3 = (float)(num - Gap);
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(Center.X - (float)Radius, Center.Y - (float)Radius, Radius * 2, Radius * 2, num2, num3);
		if (InnerRadius > 0)
		{
			graphicsPath.AddArc(Center.X - (float)InnerRadius, Center.Y - (float)InnerRadius, InnerRadius * 2, InnerRadius * 2, num2 + num3, 0f - num3);
		}
		else
		{
			graphicsPath.AddLine(graphicsPath.GetLastPoint(), Center);
		}
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public int Hit(Point point)
	{
		double num = (float)point.X - Center.X;
		double num2 = (float)point.Y - Center.Y;
		double num3 = Math.Sqrt(num * num + num2 * num2);
		if (num2 < 0.0 || num3 <= (double)InnerRadius || num3 >= (double)Radius)
		{
			return -1;
		}
		double num4 = Math.Atan2(num2, num) * 180.0 / Math.PI;
		double num5 = 180.0 / (double)Count;
		int num6 = (int)(num4 / num5);
		if (num6 >= Count)
		{
			return -1;
		}
		double num7 = num4 - (double)num6 * num5;
		if (num7 < Gap / 2.0 || num7 > num5 - Gap / 2.0)
		{
			return -1;
		}
		return Count - 1 - num6;
	}
}
