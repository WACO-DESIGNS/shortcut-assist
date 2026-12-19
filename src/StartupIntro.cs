using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class StartupIntro : Form
{
	private static readonly Color Background = Color.FromArgb(70, 73, 78);

	private readonly Timer timer = new Timer
	{
		Interval = 15
	};

	private readonly Stopwatch clock = new Stopwatch();

	private bool fading;

	private bool finished;

	internal event Action FadeStarted;

	internal event Action Finished;

	internal StartupIntro(Rectangle bounds)
	{
		Text = "Shortcut Assist  /  v1.6";
		base.FormBorderStyle = FormBorderStyle.None;
		base.AllowTransparency = true;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		base.StartPosition = FormStartPosition.Manual;
		base.Bounds = bounds;
		BackColor = Background;
		DoubleBuffered = true;
		Timer obj = timer;
		EventHandler value = delegate
		{
			Advance(clock.Elapsed.TotalSeconds);
		};
		obj.Tick += value;
		base.Shown += delegate
		{
			clock.Start();
			timer.Start();
		};
	}

	private void Advance(double elapsed)
	{
		if (finished)
		{
			return;
		}
		if (elapsed < 1.45)
		{
			Invalidate();
			return;
		}
		if (!fading)
		{
			fading = true;
			if (this.FadeStarted != null)
			{
				this.FadeStarted();
			}
		}
		base.Opacity = IntroMotion.Opacity(elapsed);
		if (!(elapsed < 2.0))
		{
			finished = true;
			timer.Stop();
			if (this.Finished != null)
			{
				this.Finished();
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		double totalSeconds = clock.Elapsed.TotalSeconds;
		int y = (base.ClientSize.Height - 200 - 52) / 2;
		Rectangle bounds = new Rectangle((base.ClientSize.Width - 200) / 2, y, 200, 200);
		AppAssets.DrawFace(e.Graphics, bounds, UiPalette.Orange, Background, IntroMotion.Winking(totalSeconds));
		using Font font = new Font("Segoe UI", 26f, FontStyle.Bold);
		using SolidBrush brush = new SolidBrush(Color.White);
		using StringFormat format = new StringFormat
		{
			Alignment = StringAlignment.Center,
			LineAlignment = StringAlignment.Center
		};
		e.Graphics.DrawString("Shortcut Assist", font, brush, new RectangleF(0f, bounds.Bottom, base.ClientSize.Width, 52f), format);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			timer.Dispose();
		}
		base.Dispose(disposing);
	}
}
