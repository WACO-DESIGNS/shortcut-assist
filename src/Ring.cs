using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace FusionAssist;

public class Ring : Form
{
	private readonly MainForm owner;

	private List<Tool> tools = new List<Tool>();

	private HalfWheel wheel;

	private readonly ToolTip hint = new ToolTip();

	private int hover = -1;

	public double Opened;

	private readonly DismissalTracker dismissal = new DismissalTracker();

	private Point origin;

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217856;
			return createParams;
		}
	}

	public Ring(MainForm parent)
	{
		owner = parent;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		BackColor = Color.Magenta;
		base.TransparencyKey = Color.Magenta;
		DoubleBuffered = true;
		Cursor = Cursors.Hand;
		FormClosedEventHandler value = delegate
		{
			hint.Dispose();
		};
		base.FormClosed += value;
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 33)
		{
			m.Result = (IntPtr)3;
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	public bool Open(List<Tool> tools, int x, int y, int radius)
	{
		if (!owner.Allowed())
		{
			return false;
		}
		Rectangle rectangle = owner.OverlayBounds();
		rectangle.Inflate(-8, -8);
		Point? point = null;
		for (int num = radius; num >= 80; num -= 10)
		{
			Prepare(tools, num);
			int num2 = Math.Max(rectangle.Top, y - (int)wheel.Center.Y);
			if (base.Size.Width <= rectangle.Width && num2 + base.Height <= rectangle.Bottom)
			{
				point = new Point(Math.Max(rectangle.Left, Math.Min(rectangle.Right - base.Width, x - (int)wheel.Center.X)), num2);
				break;
			}
		}
		if (!point.HasValue)
		{
			return false;
		}
		base.Location = point.Value;
		origin = new Point(x, y);
		dismissal.Reset();
		Opened = Store.Now;
		Show();
		Invalidate();
		return true;
	}

	public void Prepare(List<Tool> tools, int radius)
	{
		this.tools = tools.Take(12).ToList();
		wheel = new HalfWheel(this.tools.Count, radius);
		base.Size = wheel.Size;
		hover = -1;
	}

	public bool DismissAt(Point cursor, double now)
	{
		if (wheel != null)
		{
			return dismissal.Expired(cursor, origin, (double)(wheel.InnerRadius + wheel.Radius) / 2.0, now, 180);
		}
		return false;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (!owner.Allowed())
		{
			Hide();
			return;
		}
		int num = HitTool(e.Location);
		Cursor = ((num >= 0) ? Cursors.Hand : Cursors.Default);
		if (num != hover)
		{
			hover = num;
			hint.SetToolTip(this, (hover >= 0) ? (tools[hover].Label + "  (" + tools[hover].Shortcut + ")") : "");
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hover = -1;
		hint.SetToolTip(this, "");
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && wheel != null && owner.Allowed())
		{
			int num = HitTool(e.Location);
			if (num >= 0)
			{
				Hide();
				owner.Execute(tools[num]);
			}
		}
	}

	internal int HitTool(Point location)
	{
		int num = ((wheel == null) ? (-1) : wheel.Hit(location));
		if (num < 0 || num >= tools.Count || !tools[num].Enabled)
		{
			return -1;
		}
		return num;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		e.Graphics.Clear(BackColor);
		if (wheel != null)
		{
			Settings settings = owner.RuntimeSettings ?? owner.CurrentSettings;
			WheelVisual.Draw(e.Graphics, wheel, tools, settings.AppId, hover, editor: false);
		}
	}
}
