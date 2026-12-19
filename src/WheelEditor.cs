using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class WheelEditor : Control
{
	private readonly Func<Settings> values;

	private int dragSlot = -1;

	private int pressedSlot = -1;

	private Point press;

	internal int SelectedSlot { get; private set; }

	internal event Action<int> SlotSelected;

	internal event Action<SlotDrag, int> ToolDropped;

	internal WheelEditor(Func<Settings> get)
	{
		values = get;
		SelectedSlot = -1;
		DoubleBuffered = true;
		base.ResizeRedraw = true;
		AllowDrop = true;
		base.TabStop = true;
		base.AccessibleName = "Wheel slots. Use the arrow keys to select a slot.";
	}

	private HalfWheel Geometry()
	{
		Settings settings = values();
		return new HalfWheel(radius: Math.Max(80, Math.Min((base.Width - 46) / 2, base.Height - 24)), count: settings.Count)
		{
			Gap = 0.0
		};
	}

	private Point Offset(HalfWheel wheel)
	{
		return new Point((base.Width - wheel.Size.Width) / 2, (base.Height - wheel.Size.Height) / 2);
	}

	internal int Hit(Point location)
	{
		HalfWheel halfWheel = Geometry();
		Point point = Offset(halfWheel);
		return halfWheel.Hit(new Point(location.X - point.X, location.Y - point.Y));
	}

	internal void SelectSlot(int slot)
	{
		SelectedSlot = ((slot >= 0 && slot < values().Count) ? slot : (-1));
		Invalidate();
		if (this.SlotSelected != null)
		{
			this.SlotSelected(SelectedSlot);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		HalfWheel wheel = Geometry();
		Point point = Offset(wheel);
		GraphicsState gstate = e.Graphics.Save();
		e.Graphics.TranslateTransform(point.X, point.Y);
		Settings settings = values();
		WheelVisual.Draw(e.Graphics, wheel, Ranking.Wheel(settings), settings.AppId, (dragSlot >= 0) ? dragSlot : SelectedSlot, editor: true);
		e.Graphics.Restore(gstate);
	}

	protected override bool IsInputKey(Keys keyData)
	{
		if (keyData != Keys.Left && keyData != Keys.Right)
		{
			return base.IsInputKey(keyData);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
		{
			SelectSlot(Math.Max(0, Math.Min(values().Count - 1, SelectedSlot + ((e.KeyCode != Keys.Left) ? 1 : (-1)))));
			e.Handled = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			press = e.Location;
			pressedSlot = Hit(press);
			if (pressedSlot >= 0)
			{
				Focus();
				SelectSlot(pressedSlot);
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		Cursor = ((Hit(e.Location) >= 0) ? Cursors.Hand : Cursors.Default);
		if (e.Button == MouseButtons.Left && pressedSlot >= 0 && Moved(press, e.Location))
		{
			int num = pressedSlot;
			pressedSlot = -1;
			Settings settings = values();
			Tool tool = Ranking.Wheel(settings)[num];
			if (tool.Enabled)
			{
				DoDragDrop(new SlotDrag(settings, new ToolChoice(tool.Id, tool.Label, tool.Shortcut), num), DragDropEffects.Move);
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		pressedSlot = -1;
		base.OnMouseUp(e);
	}

	internal static bool Moved(Point from, Point to)
	{
		if (Math.Abs(from.X - to.X) <= SystemInformation.DragSize.Width / 2)
		{
			return Math.Abs(from.Y - to.Y) > SystemInformation.DragSize.Height / 2;
		}
		return true;
	}

	private SlotDrag Payload(DragEventArgs e)
	{
		return e.Data.GetData(typeof(SlotDrag)) as SlotDrag;
	}

	protected override void OnDragEnter(DragEventArgs e)
	{
		OnDragOver(e);
	}

	protected override void OnDragOver(DragEventArgs e)
	{
		SlotDrag slotDrag = Payload(e);
		dragSlot = ((slotDrag != null && slotDrag.Profile == values()) ? Hit(PointToClient(new Point(e.X, e.Y))) : (-1));
		e.Effect = ((dragSlot >= 0) ? DragDropEffects.Move : DragDropEffects.None);
		Invalidate();
	}

	protected override void OnDragLeave(EventArgs e)
	{
		dragSlot = -1;
		Invalidate();
		base.OnDragLeave(e);
	}

	protected override void OnDragDrop(DragEventArgs e)
	{
		SlotDrag slotDrag = Payload(e);
		int num = Hit(PointToClient(new Point(e.X, e.Y)));
		dragSlot = -1;
		Invalidate();
		if (slotDrag != null && slotDrag.Profile == values() && num >= 0 && this.ToolDropped != null)
		{
			this.ToolDropped(slotDrag, num);
		}
	}
}
