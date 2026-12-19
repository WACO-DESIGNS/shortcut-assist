using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class WheelButton : Button
{
	internal string Badge;

	internal Image ProgramImage;

	internal Color Accent = UiPalette.Orange;

	internal bool SelectedAccent;

	internal bool PowerIcon;

	internal bool NeedsAttention;

	private bool over;

	internal WheelButton(string text)
	{
		Text = text;
		Font = new Font("Segoe UI", 10f, FontStyle.Bold);
		ForeColor = WheelVisual.Ink;
		base.FlatStyle = FlatStyle.Flat;
		base.UseVisualStyleBackColor = false;
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		base.OnMouseEnter(e);
		over = true;
		Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		over = false;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear((base.Parent == null) ? WheelVisual.Background : base.Parent.BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float num = (NeedsAttention ? ((float)(0.5 - 0.5 * Math.Cos(Store.Now * 2.0 * Math.PI / 2.6))) : 0f);
		Color color = (SelectedAccent ? WheelVisual.Tint(WheelVisual.Raised, Accent, 0.14f) : ((over && base.Enabled) ? WheelVisual.Tint(WheelVisual.Raised, WheelVisual.Ink, 0.06f) : WheelVisual.Raised));
		Color color2 = (SelectedAccent ? Accent : (Focused ? WheelVisual.Edge : WheelVisual.Line));
		if (NeedsAttention)
		{
			color = WheelVisual.Tint(color, Accent, 0.06f + num * 0.15f);
			color2 = WheelVisual.Tint(color2, Accent, 0.38f + num * 0.62f);
		}
		WheelVisual.Box(graphics, new RectangleF(1f, 1f, base.Width - 2, base.Height - 2), color, color2, 8f, (!SelectedAccent && !NeedsAttention) ? 1 : 2);
		int num2 = 2;
		if (PowerIcon)
		{
			int num3 = (base.Height - 18) / 2;
			using (Pen pen = new Pen(Accent, 2.2f)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			})
			{
				graphics.DrawArc(pen, 16, num3 + 2, 16, 16, -53, 286);
				graphics.DrawLine(pen, 24, num3, 24, num3 + 8);
			}
			num2 = 37;
		}
		if (Badge != null)
		{
			Rectangle rectangle = new Rectangle(8, (base.Height - 23) / 2, 24, 23);
			if (ProgramImage != null)
			{
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				graphics.DrawImage(ProgramImage, new Rectangle(rectangle.Left, rectangle.Top, 23, 23));
			}
			else
			{
				WheelVisual.Box(graphics, rectangle, WheelVisual.Tint(WheelVisual.Background, Accent, 0.21f), WheelVisual.Tint(WheelVisual.Background, Accent, 0.38f), 5f);
				TextRenderer.DrawText(graphics, Badge, Font, rectangle, WheelVisual.AccentText(Accent), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
			}
			num2 = 39;
		}
		TextRenderer.DrawText(graphics, Text, Font, new Rectangle(num2, 0, Math.Max(1, base.Width - num2 - 4), base.Height), base.Enabled ? ForeColor : WheelVisual.Muted, (TextFormatFlags)(0x10008824 | ((Badge == null) ? 1 : 0)));
	}
}
