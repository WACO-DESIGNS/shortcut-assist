using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

public class BrandMark : Control
{
	private readonly Timer winkTimer = new Timer();

	public Color Tint = Color.FromArgb(54, 56, 59);

	public bool IsWinking { get; private set; }

	public BrandMark()
	{
		SetStyle(ControlStyles.StandardDoubleClick, value: false);
		DoubleBuffered = true;
		BackColor = UiPalette.Orange;
		Cursor = Cursors.Hand;
		base.TabStop = true;
		base.AccessibleName = "Shortcut Assist mascot. Click to wink.";
		winkTimer.Interval = 380;
		Timer timer = winkTimer;
		EventHandler value = delegate
		{
			winkTimer.Stop();
			IsWinking = false;
			Invalidate();
		};
		timer.Tick += value;
	}

	public void Wink()
	{
		IsWinking = true;
		winkTimer.Stop();
		winkTimer.Start();
		Invalidate();
	}

	protected override void OnClick(EventArgs e)
	{
		base.OnClick(e);
		Wink();
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
		{
			OnClick(EventArgs.Empty);
			e.Handled = true;
		}
		base.OnKeyDown(e);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			winkTimer.Dispose();
		}
		base.Dispose(disposing);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (AppAssets.MarkImage != null)
		{
			int num = Math.Min(base.Width, base.Height) - 8;
			int x = (base.Width - num) / 2;
			int y = (base.Height - num) / 2;
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			AppAssets.DrawFace(e.Graphics, new Rectangle(x, y, num, num), Tint, BackColor, IsWinking);
		}
	}
}
