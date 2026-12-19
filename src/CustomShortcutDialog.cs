using System.Windows.Forms;

namespace FusionAssist;

internal sealed class CustomShortcutDialog : WheelDialog
{
	internal ToolChoice Choice { get; private set; }

	internal CustomShortcutDialog()
		: base("Add custom shortcut", 430, 315)
	{
		CustomShortcutDialog customShortcutDialog = this;
		LabelAt("Tool name", 20, 13, 390, 25, bold: true);
		TextBox name = new TextBox
		{
			MaxLength = 80
		};
		InputAt(name, "Tool name", 20, 40, 390);
		LabelAt("Shortcut or macro", 20, 77, 390, 25, bold: true);
		ShortcutInput keys = AddRecorder(107, mouse: false, "", null);
		keys.RecordSequence = true;
		keys.Multiline = true;
		keys.AcceptsReturn = true;
		keys.ScrollBars = ScrollBars.Vertical;
		keys.Height = 80;
		keys.MaxLength = 2048;
		Label hint = LabelAt("Use + for keys pressed together. Separate steps with commas or new lines. Try Ctrl+2, Up, Down.", 20, 199, 390, 50);
		keys.RecordingChanged += delegate
		{
			keys.ReadOnly = keys.Recording;
			hint.Text = (keys.Recording ? "Press your keys in order, then click Stop. You can review and edit the sequence before adding it." : "Use + for keys pressed together. Separate steps with commas or new lines. Try Ctrl+2, Up, Down.");
		};
		base.Deactivate += delegate
		{
			keys.SetRecording(value: false);
		};
		base.CancelButton = ButtonAt("Cancel", 188, 260, 104, base.Close);
		base.AcceptButton = ButtonAt("Add", 302, 260, 108, delegate
		{
			keys.SetRecording(value: false);
			string text = name.Text.Trim();
			string text2 = keys.Text.Trim();
			if (text.Length == 0 || ShortcutSequence.Parse(text2) == null)
			{
				hint.Text = "Enter a tool name and up to 64 valid steps. Try Ctrl+2, Up, Down.";
			}
			else
			{
				customShortcutDialog.Choice = new ToolChoice(null, text, text2);
				customShortcutDialog.DialogResult = DialogResult.OK;
			}
		});
	}
}
