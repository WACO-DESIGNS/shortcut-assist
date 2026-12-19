using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace FusionAssist;

public class ShortcutInput : TextBox, IMessageFilter
{
	private Keys pendingModifier;

	private readonly List<string> recordedSteps = new List<string>();

	internal bool RecordSequence;

	public bool AllowMouse;

	public bool Recording { get; private set; }

	public event EventHandler RecordingChanged;

	public static string MouseName(MouseButtons button)
	{
		return button switch
		{
			MouseButtons.Middle => "Mouse middle", 
			MouseButtons.XButton1 => "Mouse side 1", 
			MouseButtons.XButton2 => "Mouse side 2", 
			MouseButtons.Left => "Mouse left", 
			MouseButtons.Right => "Mouse right", 
			_ => null, 
		};
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (Recording && AllowMouse)
		{
			string text = MouseName(e.Button);
			if (text != null)
			{
				Text = (((Control.ModifierKeys & Keys.Control) != 0) ? "Ctrl+" : "") + (((Control.ModifierKeys & Keys.Alt) != 0) ? "Alt+" : "") + (((Control.ModifierKeys & Keys.Shift) != 0) ? "Shift+" : "") + text;
				SetRecording(value: false);
				return;
			}
		}
		base.OnMouseDown(e);
	}

	public void SetRecording(bool value)
	{
		if (Recording != value)
		{
			Recording = value;
			pendingModifier = Keys.None;
			if (value)
			{
				recordedSteps.Clear();
				Application.AddMessageFilter(this);
			}
			else
			{
				Application.RemoveMessageFilter(this);
			}
			if (this.RecordingChanged != null)
			{
				this.RecordingChanged(this, EventArgs.Empty);
			}
		}
	}

	public bool PreFilterMessage(ref Message msg)
	{
		if (!Recording || !Focused)
		{
			return false;
		}
		if (msg.HWnd == base.Handle)
		{
			Keys keys = (Keys)msg.WParam.ToInt32();
			if (msg.Msg == 256 || msg.Msg == 260)
			{
				if (!RecordSequence || (msg.LParam.ToInt64() & 0x40000000) == 0L)
				{
					CaptureChord(keys | Control.ModifierKeys);
				}
				return true;
			}
			if (msg.Msg == 257 || msg.Msg == 261)
			{
				ReleaseModifier(keys);
				return true;
			}
		}
		if (!AllowMouse)
		{
			return false;
		}
		MouseButtons button;
		switch (msg.Msg)
		{
		case 516:
			button = MouseButtons.Right;
			break;
		case 519:
			button = MouseButtons.Middle;
			break;
		case 523:
			button = ((msg.WParam.ToInt64() >> 16) & 0xFFFF) switch
			{
				2L => MouseButtons.XButton2, 
				1L => MouseButtons.XButton1, 
				_ => MouseButtons.None, 
			};
			break;
		default:
			return false;
		}
		string text = MouseName(button);
		if (text == null)
		{
			return false;
		}
		RecordMouse(text);
		return true;
	}

	private void RecordMouse(string name)
	{
		Text = (((Control.ModifierKeys & Keys.Control) != 0) ? "Ctrl+" : "") + (((Control.ModifierKeys & Keys.Alt) != 0) ? "Alt+" : "") + (((Control.ModifierKeys & Keys.Shift) != 0) ? "Shift+" : "") + name;
		SetRecording(value: false);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			Application.RemoveMessageFilter(this);
		}
		base.Dispose(disposing);
	}

	public static string Chord(Keys keys)
	{
		Keys key = keys & Keys.KeyCode;
		List<string> list = new List<string>();
		if ((keys & Keys.Control) != 0)
		{
			list.Add("Ctrl");
		}
		if ((keys & Keys.Alt) != 0)
		{
			list.Add("Alt");
		}
		if ((keys & Keys.Shift) != 0)
		{
			list.Add("Shift");
		}
		list.Add(KeyName(key));
		string text = string.Join("+", list);
		if (ShortcutSpec.Parse(text) != null)
		{
			return text;
		}
		return null;
	}

	protected override bool IsInputKey(Keys keyData)
	{
		if (!Recording)
		{
			return base.IsInputKey(keyData);
		}
		return true;
	}

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if (Recording)
		{
			CaptureChord(keyData);
			return true;
		}
		return base.ProcessCmdKey(ref msg, keyData);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (Recording)
		{
			CaptureChord(e.KeyData);
			e.Handled = true;
			e.SuppressKeyPress = true;
		}
		else
		{
			base.OnKeyDown(e);
		}
	}

	internal static string KeyName(Keys key)
	{
		return key switch
		{
			Keys.ControlKey => "Ctrl", 
			Keys.Menu => "Alt", 
			Keys.ShiftKey => "Shift", 
			Keys.Capital => "CapsLock", 
			Keys.Oemtilde => "`", 
			// These keys have two enum names each; ToString() can return either one.
			Keys.PageUp => "PageUp", 
			Keys.PageDown => "PageDown", 
			Keys.Enter => "Enter", 
			_ => key.ToString(), 
		};
	}

	private void CaptureChord(Keys keys)
	{
		Keys keys2 = keys & Keys.KeyCode;
		if (keys2 == Keys.Escape && !RecordSequence)
		{
			SetRecording(value: false);
			return;
		}
		if (keys2 == Keys.ControlKey || keys2 == Keys.Menu || keys2 == Keys.ShiftKey)
		{
			uint num = (uint)keys & 0xFFFF0000u;
			pendingModifier = (((num & (uint)(~(keys2 switch
			{
				Keys.Menu => 262144, 
				Keys.ControlKey => 131072, 
				_ => 65536, 
			}))) == 0) ? keys2 : Keys.None);
			return;
		}
		pendingModifier = Keys.None;
		string text = Chord(keys);
		if (text != null && RecordSequence && keys2 >= Keys.D0 && keys2 <= Keys.D9)
		{
			text = text.Remove(text.Length - 2, 1);
		}
		if (text != null)
		{
			FinishRecording(text);
		}
	}

	private void ReleaseModifier(Keys key)
	{
		if (pendingModifier != 0 && key == pendingModifier)
		{
			FinishRecording(KeyName(key));
		}
	}

	protected override void OnKeyUp(KeyEventArgs e)
	{
		if (Recording)
		{
			ReleaseModifier(e.KeyCode);
			e.Handled = true;
		}
		else
		{
			base.OnKeyUp(e);
		}
	}

	private void FinishRecording(string value)
	{
		if (RecordSequence)
		{
			recordedSteps.Add(value);
		}
		Text = (RecordSequence ? string.Join(", ", recordedSteps) : value);
		base.SelectionStart = Text.Length;
		if (!RecordSequence || recordedSteps.Count == 64)
		{
			SetRecording(value: false);
		}
	}

	protected override void OnLostFocus(EventArgs e)
	{
		if (!RecordSequence)
		{
			SetRecording(value: false);
		}
		base.OnLostFocus(e);
	}
}
