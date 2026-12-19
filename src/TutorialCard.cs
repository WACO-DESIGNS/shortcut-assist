using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class TutorialCard : Panel
{
	internal TutorialCard()
	{
		BackColor = WheelVisual.Surface;
		DoubleBuffered = true;
		base.ResizeRedraw = true;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(UiPalette.Orange, 2f);
		e.Graphics.DrawRectangle(pen, 1, 1, base.Width - 2, base.Height - 2);
	}
}
