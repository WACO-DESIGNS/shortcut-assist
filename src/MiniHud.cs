using System;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

public class MiniHud : Form
{
	private readonly MainForm owner;

	private bool paused;

	private bool focused;

	private bool wheelEnabled;

	private string trigger = "";

	private string appName = "";

	private HudPlacement placement;

	private readonly ToolTip hint = new ToolTip();

	protected override bool ShowWithoutActivation => true;

	public string AnchorPosition
	{
		get
		{
			if (!(placement.Anchor == "Bottom left"))
			{
				return "Bottom right";
			}
			return "Bottom left";
		}
	}

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217856;
			return createParams;
		}
	}

	public MiniHud(MainForm parent)
	{
		owner = parent;
		base.Size = new Size(284, 40);
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		BackColor = Color.FromArgb(20, 31, 42);
		DoubleBuffered = true;
		Cursor = Cursors.Hand;
		hint.SetToolTip(this, "Click to open Shortcut Assist.");
		try
		{
			placement = Store.Read<HudPlacement>("hud-layout.json") ?? new HudPlacement();
		}
		catch
		{
			placement = new HudPlacement();
		}
		base.FormClosed += delegate
		{
			hint.Dispose();
		};
	}

	public static string StatusLabel(bool active, bool focused, string name)
	{
		if (active)
		{
			if (!focused || string.IsNullOrEmpty(name))
			{
				return "Active";
			}
			return name;
		}
		return "Inactive";
	}

	public void SetAnchor(string anchor)
	{
		placement.Anchor = ((anchor == "Bottom left") ? "Bottom left" : "Bottom right");
		Persist();
	}

	private void Persist()
	{
		try
		{
			Store.Write("hud-layout.json", placement);
		}
		catch (Exception ex)
		{
			owner.LayoutMessage("HUD position kept for this session. Could not save it: " + ex.Message);
		}
	}

	protected override void WndProc(ref Message message)
	{
		if (message.Msg == 33)
		{
			message.Result = (IntPtr)3;
		}
		else
		{
			base.WndProc(ref message);
		}
	}

	internal void KeepAboveWindows()
	{
		if (base.Visible)
		{
			Native.RaiseTopmostWithoutActivation(base.Handle);
		}
	}

	public void UpdateStatus(IntPtr fusion, bool isPaused, string key)
	{
		bool flag = fusion != IntPtr.Zero;
		string text = owner.ActiveApplicationName ?? "";
		bool activeWheelEnabled = owner.ActiveWheelEnabled;
		bool num = paused != isPaused || focused != flag || trigger != key || appName != text || wheelEnabled != activeWheelEnabled || !base.Visible;
		paused = isPaused;
		focused = flag;
		trigger = key;
		appName = text;
		wheelEnabled = activeWheelEnabled;
		Point point = OverlayLayout.DesktopHud((Screen.PrimaryScreen ?? Screen.AllScreens[0]).WorkingArea, base.Size, AnchorPosition);
		if (base.Location != point)
		{
			base.Location = point;
		}
		if (!base.Visible)
		{
			Show();
		}
		if (num)
		{
			hint.SetToolTip(this, (focused ? (appName + " / " + trigger + ". ") : "") + "Click to open Shortcut Assist.");
			Invalidate();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			owner.OpenSettings();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		DrawPreview(e.Graphics, base.ClientSize, UiPalette.For(owner.LightMode ? "Light" : "Dark", owner.ActiveProfileId), !paused, focused, appName);
	}

	internal static void DrawPreview(Graphics g, Size size, UiPalette palette, bool active, bool focused, string name)
	{
		using (SolidBrush brush = new SolidBrush(palette.Surface))
		{
			g.FillRectangle(brush, 0, 0, size.Width, size.Height);
		}
		AppAssets.DrawMark(g, new Rectangle(8, 5, 30, 30), focused ? palette.Accent : palette.Muted);
		using (Font font = new Font("Segoe UI", 9f, FontStyle.Bold))
		{
			using SolidBrush brush2 = new SolidBrush(palette.Ink);
			string s = StatusLabel(active, focused, name);
			using (StringFormat format = new StringFormat
			{
				Trimming = StringTrimming.EllipsisCharacter,
				FormatFlags = StringFormatFlags.NoWrap
			})
			{
				g.DrawString(s, font, brush2, new RectangleF(43f, 11f, size.Width - 78, 25f), format);
			}
			g.DrawString("...", font, brush2, size.Width - 26, 9f);
		}
		using Pen pen = new Pen(palette.Line);
		g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
	}
}
