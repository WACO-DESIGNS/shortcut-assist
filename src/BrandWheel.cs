using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

public class BrandWheel : Control
{
	public BrandWheel()
	{
		DoubleBuffered = true;
		BackColor = UiPalette.Orange;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int num = Math.Min(base.Width / 2 - 8, base.Height - 8);
		HalfWheel halfWheel = new HalfWheel(7, num, (int)((double)num * 0.38));
		e.Graphics.TranslateTransform((float)(base.Width - halfWheel.Size.Width) / 2f, 4f);
		for (int i = 0; i < 7; i++)
		{
			using GraphicsPath path = halfWheel.Path(i);
			using SolidBrush brush = new SolidBrush((i == 2) ? Color.White : Color.FromArgb(35 + i * 4, 35 + i * 4, 35 + i * 4));
			e.Graphics.FillPath(brush, path);
		}
		using Font font = new Font("Segoe UI", 10f, FontStyle.Bold);
		using SolidBrush brush2 = new SolidBrush(UiPalette.Orange);
		e.Graphics.DrawString("F", font, brush2, halfWheel.Center.X - 6f, (float)halfWheel.Radius * 0.65f);
	}
}
