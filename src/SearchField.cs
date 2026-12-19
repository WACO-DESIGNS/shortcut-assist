using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class SearchField : Panel
{
	private sealed class CueTextBox : TextBox
	{
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr showWhileFocused, string text);

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			SendMessage(base.Handle, 5377u, (IntPtr)1, "Find a tool");
		}
	}

	internal readonly TextBox Input = new CueTextBox();

	internal SearchField()
	{
		DoubleBuffered = true;
		base.ResizeRedraw = true;
		Input.BorderStyle = BorderStyle.None;
		Input.Font = new Font("Segoe UI", 11f);
		Input.BackColor = WheelVisual.Background;
		Input.ForeColor = WheelVisual.Ink;
		Input.AccessibleName = "Find a tool";
		base.Controls.Add(Input);
		TextBox input = Input;
		EventHandler value = delegate
		{
			Invalidate();
		};
		input.GotFocus += value;
		Input.LostFocus += delegate
		{
			Invalidate();
		};
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (Input != null)
		{
			Input.SetBounds(33, (base.Height - Input.PreferredHeight) / 2, Math.Max(1, base.Width - 43), Input.PreferredHeight);
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		Input.Focus();
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(WheelVisual.Surface);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		WheelVisual.Box(graphics, new RectangleF(0.5f, 0.5f, base.Width - 1, base.Height - 1), WheelVisual.Background, Input.Focused ? WheelVisual.Edge : WheelVisual.Line, 7f);
		int num = base.Height / 2 - 7;
		using Pen pen = new Pen(WheelVisual.Muted, 1.5f);
		graphics.DrawEllipse(pen, 12, num, 10, 10);
		graphics.DrawLine(pen, 20, num + 8, 25, num + 13);
	}
}
