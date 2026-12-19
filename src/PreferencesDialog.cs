using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class PreferencesDialog : WheelDialog
{
	private const string ReleasePage = "https://github.com/WACO-DESIGNS/shortcut-assist#whats-new";

	internal PreferencesDialog(MainForm owner)
		: base("Shortcut Assist settings", 430, 280)
	{
		LabelAt("Activation key", 20, 13, 390, 26, bold: true);
		string sharedKey = owner.SharedKey;
		Action<string> committed = delegate(string chord)
		{
			owner.SetSharedKey(chord);
		};
		ShortcutInput key = AddRecorder(43, mouse: true, sharedKey, committed, 180);
		Label keyHint = LabelAt("Record a key or mouse button, or type a binding and press Enter.", 20, 82, 390, 43);
		ButtonAt("Clear key", 330, 43, 80, delegate
		{
			key.SetRecording(value: false);
			if (owner.SetSharedKey(""))
			{
				key.Text = "";
				keyHint.Text = "Activation key cleared. Record a key or mouse button to use the wheel.";
			}
		});
		key.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Return && !key.Recording)
			{
				if (owner.SetSharedKey(key.Text))
				{
					key.Text = owner.SharedKey;
					keyHint.Text = ((key.Text.Length == 0) ? "Activation key cleared. Record a key or mouse button to use the wheel." : "Saved for all apps. The key also reaches the focused app.");
				}
				else
				{
					keyHint.Text = "Enter a valid key or combination, such as Z or Ctrl+F8.";
				}
				e.SuppressKeyPress = true;
			}
		};
		key.LostFocus += delegate
		{
			key.Text = owner.SharedKey;
		};
		key.RecordingChanged += delegate
		{
			if (key.Recording)
			{
				keyHint.Text = "Press a key or mouse button. Esc cancels.";
			}
			else
			{
				key.Text = owner.SharedKey;
				keyHint.Text = "The activation key also reaches the focused app.";
			}
		};
		OrangeCheckBox hud = new OrangeCheckBox
		{
			Text = "Show Mini HUD",
			ForeColor = WheelVisual.Ink,
			BackColor = BackColor,
			Checked = owner.MiniHudVisible
		};
		hud.SetBounds(20, 134, 211, 31);
		base.Controls.Add(hud);
		hud.CheckedChanged += delegate
		{
			owner.SetHudVisible(hud.Checked);
			if (hud.Checked != owner.MiniHudVisible)
			{
				hud.Checked = owner.MiniHudVisible;
			}
		};
		LabelAt("Appearance", 20, 177, 160, 30, bold: true);
		ThemeSwitch theme = new ThemeSwitch
		{
			Dark = !owner.LightMode,
			Accent = UiPalette.Orange,
			BackColor = BackColor,
			ForeColor = WheelVisual.Ink,
			Bounds = new Rectangle(283, 176, 127, 32),
			AccessibleName = "Switch between light and dark mode"
		};
		theme.Click += delegate
		{
			if (owner.SetLightMode(theme.Dark))
			{
				theme.Dark = !owner.LightMode;
				WheelVisual.Recolor(this);
			}
		};
		base.Controls.Add(theme);
		Label label = LabelAt("Applies to all apps", 20, 277, 390, 29, bold: true);
		Label label2 = LabelAt("Live wheel diameter (px)", 20, 313, 270, 29);
		NumericUpDown size = Number(292, 313, 160, 800, owner.CurrentSettings.Radius * 2, 10, "Wheel diameter in pixels");
		Label label3 = LabelAt("Mini HUD placement", 20, 356, 220, 30);
		ComboBox position = new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			BackColor = WheelVisual.Background,
			ForeColor = WheelVisual.Ink,
			FlatStyle = FlatStyle.Flat,
			AccessibleName = "Mini HUD placement"
		};
		ComboBox.ObjectCollection items = position.Items;
		object[] items2 = new string[2] { "Bottom right", "Bottom left" };
		items.AddRange(items2);
		position.SelectedItem = owner.HudCorner;
		position.SetBounds(250, 357, 160, 30);
		base.Controls.Add(position);
		position.SelectedIndexChanged += delegate
		{
			owner.SetHudCorner((string)position.SelectedItem);
		};
		Control[] advanced = new Control[5] { label, label2, size, label3, position };
		Control[] array = advanced;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Visible = false;
		}
		bool expanded = false;
		WheelButton more = ButtonAt("Advanced  +", 20, 226, 126, delegate
		{
		});
		more.Click += delegate
		{
			expanded = !expanded;
			ClientSize = new Size(430, expanded ? 410 : 280);
			Control[] array2 = advanced;
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j].Visible = expanded;
			}
			more.Text = (expanded ? "Advanced  −" : "Advanced  +");
			more.Invalidate();
		};
		bool resetting = false;
		size.ValueChanged += delegate
		{
			if (!resetting)
			{
				owner.SetWheelSize((int)size.Value);
				resetting = true;
				size.Value = owner.CurrentSettings.Radius * 2;
				resetting = false;
			}
		};
		ButtonAt("Check for updates", 154, 226, 155, OpenReleasePage).AccessibleDescription = "Opens the Shortcut Assist releases page on GitHub in your browser.";
		base.CancelButton = ButtonAt("Done", 315, 226, 95, base.Close);
	}

	private void OpenReleasePage()
	{
		try
		{
			Process.Start(new ProcessStartInfo("https://github.com/WACO-DESIGNS/shortcut-assist#whats-new")
			{
				UseShellExecute = true
			});
		}
		catch (Win32Exception)
		{
			MessageBox.Show(this, "Windows could not open the updates page. Open this address in your browser:\n\nhttps://github.com/WACO-DESIGNS/shortcut-assist#whats-new", "Check for updates", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		}
	}

	private NumericUpDown Number(int x, int y, int min, int max, int value, int step, string name)
	{
		NumericUpDown numericUpDown = new NumericUpDown
		{
			Minimum = min,
			Maximum = max,
			Increment = step,
			Value = value,
			BackColor = WheelVisual.Background,
			ForeColor = WheelVisual.Ink,
			AccessibleName = name,
			ReadOnly = true
		};
		numericUpDown.SetBounds(x, y, 118, 30);
		base.Controls.Add(numericUpDown);
		return numericUpDown;
	}
}
