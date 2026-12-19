using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace FusionAssist;

public static class AppAssets
{
	public static readonly Bitmap MarkImage = LoadMark();

	public static readonly Icon AppIcon = LoadIcon();

	public static bool HasResources
	{
		get
		{
			if (MarkImage != null)
			{
				return Array.IndexOf(Assembly.GetExecutingAssembly().GetManifestResourceNames(), "FusionAssist.AppIcon.ico") >= 0;
			}
			return false;
		}
	}

	private static Bitmap LoadMark()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FusionAssist.BrandMark.png");
		if (stream == null)
		{
			return null;
		}
		using Bitmap original = new Bitmap(stream);
		return new Bitmap(original);
	}

	private static Icon LoadIcon()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FusionAssist.AppIcon.ico");
		if (stream == null)
		{
			return (Icon)SystemIcons.Application.Clone();
		}
		try
		{
			using Icon icon = new Icon(stream, new Size(32, 32));
			return (Icon)icon.Clone();
		}
		catch (ArgumentException)
		{
			// Runtimes that cannot decode PNG-compressed icon frames (such as Mono) get the default icon.
			return (Icon)SystemIcons.Application.Clone();
		}
	}

	public static void DrawMark(Graphics g, Rectangle bounds, Color tint)
	{
		if (MarkImage == null)
		{
			return;
		}
		using ImageAttributes imageAttributes = new ImageAttributes();
		float[][] array = new float[5][];
		float[] array2 = new float[5];
		array[0] = array2;
		float[] array3 = new float[5];
		array[1] = array3;
		float[] array4 = new float[5];
		array[2] = array4;
		array[3] = new float[5] { 0f, 0f, 0f, 1f, 0f };
		array[4] = new float[5]
		{
			(float)(int)tint.R / 255f,
			(float)(int)tint.G / 255f,
			(float)(int)tint.B / 255f,
			0f,
			1f
		};
		ColorMatrix colorMatrix = new ColorMatrix(array);
		imageAttributes.SetColorMatrix(colorMatrix);
		g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		g.DrawImage(MarkImage, bounds, 0, 0, MarkImage.Width, MarkImage.Height, GraphicsUnit.Pixel, imageAttributes);
	}

	public static Icon StatusIcon(Color status)
	{
		using Bitmap bitmap = new Bitmap(32, 32);
		using Graphics graphics = Graphics.FromImage(bitmap);
		graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (MarkImage != null)
		{
			graphics.DrawImage(MarkImage, 0, 0, 32, 32);
		}
		else
		{
			graphics.DrawIcon(AppIcon, new Rectangle(0, 0, 32, 32));
		}
		using (SolidBrush brush = new SolidBrush(status))
		{
			graphics.FillEllipse(brush, 21, 21, 10, 10);
		}
		using (Pen pen = new Pen(Color.White, 1f))
		{
			graphics.DrawEllipse(pen, 21, 21, 10, 10);
		}
		IntPtr hicon = bitmap.GetHicon();
		Icon result = (Icon)Icon.FromHandle(hicon).Clone();
		Native.DestroyIcon(hicon);
		return result;
	}

	public static void DrawFace(Graphics g, Rectangle bounds, Color tint, Color background, bool wink)
	{
		DrawMark(g, bounds, tint);
		if (!wink)
		{
			return;
		}
		g.SmoothingMode = SmoothingMode.AntiAlias;
		float num = bounds.X;
		float num2 = bounds.Y;
		float num3 = bounds.Width;
		using (SolidBrush brush = new SolidBrush(background))
		{
			g.FillRectangle(brush, num + num3 * 0.53f, num2 + num3 * 0.34f, num3 * 0.17f, num3 * 0.32f);
		}
		using Pen pen = new Pen(tint, Math.Max(2f, num3 * 0.035f))
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		g.DrawArc(pen, num + num3 * 0.563f, num2 + num3 * 0.46f, num3 * 0.115f, num3 * 0.055f, 0f, 180f);
	}
}
