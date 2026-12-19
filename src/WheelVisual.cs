using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FusionAssist;

internal static class WheelVisual
{
	private static readonly Color[] dark = new Color[7]
	{
		Color.FromArgb(20, 23, 28),
		Color.FromArgb(29, 34, 41),
		Color.FromArgb(35, 41, 48),
		Color.FromArgb(65, 73, 84),
		Color.FromArgb(246, 247, 249),
		Color.FromArgb(176, 184, 195),
		Color.FromArgb(123, 133, 145)
	};

	private static readonly Color[] light = new Color[7]
	{
		Color.FromArgb(236, 239, 243),
		Color.White,
		Color.FromArgb(247, 248, 250),
		Color.FromArgb(201, 207, 216),
		Color.FromArgb(25, 32, 42),
		Color.FromArgb(82, 93, 108),
		Color.FromArgb(112, 125, 143)
	};

	internal static bool Light { get; set; }

	private static Color[] Colors
	{
		get
		{
			if (!Light)
			{
				return dark;
			}
			return light;
		}
	}

	internal static Color Background => Colors[0];

	internal static Color Surface => Colors[1];

	internal static Color Raised => Colors[2];

	internal static Color Line => Colors[3];

	internal static Color Ink => Colors[4];

	internal static Color Muted => Colors[5];

	internal static Color Edge => Colors[6];

	internal static void Recolor(Control root)
	{
		Color[] array = (Light ? dark : light);
		int num = Array.IndexOf(array, root.BackColor);
		int num2 = Array.IndexOf(array, root.ForeColor);
		if (num >= 0)
		{
			root.BackColor = Colors[num];
		}
		if (num2 >= 0)
		{
			root.ForeColor = Colors[num2];
		}
		if (root is Form && root.IsHandleCreated)
		{
			Native.TitleTheme(root.Handle, Light ? "Light" : "Dark");
		}
		foreach (Control control in root.Controls)
		{
			Recolor(control);
		}
		root.Invalidate();
	}

	internal static Color AccentText(Color accent)
	{
		if (!Light)
		{
			return accent;
		}
		return Tint(accent, Ink, 0.49f);
	}

	internal static Color Tint(Color background, Color accent, float ratio)
	{
		return Color.FromArgb((int)((float)(int)background.R + (float)(accent.R - background.R) * ratio), (int)((float)(int)background.G + (float)(accent.G - background.G) * ratio), (int)((float)(int)background.B + (float)(accent.B - background.B) * ratio));
	}

	internal static void Box(Graphics g, RectangleF r, Color fill, Color outline, float radius = 8f, float stroke = 1f)
	{
		if (r.Width <= 1f || r.Height <= 1f)
		{
			return;
		}
		float num = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
		using GraphicsPath graphicsPath = new GraphicsPath();
		using SolidBrush brush = new SolidBrush(fill);
		using Pen pen = new Pen(outline, stroke);
		graphicsPath.AddArc(r.Left, r.Top, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Top, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.Left, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		g.FillPath(brush, graphicsPath);
		g.DrawPath(pen, graphicsPath);
	}

	internal static Rectangle Keycap(Graphics g, string text, Font font, Color accent, Rectangle area)
	{
		int num = Math.Min(area.Width, Math.Max(area.Height, TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding).Width + 14));
		Rectangle rectangle = new Rectangle(area.X + (area.Width - num) / 2, area.Y, num, area.Height);
		Box(g, new RectangleF((float)rectangle.X + 0.5f, (float)rectangle.Y + 0.5f, rectangle.Width - 1, rectangle.Height - 1), Background, Edge, 5f);
		TextRenderer.DrawText(g, text, font, rectangle, accent, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
		return rectangle;
	}

	internal static void Draw(Graphics g, HalfWheel wheel, List<Tool> tools, string appId, int selected, bool editor)
	{
		g.SmoothingMode = (editor ? SmoothingMode.AntiAlias : SmoothingMode.None);
		Color color = UiPalette.ForApp(appId);
		Color raised = Raised;
		Color ink = Ink;
		Color accent = AccentText(color);
		for (int i = 0; i < tools.Count; i++)
		{
			if (!tools[i].Enabled && !editor)
			{
				continue;
			}
			GraphicsState gstate = g.Save();
			using (GraphicsPath path = wheel.Path(i))
			{
				using SolidBrush brush = new SolidBrush((i == selected) ? Tint(raised, color, 0.16f) : raised);
				using Pen pen = new Pen((i == selected) ? color : Edge, (i == selected) ? 2.5f : (editor ? 1.5f : 1f));
				g.FillPath(brush, path);
				g.DrawPath(pen, path);
				g.SetClip(path, CombineMode.Intersect);
				DrawLabel(g, wheel, i, path, tools[i], ink, accent);
			}
			g.Restore(gstate);
		}
	}

	private static void DrawLabel(Graphics g, HalfWheel wheel, int index, GraphicsPath path, Tool tool, Color ink, Color accent)
	{
		string text = (tool.Enabled ? (tool.Label ?? "") : "+");
		string text2 = (tool.Enabled ? (ShortcutSequence.Badge(tool.Shortcut) ?? "") : "");
		g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		WheelLabelLayout wheelLabelLayout = wheel.Labels[index];
		if (wheelLabelLayout == null || wheelLabelLayout.Name != text || wheelLabelLayout.Shortcut != text2)
		{
			wheelLabelLayout = WheelLabelLayout.Fit(g, wheel, index, path, text, text2);
			wheel.Labels[index] = wheelLabelLayout;
		}
		if (wheelLabelLayout == null)
		{
			return;
		}
		using StringFormat stringFormat = new StringFormat(StringFormat.GenericTypographic)
		{
			Alignment = StringAlignment.Center,
			FormatFlags = StringFormatFlags.NoWrap
		};
		using Font font = new Font("Segoe UI", wheelLabelLayout.FontSize, FontStyle.Bold, GraphicsUnit.Pixel);
		using SolidBrush brush = new SolidBrush(ink);
		for (int i = 0; i < wheelLabelLayout.Lines.Length; i++)
		{
			g.DrawString(wheelLabelLayout.Lines[i], font, brush, new PointF(wheelLabelLayout.LabelTop.X, wheelLabelLayout.LabelTop.Y + (float)i * wheelLabelLayout.LineHeight), stringFormat);
		}
		if (wheelLabelLayout.Keycap.IsEmpty)
		{
			return;
		}
		Box(g, wheelLabelLayout.Keycap, Background, Edge, 4f);
		stringFormat.LineAlignment = StringAlignment.Center;
		using Font font2 = new Font("Segoe UI", wheelLabelLayout.KeySize, FontStyle.Bold, GraphicsUnit.Pixel);
		using SolidBrush brush2 = new SolidBrush(accent);
		g.DrawString(text2, font2, brush2, wheelLabelLayout.Keycap, stringFormat);
	}
}
