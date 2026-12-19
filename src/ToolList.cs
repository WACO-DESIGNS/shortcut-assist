using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class ToolList : ListBox
{
	private readonly Func<Settings> values;

	private readonly Font keyFont = new Font("Segoe UI", 9f, FontStyle.Bold);

	private readonly ToolTip shortcutHint = new ToolTip();

	private Point press;

	private int pressed = -1;

	private int draggingRow = -1;

	private bool dragged;

	private bool refreshing;

	internal string AssignedId;

	internal bool DeleteMode;

	internal event Action<ToolChoice> ToolClicked;

	internal event Action<ToolChoice> ToolDeleted;

	internal ToolList(Func<Settings> get)
	{
		values = get;
		DrawMode = DrawMode.OwnerDrawFixed;
		base.IntegralHeight = false;
		ItemHeight = 55;
		base.BorderStyle = BorderStyle.None;
		BackColor = WheelVisual.Surface;
		ForeColor = WheelVisual.Ink;
		Font = new Font("Segoe UI", 11f, FontStyle.Bold);
		base.AccessibleName = "Tool library";
	}

	internal void ReplaceRows(IEnumerable<ToolChoice> rows)
	{
		shortcutHint.SetToolTip(this, "");
		refreshing = true;
		BeginUpdate();
		try
		{
			base.Items.Clear();
			base.Items.AddRange(rows.Cast<object>().ToArray());
		}
		finally
		{
			EndUpdate();
			refreshing = false;
		}
	}

	protected override void OnDrawItem(DrawItemEventArgs e)
	{
		using (SolidBrush brush = new SolidBrush(BackColor))
		{
			e.Graphics.FillRectangle(brush, e.Bounds);
		}
		if (e.Index < 0 || e.Index >= base.Items.Count)
		{
			return;
		}
		ToolChoice toolChoice = (ToolChoice)base.Items[e.Index];
		Color color = UiPalette.ForApp(values().AppId);
		bool flag = e.Index == draggingRow || (AssignedId != null && AssignedId == toolChoice.Id);
		bool flag2 = (e.State & DrawItemState.Focus) != 0 && Focused;
		Rectangle rectangle = Rectangle.Inflate(e.Bounds, -2, -4);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		WheelVisual.Box(e.Graphics, rectangle, flag ? WheelVisual.Tint(WheelVisual.Raised, color, 0.18f) : WheelVisual.Raised, flag ? color : (flag2 ? WheelVisual.Edge : WheelVisual.Line), 7f, (!flag) ? 1 : 2);
		string text = ShortcutSequence.Badge(toolChoice.Shortcut);
		float num = TextRenderer.MeasureText(text, keyFont).Width;
		int num2 = Math.Min(rectangle.Width / 2, Math.Max(30, (int)num + 8));
		Rectangle area = new Rectangle(rectangle.Right - num2 - (DeleteMode ? 9 : 30), rectangle.Y + (rectangle.Height - 26) / 2, num2, 26);
		if (num > (float)(num2 - 10))
		{
			using Font font = new Font(keyFont.FontFamily, Math.Max(5.5f, keyFont.Size * (float)(num2 - 10) / num), keyFont.Style);
			WheelVisual.Keycap(e.Graphics, text, font, WheelVisual.AccentText(color), area);
		}
		else
		{
			WheelVisual.Keycap(e.Graphics, text, keyFont, WheelVisual.AccentText(color), area);
		}
		int num3 = rectangle.Left + (DeleteMode ? 44 : 12);
		TextRenderer.DrawText(e.Graphics, toolChoice.Label, Font, new Rectangle(num3, rectangle.Y, Math.Max(1, area.Left - num3 - 8), rectangle.Height), ForeColor, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
		if (DeleteMode)
		{
			Rectangle rectangle2 = DeleteBounds(e.Bounds);
			WheelVisual.Box(e.Graphics, rectangle2, WheelVisual.Tint(WheelVisual.Raised, UiPalette.Orange, 0.15f), UiPalette.Orange, 5f);
			TextRenderer.DrawText(e.Graphics, "−", Font, rectangle2, WheelVisual.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			return;
		}
		using SolidBrush brush2 = new SolidBrush(WheelVisual.Muted);
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				e.Graphics.FillEllipse(brush2, rectangle.Right - 21 + j * 6, rectangle.Y + rectangle.Height / 2 - 7 + i * 6, 3, 3);
			}
		}
	}

	private static Rectangle DeleteBounds(Rectangle item)
	{
		return new Rectangle(item.Left + 11, item.Top + (item.Height - 24) / 2, 24, 24);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		press = e.Location;
		pressed = ((e.Button == MouseButtons.Left) ? IndexFromPoint(press) : (-1));
		dragged = false;
		base.OnMouseDown(e);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (e.Button == MouseButtons.None)
		{
			int num = IndexFromPoint(e.Location);
			string text = ((num >= 0) ? ((ToolChoice)base.Items[num]).Shortcut : "");
			if (shortcutHint.GetToolTip(this) != text)
			{
				shortcutHint.SetToolTip(this, text);
			}
		}
		if (DeleteMode || e.Button != MouseButtons.Left || pressed < 0 || pressed >= base.Items.Count || !WheelEditor.Moved(press, e.Location))
		{
			return;
		}
		ToolChoice choice = (ToolChoice)base.Items[pressed];
		draggingRow = pressed;
		pressed = -1;
		dragged = true;
		Invalidate();
		try
		{
			DoDragDrop(new SlotDrag(values(), choice), DragDropEffects.Move);
		}
		finally
		{
			draggingRow = -1;
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		int num = IndexFromPoint(e.Location);
		bool num2 = e.Button == MouseButtons.Left && !dragged && num >= 0 && num == pressed;
		pressed = -1;
		base.OnMouseUp(e);
		if (num2 && (!DeleteMode || (DeleteBounds(GetItemRectangle(num)).Contains(press) && DeleteBounds(GetItemRectangle(num)).Contains(e.Location))))
		{
			Choose(num);
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Space || (DeleteMode && e.KeyCode == Keys.Delete))
		{
			Choose(SelectedIndex);
			e.Handled = true;
			e.SuppressKeyPress = true;
		}
		base.OnKeyDown(e);
	}

	private void Choose(int index)
	{
		if (!refreshing && index >= 0 && index < base.Items.Count)
		{
			(DeleteMode ? this.ToolDeleted : this.ToolClicked)?.Invoke((ToolChoice)base.Items[index]);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			shortcutHint.Dispose();
			keyFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
