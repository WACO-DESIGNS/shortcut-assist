using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class SurfacePanel : Panel
{
	internal SurfacePanel()
	{
		DoubleBuffered = true;
		BackColor = WheelVisual.Surface;
		base.ResizeRedraw = true;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		e.Graphics.Clear((base.Parent == null) ? WheelVisual.Background : base.Parent.BackColor);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		WheelVisual.Box(e.Graphics, new RectangleF(0.5f, 0.5f, base.Width - 1, base.Height - 1), BackColor, WheelVisual.Line, 11f);
	}
}
