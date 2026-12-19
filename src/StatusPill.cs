using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

/// <summary>Rounded header badge that shows whether the wheel is active, waiting for a program, or off.</summary>
internal sealed class StatusPill : Control
{
	internal enum State
	{
		Inactive,
		Waiting,
		Active
	}

	private static readonly Color Green = Color.FromArgb(76, 208, 125);

	private static readonly Color Amber = Color.FromArgb(232, 176, 44);

	private static readonly Color Red = Color.FromArgb(232, 96, 86);

	private State state = State.Waiting;

	internal StatusPill()
	{
		Font = new Font("Segoe UI", 9f, FontStyle.Bold);
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
		TabStop = false;
	}

	internal int PreferredWidth => TextRenderer.MeasureText(Text, Font).Width + 36;

	internal void SetState(State next, string text)
	{
		if (state == next && Text == text)
		{
			return;
		}
		state = next;
		Text = text;
		AccessibleName = text;
		Invalidate();
	}

	private Color Dot => state switch
	{
		State.Active => Green,
		State.Inactive => Red,
		_ => Amber,
	};

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear((Parent == null) ? WheelVisual.Background : Parent.BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Color dot = Dot;
		Color fill = WheelVisual.Tint(WheelVisual.Background, dot, WheelVisual.Light ? 0.14f : 0.12f);
		WheelVisual.Box(graphics, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), fill, fill, (Height - 1) / 2f);
		using (SolidBrush brush = new SolidBrush(dot))
		{
			graphics.FillEllipse(brush, 13, (Height - 8) / 2, 8, 8);
		}
		TextRenderer.DrawText(graphics, Text, Font, new Rectangle(27, 0, Width - 31, Height), WheelVisual.AccentText(dot), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
	}
}
