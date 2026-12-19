using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FusionAssist;

internal sealed class WheelLabelLayout
{
	internal readonly string Name;

	internal readonly string Shortcut;

	internal readonly float FontSize;

	internal readonly float KeySize;

	internal readonly float LineHeight;

	internal readonly string[] Lines;

	internal readonly PointF LabelTop;

	internal readonly RectangleF Keycap;

	private WheelLabelLayout(string name, string shortcut, float fontSize, float keySize, float lineHeight, string[] lines, PointF labelTop, RectangleF keycap)
	{
		Name = name;
		Shortcut = shortcut;
		FontSize = fontSize;
		KeySize = keySize;
		LineHeight = lineHeight;
		Lines = lines;
		LabelTop = labelTop;
		Keycap = keycap;
	}

	internal static WheelLabelLayout Fit(Graphics graphics, HalfWheel wheel, int index, GraphicsPath wedge, string name, string shortcut)
	{
		float num = wheel.Radius - wheel.InnerRadius;
		double num2 = (180.0 - ((double)index + 0.5) * 180.0 / (double)wheel.Count) * Math.PI / 180.0;
		double num3 = 2.0 * ((double)wheel.InnerRadius + (double)num * 0.59) * Math.Sin(Math.PI / (double)(2 * wheel.Count));
		int val = (int)Math.Round(Math.Min(27.0, Math.Min((double)num * 0.27, num3 * 0.25)));
		val = Math.Max(7, Math.Min(30, val));
		string text = name.Trim();
		if (text.Length > 120)
		{
			text = text.Substring(0, 119) + "…";
		}
		List<PointF> list = new List<PointF>();
		float[] array = new float[5] { 0.59f, 0.51f, 0.67f, 0.43f, 0.75f };
		foreach (float num4 in array)
		{
			float num5 = (float)wheel.InnerRadius + num * num4;
			list.Add(new PointF(wheel.Center.X + (float)Math.Cos(num2) * num5, wheel.Center.Y + (float)Math.Sin(num2) * num5));
		}
		using StringFormat format = new StringFormat(StringFormat.GenericTypographic)
		{
			FormatFlags = StringFormatFlags.NoWrap
		};
		for (int num6 = val; num6 >= 7; num6--)
		{
			WheelLabelLayout wheelLabelLayout = TryFit(graphics, wheel, wedge, list, name, shortcut, text, num6, format);
			if (wheelLabelLayout != null)
			{
				return wheelLabelLayout;
			}
		}
		for (int num7 = Math.Min(text.Length - 1, 28); num7 >= 3; num7--)
		{
			WheelLabelLayout wheelLabelLayout2 = TryFit(graphics, wheel, wedge, list, name, shortcut, text.Substring(0, num7).TrimEnd() + "…", 7, format);
			if (wheelLabelLayout2 != null)
			{
				return wheelLabelLayout2;
			}
		}
		return TryFit(graphics, wheel, wedge, list, name, shortcut, "", 7, format);
	}

	private static WheelLabelLayout TryFit(Graphics g, HalfWheel wheel, GraphicsPath wedge, List<PointF> centers, string name, string shortcut, string title, int size, StringFormat format)
	{
		float num = Math.Max(5f, Math.Min((float)size * 0.72f, (float)(wheel.Radius - wheel.InnerRadius) * 1.25f / (float)Math.Max(1, shortcut.Length)));
		using (Font font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
		{
			using Font font2 = new Font("Segoe UI", num, FontStyle.Bold, GraphicsUnit.Pixel);
			float num2 = (float)Math.Ceiling(font.GetHeight(g));
			float num3 = ((shortcut.Length == 0) ? 0f : ((float)Math.Ceiling(font2.GetHeight(g)) + 4f));
			float num4 = ((shortcut.Length == 0) ? 0f : Math.Max(num3, g.MeasureString(shortcut, font2, PointF.Empty, format).Width + 7f));
			float num5 = ((num3 == 0f || title.Length == 0) ? 0f : Math.Max(2f, (float)size * 0.18f));
			foreach (string[] item in LineOptions(title))
			{
				float[] array = new float[item.Length];
				for (int i = 0; i < item.Length; i++)
				{
					array[i] = g.MeasureString(item[i], font, PointF.Empty, format).Width;
				}
				float num6 = num2 * (float)item.Length + num5 + num3;
				foreach (PointF center in centers)
				{
					float num7 = center.Y - num6 / 2f;
					RectangleF rectangleF = new RectangleF(center.X - num4 / 2f, num7 + (float)item.Length * num2 + num5, num4, num3);
					if (num3 > 0f && !Fits(wheel, wedge, rectangleF))
					{
						continue;
					}
					bool flag = true;
					for (int j = 0; j < array.Length; j++)
					{
						if (!flag)
						{
							break;
						}
						flag = Fits(wheel, wedge, new RectangleF(center.X - array[j] / 2f, num7 + (float)j * num2, array[j], num2));
					}
					if (flag)
					{
						return new WheelLabelLayout(name, shortcut, size, num, num2, item, new PointF(center.X, num7), rectangleF);
					}
				}
			}
		}
		return null;
	}

	private static IEnumerable<string[]> LineOptions(string title)
	{
		if (title.Length == 0)
		{
			yield return new string[0];
			yield break;
		}
		yield return new string[1] { title };
		string[] words = title.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 1; i < words.Length; i++)
		{
			if (!(words[i] == "/"))
			{
				yield return new string[2]
				{
					string.Join(" ", words, 0, i),
					string.Join(" ", words, i, words.Length - i)
				};
			}
		}
	}

	private static bool Fits(HalfWheel wheel, GraphicsPath wedge, RectangleF box)
	{
		box.Inflate(2f, 1.5f);
		if (!wedge.IsVisible(box.Left, box.Top) || !wedge.IsVisible(box.Right, box.Top) || !wedge.IsVisible(box.Left, box.Bottom) || !wedge.IsVisible(box.Right, box.Bottom))
		{
			return false;
		}
		float num = Math.Max(box.Left, Math.Min(box.Right, wheel.Center.X)) - wheel.Center.X;
		float num2 = Math.Max(box.Top, Math.Min(box.Bottom, wheel.Center.Y)) - wheel.Center.Y;
		return num * num + num2 * num2 >= (float)(wheel.InnerRadius * wheel.InnerRadius);
	}
}
