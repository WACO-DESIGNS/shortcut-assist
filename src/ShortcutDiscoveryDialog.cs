using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class ShortcutDiscoveryDialog : WheelDialog
{
	private readonly MainForm owner;

	private readonly AppProfile profile;

	private readonly CheckedListBox shortcuts = new CheckedListBox();

	private readonly CheckBox fillWheel = new CheckBox();

	private readonly Label status;

	private readonly Label preview;

	private readonly WheelButton scan;

	private readonly WheelButton add;

	private bool loading;

	internal ShortcutDiscoveryDialog(MainForm owner, AppProfile profile)
		: base("Review shortcuts", 490, 453)
	{
		this.owner = owner;
		this.profile = profile;
		LabelAt(profile.Definition().Name + " shortcuts", 20, 12, 450, 28, bold: true).AutoEllipsis = true;
		LabelAt("For the best results, leave the program open while scanning.", 20, 43, 450, 25);
		status = LabelAt("", 20, 70, 450, 54);
		shortcuts.SetBounds(20, 130, 450, 198);
		shortcuts.IntegralHeight = false;
		shortcuts.CheckOnClick = true;
		shortcuts.BackColor = WheelVisual.Background;
		shortcuts.ForeColor = WheelVisual.Ink;
		shortcuts.AccessibleName = "Discovered shortcuts";
		base.Controls.Add(shortcuts);
		fillWheel.Text = "Place suggested tools in empty wheel slots";
		fillWheel.ForeColor = WheelVisual.Ink;
		fillWheel.SetBounds(20, 333, 450, 25);
		fillWheel.Checked = profile.Preferences.WheelSlots.Take(profile.Preferences.Count).All((string slot) => slot == null);
		fillWheel.Visible = false;
		base.Controls.Add(fillWheel);
		preview = LabelAt("", 20, 358, 450, 42);
		preview.AutoEllipsis = true;
		scan = ButtonAt("Scan again", 20, 404, 112, async delegate
		{
			await Scan();
		});
		add = ButtonAt("Add selected", 231, 404, 125, Add);
		base.CancelButton = ButtonAt("Close", 364, 404, 106, base.Close);
		add.Enabled = false;
		shortcuts.ItemCheck += delegate(object s, ItemCheckEventArgs e)
		{
			if (!loading)
			{
				List<int> list = (from int i in shortcuts.CheckedIndices
					where i != e.Index
					select i).ToList();
				if (e.NewValue == CheckState.Checked)
				{
					list.Add(e.Index);
				}
				UpdateSuggestions(list.Select((int i) => (ShortcutPreset)shortcuts.Items[i]));
			}
		};
		base.Shown += async delegate
		{
			await Scan();
		};
	}

	private async Task Scan()
	{
		WheelButton wheelButton = scan;
		bool flag2 = (add.Enabled = false);
		bool enabled = flag2;
		wheelButton.Enabled = enabled;
		fillWheel.Visible = false;
		preview.Text = "";
		loading = true;
		shortcuts.Items.Clear();
		status.Text = "Looking for local shortcut files and Windows menu bindings…";
		ShortcutDiscovery.Result result = await ShortcutDiscovery.Scan(profile.Definition().Process, profile.ExecutablePath);
		if (base.IsDisposed || base.Disposing)
		{
			return;
		}
		List<ShortcutPreset> list = ShortcutDiscovery.NewShortcuts(profile.Preferences, result.Shortcuts);
		foreach (ShortcutPreset item in list)
		{
			shortcuts.Items.Add(item, isChecked: true);
		}
		loading = false;
		scan.Enabled = true;
		UpdateSuggestions(list);
		status.Text = ((list.Count > 0) ? ((result.FileShortcuts > 0) ? "Found shortcuts in local program files. Review the bindings and select the ones you want to add." : "Select the shortcuts you want to add to this program’s library.") : ((result.Shortcuts.Count > 0) ? "The shortcuts found are already in this program’s library." : ((result.Message ?? "No shortcuts were found automatically.") + "\nTo enter them manually, use Add custom shortcut.")));
	}

	private void UpdateSuggestions(IEnumerable<ShortcutPreset> selected)
	{
		List<ShortcutPreset> list = selected.ToList();
		List<ShortcutPreset> list2 = ShortcutSuggestions.For(profile, list);
		add.Enabled = list.Count > 0;
		fillWheel.Visible = list2.Count > 0;
		preview.Text = ((list2.Count == 0) ? "" : ("Suggested: " + string.Join(", ", list2.Select((ShortcutPreset tool) => tool.Name))));
	}

	private void Add()
	{
		if (owner.ImportShortcuts(profile, shortcuts.CheckedItems.Cast<ShortcutPreset>(), fillWheel.Visible && fillWheel.Checked))
		{
			Close();
		}
	}
}
