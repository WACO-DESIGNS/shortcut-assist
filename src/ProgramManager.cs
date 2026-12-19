using System;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class ProgramManager : WheelDialog
{
	private sealed class ProgramRow
	{
		internal readonly AppProfile Profile;

		internal ProgramRow(AppProfile profile)
		{
			Profile = profile;
		}

		public override string ToString()
		{
			return Profile.Definition().Name;
		}
	}

	private readonly MainForm owner;

	private readonly ListBox programs = new ListBox();

	private readonly WheelButton action;

	private readonly WheelButton scan;

	internal ProgramManager(MainForm owner)
		: base("Manage programs", 490, 344)
	{
		this.owner = owner;
		LabelAt("Programs", 20, 12, 450, 32, bold: true);
		LabelAt("Open the program first, then add its .exe or scan for shortcuts.", 20, 45, 450, 30);
		programs.SetBounds(20, 83, 450, 172);
		programs.IntegralHeight = false;
		programs.BackColor = WheelVisual.Background;
		programs.ForeColor = WheelVisual.Ink;
		programs.AccessibleName = "Installed programs";
		base.Controls.Add(programs);
		ButtonAt("Add program…", 20, 280, 146, ChooseExecutable);
		Action action = delegate
		{
			ReviewShortcuts(Selected());
		};
		scan = ButtonAt("Scan shortcuts", 174, 280, 126, action);
		this.action = ButtonAt("Remove", 308, 280, 77, ChangeSelected);
		base.CancelButton = ButtonAt("Done", 393, 280, 77, base.Close);
		programs.SelectedIndexChanged += delegate
		{
			UpdateAction();
		};
		RefreshPrograms();
	}

	private void RefreshPrograms()
	{
		AppProfile appProfile = Selected();
		programs.Items.Clear();
		foreach (AppProfile installedProgram in owner.InstalledPrograms)
		{
			programs.Items.Add(new ProgramRow(installedProgram));
		}
		for (int i = 0; i < programs.Items.Count; i++)
		{
			if (((ProgramRow)programs.Items[i]).Profile == appProfile)
			{
				programs.SelectedIndex = i;
				break;
			}
		}
		UpdateAction();
	}

	private AppProfile Selected()
	{
		if (programs.SelectedItem is ProgramRow programRow)
		{
			return programRow.Profile;
		}
		return null;
	}

	private void UpdateAction()
	{
		WheelButton wheelButton = action;
		bool flag2 = (scan.Enabled = Selected() != null);
		bool enabled = flag2;
		wheelButton.Enabled = enabled;
	}

	private void ChooseExecutable()
	{
		using (OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Title = "Choose the program's executable",
			Filter = "Windows programs (*.exe)|*.exe",
			CheckFileExists = true
		})
		{
			if (openFileDialog.ShowDialog(this) != DialogResult.OK)
			{
				return;
			}
			if (!owner.AddProgram(openFileDialog.FileName))
			{
				MessageBox.Show(this, "Choose a different executable. This program may already be on your list.", "Add program", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return;
			}
		}
		RefreshPrograms();
		for (int i = 0; i < programs.Items.Count; i++)
		{
			if (((ProgramRow)programs.Items[i]).Profile.Id == owner.EditingProfileId)
			{
				programs.SelectedIndex = i;
				break;
			}
		}
		ReviewShortcuts(Selected());
	}

	private void ReviewShortcuts(AppProfile profile)
	{
		if (profile == null)
		{
			return;
		}
		using ShortcutDiscoveryDialog shortcutDiscoveryDialog = new ShortcutDiscoveryDialog(owner, profile);
		shortcutDiscoveryDialog.ShowDialog(this);
	}

	private void ChangeSelected()
	{
		AppProfile appProfile = Selected();
		if (appProfile != null && MessageBox.Show(this, "Remove " + appProfile.Definition().Name + " from Shortcut Assist? This deletes its saved wheel and shortcuts. The Windows program stays installed.", "Remove program?", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes && owner.RemoveProgram(appProfile))
		{
			RefreshPrograms();
		}
	}
}
