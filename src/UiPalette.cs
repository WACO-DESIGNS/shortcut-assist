using System;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

public class UiPalette
{
	public bool Dark;

	public Color Background;

	public Color Surface;

	public Color Input;

	public Color Ink;

	public Color Muted;

	public Color Line;

	public Color Canvas;

	public Color AccentText;

	public Color Accent;

	public static readonly Color Orange = Color.FromArgb(255, 122, 24);

	public static Color ForApp(string id)
	{
		return id switch
		{
			"solidworks" => Color.FromArgb(239, 83, 80), 
			"photoshop" => Color.FromArgb(66, 165, 245), 
			"illustrator" => Color.FromArgb(255, 154, 0), 
			_ => Orange, 
		};
	}

	public static Color OnAccent(Color color)
	{
		if (!((double)color.GetBrightness() > 0.4))
		{
			return Color.White;
		}
		return Color.FromArgb(25, 25, 25);
	}

	public static UiPalette For(string mode, string appId = null)
	{
		bool flag = !string.Equals(mode, "Light", StringComparison.OrdinalIgnoreCase);
		Color color = ForApp(appId);
		Color accentText = (flag ? color : ControlPaint.Dark(color, 0.25f));
		return new UiPalette
		{
			Dark = flag,
			Background = (flag ? Color.FromArgb(29, 30, 32) : Color.FromArgb(240, 241, 243)),
			Surface = (flag ? Color.FromArgb(39, 40, 43) : Color.White),
			Input = (flag ? Color.FromArgb(53, 55, 59) : Color.FromArgb(244, 245, 247)),
			Ink = (flag ? Color.FromArgb(242, 243, 245) : Color.FromArgb(32, 34, 38)),
			Muted = (flag ? Color.FromArgb(164, 169, 178) : Color.FromArgb(103, 109, 120)),
			Line = (flag ? Color.FromArgb(65, 68, 74) : Color.FromArgb(217, 221, 227)),
			Canvas = (flag ? Color.FromArgb(23, 24, 26) : Color.FromArgb(231, 234, 238)),
			Accent = color,
			AccentText = accentText
		};
	}
}
