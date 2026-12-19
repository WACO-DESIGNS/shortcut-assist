using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

public class ThemeSwitch : Control
{
	public bool Dark;

	public Color Accent;

	public ThemeSwitch()
	{
		DoubleBuffered = true;
		Cursor = Cursors.Hand;
		base.TabStop = true;
		base.AccessibleRole = AccessibleRole.CheckButton;
		base.AccessibleName = "Dark mode";
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
		{
			OnClick(EventArgs.Empty);
			e.Handled = true;
			e.SuppressKeyPress = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int num = base.Width - 56;
		int num2 = (base.Height - 26) / 2;
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddArc(num, num2, 26, 26, 90f, 180f);
			graphicsPath.AddArc(num + 28, num2, 26, 26, 270f, 180f);
			graphicsPath.CloseFigure();
			using SolidBrush brush = new SolidBrush(Dark ? Accent : Color.FromArgb(156, 163, 175));
			graphics.FillPath(brush, graphicsPath);
		}
		using (SolidBrush brush2 = new SolidBrush(Color.White))
		{
			graphics.FillEllipse(brush2, Dark ? (num + 30) : (num + 4), num2 + 4, 18, 18);
		}
		using (Font font = new Font("Segoe UI", 8f, FontStyle.Bold))
		{
			using SolidBrush brush3 = new SolidBrush(ForeColor);
			graphics.DrawString(Dark ? "DARK" : "LIGHT", font, brush3, new RectangleF(0f, 0f, num - 7, base.Height), new StringFormat
			{
				Alignment = StringAlignment.Far,
				LineAlignment = StringAlignment.Center
			});
		}
		if (Focused)
		{
			ControlPaint.DrawFocusRectangle(graphics, base.ClientRectangle, ForeColor, BackColor);
		}
	}
}
