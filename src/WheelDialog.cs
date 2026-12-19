using System;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal abstract class WheelDialog : Form
{
	protected WheelDialog(string title, int width, int height)
	{
		Text = title;
		base.ClientSize = new Size(width, height);
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
		base.ShowInTaskbar = false;
		BackColor = WheelVisual.Surface;
		ForeColor = WheelVisual.Ink;
		Font = new Font("Segoe UI", 10f);
		base.Icon = (Icon)AppAssets.AppIcon.Clone();
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		Native.TitleTheme(base.Handle, WheelVisual.Light ? "Light" : "Dark");
	}

	protected Label LabelAt(string text, int x, int y, int width, int height, bool bold = false)
	{
		Label label = new Label
		{
			Text = text,
			Bounds = new Rectangle(x, y, width, height),
			UseMnemonic = false,
			Font = new Font("Segoe UI", bold ? 11 : 10, bold ? FontStyle.Bold : FontStyle.Regular),
			TextAlign = ContentAlignment.MiddleLeft,
			ForeColor = (bold ? WheelVisual.Ink : WheelVisual.Muted)
		};
		base.Controls.Add(label);
		return label;
	}

	protected WheelButton ButtonAt(string text, int x, int y, int width, Action action)
	{
		WheelButton wheelButton = new WheelButton(text)
		{
			Bounds = new Rectangle(x, y, width, 34)
		};
		wheelButton.Click += delegate
		{
			action();
		};
		base.Controls.Add(wheelButton);
		return wheelButton;
	}

	protected void InputAt(TextBox input, string name, int x, int y, int width)
	{
		input.SetBounds(x, y, width, 30);
		input.BorderStyle = BorderStyle.FixedSingle;
		input.BackColor = WheelVisual.Background;
		input.ForeColor = WheelVisual.Ink;
		input.AccessibleName = name;
		base.Controls.Add(input);
	}

	protected ShortcutInput AddRecorder(int y, bool mouse, string initial, Action<string> committed, int inputWidth = 270)
	{
		ShortcutInput input = new ShortcutInput
		{
			AllowMouse = mouse,
			Text = initial
		};
		InputAt(input, "Shortcut keys", 20, y + 3, inputWidth);
		WheelButton record = ButtonAt("Record", 32 + inputWidth, y, 108, delegate
		{
			input.Focus();
			input.SelectAll();
			input.SetRecording(!input.Recording);
		});
		input.RecordingChanged += delegate
		{
			record.Text = ((!input.Recording) ? "Record" : (input.RecordSequence ? "Stop" : "Listening…"));
			record.Invalidate();
		};
		if (committed != null)
		{
			input.TextChanged += delegate
			{
				if (input.Recording)
				{
					committed(input.Text);
				}
			};
		}
		return input;
	}
}
