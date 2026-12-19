using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

public class AccentButton : Button
{
	private bool over;

	public Color? IndicatorColor { get; set; }

	public AccentButton()
	{
		base.FlatStyle = FlatStyle.Flat;
		base.FlatAppearance.BorderSize = 0;
		base.UseVisualStyleBackColor = false;
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		if (base.Width < 2 || base.Height < 2)
		{
			return;
		}
		using GraphicsPath path = Outline();
		Region region = base.Region;
		base.Region = new Region(path);
		region?.Dispose();
	}

	private GraphicsPath Outline()
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = Math.Min(16, Math.Max(4, base.Height / 2));
		Rectangle rectangle = new Rectangle(0, 0, base.Width - 1, base.Height - 1);
		graphicsPath.AddArc(rectangle.Left, rectangle.Top, num, num, 180f, 90f);
		graphicsPath.AddArc(rectangle.Right - num, rectangle.Top, num, num, 270f, 90f);
		graphicsPath.AddArc(rectangle.Right - num, rectangle.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rectangle.Left, rectangle.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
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

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		e.Graphics.Clear((base.Parent == null) ? BackColor : base.Parent.BackColor);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear((base.Parent == null) ? SystemColors.Control : base.Parent.BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (GraphicsPath path = Outline())
		{
			using (SolidBrush brush = new SolidBrush(over ? ControlPaint.Light(BackColor, 0.1f) : BackColor))
			{
				graphics.FillPath(brush, path);
			}
			if (Focused)
			{
				using Pen pen = new Pen(ForeColor, 1f)
				{
					DashStyle = DashStyle.Dot
				};
				graphics.DrawPath(pen, path);
			}
		}
		StringFormat format = new StringFormat
		{
			Alignment = ((TextAlign != ContentAlignment.MiddleLeft) ? StringAlignment.Center : StringAlignment.Near),
			LineAlignment = StringAlignment.Center,
			Trimming = StringTrimming.EllipsisCharacter,
			FormatFlags = StringFormatFlags.NoWrap
		};
		using (SolidBrush brush2 = new SolidBrush(base.Enabled ? ForeColor : Color.Gray))
		{
			graphics.DrawString(Text, Font, brush2, new RectangleF((TextAlign == ContentAlignment.MiddleLeft) ? 15 : 4, 1f, base.Width - ((TextAlign == ContentAlignment.MiddleLeft) ? 20 : 8), base.Height - 2), format);
		}
		if (IndicatorColor.HasValue)
		{
			using (Pen pen2 = new Pen(IndicatorColor.Value, 2f))
			{
				graphics.DrawLine(pen2, 10, base.Height - 3, base.Width - 10, base.Height - 3);
			}
		}
	}
}
