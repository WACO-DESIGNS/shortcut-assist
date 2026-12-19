using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FusionAssist;

public class MainForm : Form
{
	internal const string WindowTitle = "Shortcut Assist  /  v1.6";

	private ProfileCatalog catalog;

	private readonly ProfileFocus appFocus = new ProfileFocus();

	private string editingProfileId = "fusion";

	private Settings settings;

	private bool quitting;

	private IntPtr target = IntPtr.Zero;

	private readonly TriggerGate gate = new TriggerGate();

	private readonly Queue<ShortcutSpec> macroSteps = new Queue<ShortcutSpec>();

	private double nextMacroStep;

	private double lastStatus;

	private readonly Timer timer = new Timer();

	private readonly NotifyIcon tray = new NotifyIcon();

	private readonly Ring ring;

	private readonly MiniHud mini;

	private readonly Icon inactiveIcon = MakeIcon(Color.IndianRed);

	private readonly Icon waitingIcon = MakeIcon(Color.Goldenrod);

	private readonly Icon activeIcon = MakeIcon(UiPalette.Orange);

	private Native.WinEvent foregroundCallback;

	private IntPtr foregroundHook;

	private readonly List<WheelButton> appTabs = new List<WheelButton>();

	private readonly ProgramIcons programIcons = new ProgramIcons();

	private BrandMark headerMark;

	private Label wordmark;

	private Label activationLabel;

	private Label toolsTitle;

	private WheelButton keyButton;

	private WheelButton gear;

	private WheelButton tutorialButton;

	private WheelButton clearSlot;

	private WheelButton addCustom;

	private WheelButton deleteTools;

	private WheelButton programsButton;

	private WheelButton exitButton;

	private WheelButton removeSlot;

	private WheelButton addSlot;

	private int visibleProgramCount;

	private readonly ContextMenuStrip programsMenu = new ContextMenuStrip
	{
		ShowCheckMargin = true,
		ShowImageMargin = true
	};

	private Panel wheelPanel;

	private Panel toolsPanel;

	private Label wheelTitle;

	private Label programsHeading;

	private StatusPill statusPill;

	private WheelButton scanButton;

	private WheelEditor wheelEditor;

	private ToolList toolList;

	private TextBox search;

	private Label emptySearch;

	private Label wheelFooter;

	private Label selectionLabel;

	private Label slotCount;

	private SearchField searchField;

	public string ActiveProfileId => appFocus.ProfileId;

	public string EditingProfileId => editingProfileId;

	public string ActiveApplicationName => ActiveProfile?.Definition().Name;

	public bool ActiveWheelEnabled => ActiveProfile != null;

	private AppProfile ActiveProfile => catalog.Find(appFocus.ProfileId);

	internal Settings RuntimeSettings => ActiveProfile?.Preferences;

	protected override bool ShowWithoutActivation => StartupPending;

	public Settings CurrentSettings => settings;

	internal IEnumerable<AppProfile> InstalledPrograms => catalog.Profiles;

	public bool StartupPending { get; private set; }

	internal bool LightMode => catalog.UiTheme == "Light";

	internal bool MiniHudVisible => catalog.ShowMiniHud;

	internal string HudCorner => mini.AnchorPosition;

	internal string SharedKey => ActivationChord();

	private void InitializeProfiles()
	{
		try
		{
			catalog = Store.Read<ProfileCatalog>("profiles.json");
		}
		catch
		{
			Store.BackUpUnreadable("profiles.json");
			catalog = null;
		}
		if (catalog == null)
		{
			catalog = ProfileCatalog.Create(settings);
		}
		bool num = catalog.Profiles != null && catalog.Profiles.Any((AppProfile p) => p?.Removed ?? false);
		catalog.Normalize(settings);
		ChooseEditor(catalog.LastEditedId);
		if (num)
		{
			SaveChange(delegate
			{
			});
		}
		else if (catalog.Find("fusion") == null)
		{
			Store.Delete("settings.json");
		}
	}

	private bool SaveChange(Action undo)
	{
		string lastEditedId = catalog.LastEditedId;
		catalog.LastEditedId = editingProfileId;
		try
		{
			Store.Write("profiles.json", catalog);
		}
		catch (Exception ex)
		{
			catalog.LastEditedId = lastEditedId;
			undo();
			MessageBox.Show(this, "Your change was not saved.\n\n" + ex.Message, "Shortcut Assist", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			return false;
		}
		AppProfile appProfile = catalog.Find("fusion");
		if (appProfile == null)
		{
			Store.Delete("settings.json");
		}
		else
		{
			try
			{
				Store.Write("settings.json", appProfile.Preferences);
			}
			catch
			{
			}
		}
		return true;
	}

	public void SelectAppProfile(string id)
	{
		if (catalog.Find(id) != null && !(id == editingProfileId))
		{
			ChooseEditor(id);
			ResetEditor();
		}
	}

	private void ChooseEditor(string id)
	{
		AppProfile appProfile = catalog.Find(id) ?? catalog.Profiles.FirstOrDefault();
		editingProfileId = appProfile?.Id;
		settings = ((appProfile == null) ? new Settings
		{
			Tools = new List<Tool>()
		} : appProfile.Preferences);
		RefreshEmptyEditorSettings();
	}

	private void RefreshEmptyEditorSettings()
	{
		if (editingProfileId == null)
		{
			catalog.Wheel.Apply(settings);
			catalog.Activation.Apply(settings);
		}
	}

	public void ObserveApplication(FocusedApplication application)
	{
		if (application != null && catalog.Find(application.ProfileId) == null)
		{
			application = null;
		}
		if (!appFocus.Observe(application))
		{
			return;
		}
		target = appFocus.Window;
		if (application != null)
		{
			WheelButton wheelButton = appTabs.FirstOrDefault((WheelButton button) => button.Name == application.ProfileId);
			if (wheelButton != null && wheelButton.ProgramImage == null)
			{
				wheelButton.ProgramImage = programIcons.Observe(application.ProfileId, application.ProcessId);
				wheelButton.Invalidate();
			}
		}
		InvalidateSession();
	}

	private string ActivationChord()
	{
		if (string.IsNullOrEmpty(settings.Trigger))
		{
			return "";
		}
		return (settings.Ctrl ? "Ctrl+" : "") + (settings.Alt ? "Alt+" : "") + (settings.Shift ? "Shift+" : "") + settings.Trigger;
	}

	public MainForm()
		: this(startupPending: false)
	{
	}

	public MainForm(bool startupPending)
	{
		StartupPending = startupPending;
		Text = (startupPending ? "Shortcut Assist startup host" : WindowTitle);
		base.Size = new Size(1250, 790);
		MinimumSize = new Size(990, 640);
		base.StartPosition = FormStartPosition.CenterScreen;
		BackColor = Color.FromArgb(18, 23, 32);
		ForeColor = Color.White;
		Font = new Font("Segoe UI", 10f);
		base.Icon = (Icon)AppAssets.AppIcon.Clone();
		try
		{
			settings = Store.Read<Settings>("settings.json");
			if (settings == null || settings.Tools == null)
			{
				throw new Exception();
			}
		}
		catch
		{
			Store.BackUpUnreadable("settings.json");
			settings = new Settings();
		}
		settings.UiTheme = (UiPalette.For(settings.UiTheme).Dark ? "Dark" : "Light");
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			{ "Extrude", "E" },
			{ "Fillet", "F" },
			{ "Measure", "I" },
			{ "MoveCopy", "M" },
			{ "PressPull", "Q" },
			{ "Hole", "H" }
		};
		foreach (Tool tool in settings.Tools)
		{
			if (tool.Shortcut == null)
			{
				if (dictionary.TryGetValue(tool.Command ?? "", out var value))
				{
					tool.Shortcut = value;
					continue;
				}
				tool.Shortcut = "";
				tool.Enabled = false;
			}
		}
		settings.Count = Math.Max(1, Math.Min(12, settings.Count));
		settings.Radius = Math.Max(80, Math.Min(400, settings.Radius));
		InitializeProfiles();
		WheelVisual.Light = LightMode;
		ring = new Ring(this);
		mini = new MiniHud(this);
		BuildWheelScreen();
		tray.Icon = waitingIcon;
		tray.Text = "Shortcut Assist: Active";
		tray.Visible = !StartupPending;
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip
		{
			Items = 
			{
				{
					"My Wheel",
					(Image)null,
					(EventHandler)delegate
					{
						OpenSettings();
					}
				},
				{
					"Exit",
					(Image)null,
					(EventHandler)delegate
					{
						Quit();
					}
				}
			}
		};
		tray.ContextMenuStrip = contextMenuStrip;
		tray.MouseClick += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				OpenSettings();
			}
		};
		foregroundCallback = delegate(IntPtr h, uint ev, IntPtr w, int o, int c, uint t, uint ms)
		{
			if (base.IsHandleCreated && !base.IsDisposed)
			{
				BeginInvoke((Action)delegate
				{
					if (!quitting)
					{
						if (w != target)
						{
							InvalidateSession();
						}
						Tick();
					}
				});
			}
		};
		foregroundHook = Native.SetWinEventHook(3u, 3u, IntPtr.Zero, foregroundCallback, 0u, 0u, 0u);
		timer.Interval = 25;
		timer.Tick += delegate
		{
			Tick();
		};
		timer.Start();
		base.FormClosing += delegate(object s, FormClosingEventArgs e)
		{
			if (!quitting && e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
				Hide();
			}
		};
	}

	private static Icon MakeIcon(Color color)
	{
		return AppAssets.StatusIcon(color);
	}

	private void InvalidateSession()
	{
		gate.Reset();
		macroSteps.Clear();
		ring.Hide();
		lastStatus = 0.0;
	}

	public void OpenSettings()
	{
		if (!StartupPending)
		{
			base.ShowInTaskbar = true;
			Show();
			if (base.WindowState == FormWindowState.Minimized)
			{
				base.WindowState = FormWindowState.Normal;
			}
			BringToFront();
			Activate();
		}
	}

	protected override void WndProc(ref Message message)
	{
		if (message.Msg == (int)Activation.Message)
		{
			OpenSettings();
		}
		else
		{
			base.WndProc(ref message);
		}
	}

	public bool Allowed()
	{
		if (!StartupPending && !quitting && !string.IsNullOrEmpty(settings.Trigger) && foregroundHook != IntPtr.Zero && ActiveProfile != null)
		{
			return Native.IsForegroundTarget(target, appFocus.ProfileId, catalog);
		}
		return false;
	}

	public Rectangle OverlayBounds()
	{
		Rectangle workingArea = Screen.FromHandle(target).WorkingArea;
		if (target != IntPtr.Zero && Native.GetWindowRect(target, out var rect))
		{
			return Rectangle.Intersect(workingArea, Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom));
		}
		return workingArea;
	}

	public void LayoutMessage(string message)
	{
		wheelFooter.Text = message;
	}

	private bool ReadTrigger()
	{
		Settings runtimeSettings = RuntimeSettings;
		if (runtimeSettings == null)
		{
			return false;
		}
		bool flag = Native.Down(Native.TriggerCode(runtimeSettings.Trigger), target, appFocus.ProfileId, catalog);
		if (flag)
		{
			return TriggerGate.Matches(runtimeSettings, flag, Native.Down(VirtualKey.Control, target, appFocus.ProfileId, catalog), Native.Down(VirtualKey.Alt, target, appFocus.ProfileId, catalog), Native.Down(VirtualKey.Shift, target, appFocus.ProfileId, catalog));
		}
		return false;
	}

	private void Tick()
	{
		if (StartupPending)
		{
			return;
		}
		if (keyButton.NeedsAttention && keyButton.Visible && base.WindowState != FormWindowState.Minimized)
		{
			keyButton.Invalidate();
		}
		ObserveApplication(Native.ForegroundApplication(catalog));
		double now = Store.Now;
		if (now - lastStatus > 0.4)
		{
			lastStatus = now;
			string activeApplicationName = ActiveApplicationName;
			bool flag = string.IsNullOrEmpty(settings.Trigger) || foregroundHook == IntPtr.Zero;
			tray.Text = "Shortcut Assist: " + (flag ? "Inactive" : ((activeApplicationName == null) ? "Active / waiting" : (activeApplicationName + " / Active")));
			tray.Icon = (flag ? inactiveIcon : (Allowed() ? activeIcon : waitingIcon));
			if (flag)
			{
				statusPill.SetState(StatusPill.State.Inactive, (settings.Trigger ?? "").Length == 0 ? "Set an activation key" : "Wheel is off");
			}
			else if (activeApplicationName == null)
			{
				statusPill.SetState(StatusPill.State.Waiting, "Waiting for a program");
			}
			else
			{
				statusPill.SetState(StatusPill.State.Active, "Active in " + activeApplicationName);
			}
			if (statusPill.Width != Math.Min(280, statusPill.PreferredWidth))
			{
				LayoutWheelScreen();
			}
			if (catalog.ShowMiniHud)
			{
				mini.UpdateStatus(target, flag, ActivationChord());
				mini.KeepAboveWindows();
			}
			else if (mini.Visible)
			{
				mini.Hide();
			}
		}
		if (!Allowed())
		{
			gate.Reset();
			macroSteps.Clear();
			ring.Hide();
			return;
		}
		if (macroSteps.Count > 0)
		{
			if (now >= nextMacroStep)
			{
				PlayNextStep();
			}
			return;
		}
		Settings runtimeSettings = RuntimeSettings;
		if (gate.Sample(Allowed, ReadTrigger))
		{
			if (ring.Visible)
			{
				ring.Hide();
			}
			else
			{
				List<Tool> list = Ranking.Wheel(runtimeSettings);
				if (list.Any((Tool t) => t.Enabled) && Allowed() && Native.GetCursorPos(out var p) && Allowed())
				{
					ring.Open(list, p.X, p.Y, runtimeSettings.Radius);
				}
			}
		}
		if (ring.Visible)
		{
			Native.Point p2;
			if (Native.Down(27, target, appFocus.ProfileId, catalog) || now - ring.Opened > 10.0)
			{
				ring.Hide();
			}
			else if (Allowed() && Native.GetCursorPos(out p2) && Allowed() && ring.DismissAt(new Point(p2.X, p2.Y), now))
			{
				ring.Hide();
			}
		}
	}

	public void Execute(Tool tool)
	{
		if (!Allowed())
		{
			return;
		}
		List<ShortcutSpec> list = ShortcutSequence.Parse(tool.Shortcut);
		if (list == null)
		{
			return;
		}
		macroSteps.Clear();
		foreach (ShortcutSpec item in list)
		{
			macroSteps.Enqueue(item);
		}
		ring.Hide();
		PlayNextStep();
	}

	private void PlayNextStep()
	{
		if (!Native.SendChord(macroSteps.Dequeue(), target, appFocus.ProfileId, catalog))
		{
			macroSteps.Clear();
			LayoutMessage("Playback stopped. Keep the program in focus and release any held modifier keys.");
		}
		nextMacroStep = Store.Now + 0.085;
	}

	public void Shutdown()
	{
		Quit();
	}

	private void Quit()
	{
		if (!quitting)
		{
			quitting = true;
			timer.Stop();
			ring.Close();
			mini.Close();
			if (foregroundHook != IntPtr.Zero)
			{
				Native.UnhookWinEvent(foregroundHook);
			}
			programsMenu.Dispose();
			programIcons.Dispose();
			tray.Visible = false;
			tray.Dispose();
			inactiveIcon.Dispose();
			waitingIcon.Dispose();
			activeIcon.Dispose();
			Close();
		}
	}

	internal bool AddProgram(string path)
	{
		path = Path.GetFullPath(path);
		if (!Native.IsLocalDrivePath(path) || !File.Exists(path) || !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase) || string.Equals(path, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (catalog.FindExecutable(path) != null)
		{
			return false;
		}
		AppDefinition appDefinition = SupportedApps.ByProcess(Path.GetFileName(path));
		string programName = Path.GetFileNameWithoutExtension(path);
		try
		{
			string fileDescription = FileVersionInfo.GetVersionInfo(path).FileDescription;
			if (!string.IsNullOrWhiteSpace(fileDescription))
			{
				programName = fileDescription.Trim();
			}
		}
		catch (Win32Exception)
		{
		}
		string text = ((appDefinition == null) ? ("app-" + Guid.NewGuid().ToString("N")) : appDefinition.Id);
		Settings settings = new Settings
		{
			AppId = text,
			UiTheme = catalog.UiTheme
		};
		if (text != "fusion")
		{
			settings.Tools.Clear();
		}
		catalog.Wheel.Apply(settings);
		catalog.Activation.Apply(settings);
		WheelAssignments.Ensure(settings);
		AppProfile profile = new AppProfile
		{
			Id = text,
			ProgramName = programName,
			ExecutablePath = path,
			Preferences = settings,
			WheelEnabled = true
		};
		StarterTools.Seed(profile);
		string previous = editingProfileId;
		catalog.Profiles.Add(profile);
		ChooseEditor(text);
		if (!SaveChange(delegate
		{
			catalog.Profiles.Remove(profile);
			ChooseEditor(previous);
		}))
		{
			return false;
		}
		RebuildProgramTabs();
		ResetEditor();
		return true;
	}

	internal bool RemoveProgram(AppProfile profile)
	{
		int index = catalog.Profiles.IndexOf(profile);
		if (index < 0)
		{
			return false;
		}
		string previous = editingProfileId;
		catalog.Profiles.RemoveAt(index);
		ChooseEditor(previous);
		if (!SaveChange(delegate
		{
			catalog.Profiles.Insert(index, profile);
			ChooseEditor(previous);
		}))
		{
			return false;
		}
		if (appFocus.ProfileId == profile.Id)
		{
			ObserveApplication(null);
		}
		RebuildProgramTabs();
		ResetEditor();
		Tick();
		return true;
	}

	internal bool ImportShortcuts(AppProfile profile, IEnumerable<ShortcutPreset> shortcuts, bool fillEmptySlots = false)
	{
		if (!catalog.Profiles.Contains(profile))
		{
			return false;
		}
		Settings preferences = profile.Preferences;
		List<ShortcutPreset> list = ShortcutDiscovery.NewShortcuts(preferences, shortcuts);
		if (list.Count == 0)
		{
			return false;
		}
		List<Tool> tools = list.Select((ShortcutPreset preset) => new Tool
		{
			Label = preset.Name,
			Shortcut = preset.Chord
		}).ToList();
		List<ShortcutPreset> obj = (fillEmptySlots ? ShortcutSuggestions.For(profile, list) : new List<ShortcutPreset>());
		List<string> previousSlots = preferences.WheelSlots.ToList();
		preferences.Tools.AddRange(tools);
		foreach (ShortcutPreset item in obj)
		{
			int num = preferences.WheelSlots.IndexOf(null);
			if (num >= 0 && num < preferences.Count)
			{
				preferences.WheelSlots[num] = tools[list.IndexOf(item)].Id;
				continue;
			}
			break;
		}
		if (!SaveChange(delegate
		{
			foreach (Tool item2 in tools)
			{
				preferences.Tools.Remove(item2);
			}
			preferences.WheelSlots = previousSlots;
		}))
		{
			return false;
		}
		if (profile.Id == editingProfileId)
		{
			search.Clear();
			RefreshToolList();
			wheelEditor.Invalidate();
		}
		if (RuntimeSettings == preferences)
		{
			InvalidateSession();
		}
		return true;
	}

	private void ShowProgramManager()
	{
		using ProgramManager programManager = new ProgramManager(this);
		programManager.ShowDialog(this);
	}

	internal void FinishStartup()
	{
		StartupPending = false;
		Text = WindowTitle;
		tray.Visible = true;
		OpenSettings();
	}

	internal void ShowUpdateNotice()
	{
		if (!quitting && !base.IsDisposed && !UpdateNotice.WasSeen())
		{
			using (UpdateNotice updateNotice = new UpdateNotice())
			{
				updateNotice.ShowDialog(this);
			}
			UpdateNotice.MarkSeen();
		}
	}

	private void ShowTutorial()
	{
		List<TutorialStep> list = new List<TutorialStep>();
		string description = ((SharedKey.Length == 0) ? "Click Set key to record a key or mouse button. With a configured program in front, use that binding to open the wheel and select a filled slot to run its shortcut." : ("Click the activation key button to change the binding. With a configured program in front, press " + SharedKey + " to open the wheel at the pointer, then select a filled slot."));
		list.Add(new TutorialStep("Set the activation key", description, activationLabel, keyButton));
		Control[] array = appTabs.Where((WheelButton tab) => tab.Visible).Cast<Control>().ToArray();
		if (array.Length != 0)
		{
			list.Add(new TutorialStep("Choose a program", "Select a program on the left to edit its wheel. Each program has its own slots and shortcuts.", array));
		}
		list.Add(new TutorialStep("Manage your programs", "Click Add program to add one by selecting its Windows executable, or to manage and scan your programs. When the list is full, this button shows the rest.", programsButton));
		if (wheelEditor.Visible)
		{
			list.Add(new TutorialStep("Find a tool", "Search by tool name or shortcut key. The tool list shows the shortcuts available for this program.", searchField, toolList));
			list.Add(new TutorialStep("Build your wheel", "Drag a tool onto a slot, or select a slot and click a tool. Drag filled slots to reorder them. Use Clear wedge to empty the selected slot.", wheelPanel));
			list.Add(new TutorialStep("Change the slot count", "Use + or − to resize this program’s wheel. Removing slots hides their shortcuts. Add the slots back to restore them.", removeSlot, slotCount, addSlot));
			list.Add(new TutorialStep("Add a custom shortcut", "Type or record a shortcut or a sequence of keys. Select a slot first to assign it immediately. Use the − button to enter delete mode.", addCustom, deleteTools));
		}
		list.Add(new TutorialStep("Make it yours", "Open Settings to switch between light and dark. In Advanced, change the diameter of the wheel that appears at your pointer.", gear));
		list.Add(new TutorialStep("Mini HUD", "The Mini HUD sits in a bottom corner of the desktop and shows the active program or wheel status. Click it to open Shortcut Assist. In Settings, turn it on or off and choose its corner under Advanced.", gear)
		{
			ShowsMiniHud = true
		});
		list.Add(new TutorialStep("Exit Shortcut Assist", "Use Exit app to close Shortcut Assist completely. The window’s X hides the editor and leaves the shortcut wheel running.", exitButton));
		using TutorialDialog tutorialDialog = new TutorialDialog(this, list);
		tutorialDialog.ShowDialog(this);
	}

	internal bool SetLightMode(bool light, bool persist = true)
	{
		string previous = catalog.UiTheme;
		catalog.UiTheme = (light ? "Light" : "Dark");
		foreach (AppProfile profile in catalog.Profiles)
		{
			profile.Preferences.UiTheme = catalog.UiTheme;
		}
		if (persist && !SaveChange(delegate
		{
			catalog.UiTheme = previous;
			foreach (AppProfile profile2 in catalog.Profiles)
			{
				profile2.Preferences.UiTheme = previous;
			}
		}))
		{
			return false;
		}
		WheelVisual.Light = light;
		WheelVisual.Recolor(this);
		RefreshSelection();
		ring.Invalidate();
		mini.Invalidate();
		return true;
	}

	internal bool SetSharedKey(string chord)
	{
		SharedActivation sharedActivation = (string.IsNullOrWhiteSpace(chord) ? new SharedActivation
		{
			Trigger = ""
		} : SharedActivation.Parse(chord));
		SharedActivation sharedActivation2 = sharedActivation;
		if (sharedActivation2 == null)
		{
			return false;
		}
		SharedActivation previous = catalog.Activation;
		catalog.Activation = sharedActivation2;
		catalog.ApplyActivation();
		RefreshEmptyEditorSettings();
		if (!SaveChange(delegate
		{
			catalog.Activation = previous;
			catalog.ApplyActivation();
			RefreshEmptyEditorSettings();
		}))
		{
			return false;
		}
		RefreshActivationButton();
		InvalidateSession();
		return true;
	}

	internal void SetHudVisible(bool visible)
	{
		bool previous = catalog.ShowMiniHud;
		catalog.ShowMiniHud = visible;
		if (SaveChange(delegate
		{
			catalog.ShowMiniHud = previous;
		}))
		{
			if (!visible)
			{
				mini.Hide();
			}
			lastStatus = 0.0;
			Tick();
		}
	}

	internal void SetHudCorner(string corner)
	{
		mini.SetAnchor(corner);
		lastStatus = 0.0;
		Tick();
	}

	internal void SetSlotCount(int slots)
	{
		if (editingProfileId == null || slots < 1 || slots > 12 || slots == settings.Count)
		{
			return;
		}
		Settings profile = settings;
		int previous = profile.Count;
		profile.Count = slots;
		if (SaveChange(delegate
		{
			profile.Count = previous;
		}))
		{
			if (RuntimeSettings == profile)
			{
				ring.Hide();
			}
			wheelEditor.SelectSlot(wheelEditor.SelectedSlot);
		}
	}

	internal void SetWheelSize(int diameter)
	{
		if (diameter >= 160 && diameter <= 800)
		{
			SharedWheel previous = catalog.Wheel;
			SharedWheel sharedWheel = SharedWheel.From(settings);
			sharedWheel.Radius = diameter / 2;
			catalog.Wheel = sharedWheel;
			catalog.ApplySharedWheel();
			RefreshEmptyEditorSettings();
			if (SaveChange(delegate
			{
				catalog.Wheel = previous;
				catalog.ApplySharedWheel();
				RefreshEmptyEditorSettings();
			}))
			{
				ring.Hide();
				wheelEditor.Invalidate();
			}
		}
	}

	private static Label Copy(string text, float size, bool bold = false)
	{
		return new Label
		{
			Text = text,
			Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
			ForeColor = WheelVisual.Ink,
			TextAlign = ContentAlignment.MiddleLeft,
			UseMnemonic = false
		};
	}

	private void BuildWheelScreen()
	{
		SetStyle(ControlStyles.ResizeRedraw, value: true);
		SuspendLayout();
		BackColor = WheelVisual.Background;
		ForeColor = WheelVisual.Ink;
		headerMark = new BrandMark
		{
			BackColor = BackColor,
			Tint = UiPalette.Orange
		};
		wordmark = Copy("Shortcut Assist", 12.5f, bold: true);
		base.Controls.AddRange(new Control[2] { headerMark, wordmark });
		headerMark.Cursor = Cursors.Default;
		programsHeading = Copy("PROGRAMS", 8.5f, bold: true);
		programsHeading.ForeColor = WheelVisual.Muted;
		statusPill = new StatusPill();
		base.Controls.AddRange(new Control[2] { programsHeading, statusPill });
		programsButton = new WheelButton("+  Add program")
		{
			Font = new Font("Segoe UI", 9.5f),
			AccessibleName = "Add or manage programs"
		};
		programsButton.Click += delegate
		{
			if (visibleProgramCount < appTabs.Count)
			{
				ShowProgramsMenu();
			}
			else
			{
				ShowProgramManager();
			}
		};
		base.Controls.Add(programsButton);
		RebuildProgramTabs();
		activationLabel = Copy("Activation key", 9.5f);
		activationLabel.ForeColor = WheelVisual.Muted;
		activationLabel.TextAlign = ContentAlignment.MiddleRight;
		keyButton = new WheelButton("")
		{
			Font = new Font("Segoe UI", 9f, FontStyle.Bold),
			AccessibleName = "Change shared activation key"
		};
		RefreshActivationButton();
		gear = new WheelButton("\ue713")
		{
			Font = new Font("Segoe MDL2 Assets", 13f),
			AccessibleName = "Settings"
		};
		keyButton.Click += delegate
		{
			ShowPreferences();
		};
		gear.Click += delegate
		{
			ShowPreferences();
		};
		tutorialButton = new WheelButton("?")
		{
			Font = new Font("Segoe UI", 12f, FontStyle.Bold),
			AccessibleName = "Shortcut Assist tutorial"
		};
		tutorialButton.Click += delegate
		{
			ShowTutorial();
		};
		base.Controls.AddRange(new Control[2] { tutorialButton, gear });
		wheelPanel = new SurfacePanel();
		toolsPanel = new SurfacePanel();
		base.Controls.AddRange(new Control[4] { activationLabel, keyButton, wheelPanel, toolsPanel });
		wheelTitle = Copy("", 19f, bold: true);
		wheelTitle.AutoEllipsis = true;
		exitButton = new WheelButton("Exit app")
		{
			PowerIcon = true,
			SelectedAccent = true,
			AccessibleName = "Exit Shortcut Assist",
			AccessibleDescription = "Closes Shortcut Assist, the Mini HUD, and the tray icon."
		};
		exitButton.Click += delegate
		{
			Quit();
		};
		wheelEditor = new WheelEditor(() => settings)
		{
			BackColor = WheelVisual.Surface
		};
		wheelEditor.SlotSelected += delegate
		{
			RefreshSelection();
		};
		wheelEditor.ToolDropped += delegate(SlotDrag drag, int slot)
		{
			AssignChoice(drag.Choice, slot, drag.SourceSlot);
		};
		selectionLabel = Copy("", 10f, bold: true);
		selectionLabel.AutoEllipsis = true;
		wheelFooter = Copy("", 10f);
		wheelFooter.ForeColor = WheelVisual.Muted;
		wheelFooter.AutoEllipsis = true;
		clearSlot = new WheelButton("Clear wedge")
		{
			Font = new Font("Segoe UI", 9.5f)
		};
		clearSlot.Click += delegate
		{
			ClearSelectedSlot();
		};
		removeSlot = new WheelButton("−")
		{
			AccessibleName = "Remove the last slot from this wheel"
		};
		addSlot = new WheelButton("+")
		{
			AccessibleName = "Add a slot to this wheel"
		};
		removeSlot.Click += delegate
		{
			SetSlotCount(settings.Count - 1);
		};
		addSlot.Click += delegate
		{
			SetSlotCount(settings.Count + 1);
		};
		slotCount = Copy("", 9f, bold: true);
		slotCount.TextAlign = ContentAlignment.MiddleCenter;
		base.Controls.Add(exitButton);
		wheelPanel.Controls.AddRange(new Control[8] { wheelTitle, wheelEditor, selectionLabel, wheelFooter, clearSlot, removeSlot, slotCount, addSlot });
		toolsTitle = Copy("", 17f, bold: true);
		searchField = new SearchField();
		search = searchField.Input;
		search.TextChanged += delegate
		{
			RefreshToolList();
		};
		emptySearch = Copy("No matching tools", 11f);
		emptySearch.ForeColor = WheelVisual.Muted;
		toolList = new ToolList(() => settings);
		toolList.ToolClicked += delegate(ToolChoice choice)
		{
			if (wheelEditor.SelectedSlot < 0)
			{
				wheelFooter.Text = "Select a slot on the wheel, then click a tool.";
			}
			else
			{
				AssignChoice(choice, wheelEditor.SelectedSlot);
			}
		};
		toolList.ToolDeleted += delegate(ToolChoice choice)
		{
			DeleteTool(choice);
		};
		addCustom = new WheelButton("+  Add custom shortcut");
		addCustom.Click += delegate
		{
			ShowCustomShortcut();
		};
		deleteTools = new WheelButton("−")
		{
			AccessibleName = "Delete tools"
		};
		deleteTools.Click += delegate
		{
			SetDeleteMode(!toolList.DeleteMode);
		};
		scanButton = new WheelButton("Scan")
		{
			Font = new Font("Segoe UI", 9.5f),
			AccessibleName = "Scan this program for shortcuts"
		};
		scanButton.Click += delegate
		{
			ScanEditingProgram();
		};
		toolsPanel.Controls.AddRange(new Control[7] { toolsTitle, scanButton, searchField, toolList, emptySearch, addCustom, deleteTools });
		ResumeLayout(performLayout: false);
		LayoutWheelScreen();
		ResetEditor();
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		Native.TitleTheme(base.Handle, LightMode ? "Light" : "Dark");
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		LayoutWheelScreen();
		Invalidate(invalidateChildren: true);
	}

	private void RebuildProgramTabs()
	{
		foreach (WheelButton appTab in appTabs)
		{
			base.Controls.Remove(appTab);
			appTab.Dispose();
		}
		appTabs.Clear();
		foreach (AppProfile installedProgram in InstalledPrograms)
		{
			AppDefinition app = installedProgram.Definition();
			WheelButton wheelButton = new WheelButton(app.Name)
			{
				Badge = app.Badge,
				ProgramImage = programIcons.Get(installedProgram),
				Font = new Font("Segoe UI", 10f, FontStyle.Bold),
				Accent = UiPalette.ForApp(app.Id),
				Name = app.Id,
				AccessibleName = app.Name
			};
			wheelButton.Click += delegate
			{
				SelectAppProfile(app.Id);
			};
			appTabs.Add(wheelButton);
			base.Controls.Add(wheelButton);
		}
		LayoutWheelScreen();
	}

	private void ShowProgramsMenu()
	{
		while (programsMenu.Items.Count > 0)
		{
			ToolStripItem toolStripItem = programsMenu.Items[0];
			programsMenu.Items.RemoveAt(0);
			toolStripItem.Dispose();
		}
		foreach (WheelButton item in appTabs.Skip(visibleProgramCount))
		{
			string id = item.Name;
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(item.Text)
			{
				Checked = (id == editingProfileId),
				Image = item.ProgramImage
			};
			toolStripMenuItem.Click += delegate
			{
				SelectOverflowProgram(id);
			};
			programsMenu.Items.Add(toolStripMenuItem);
		}
		if (programsMenu.Items.Count > 0)
		{
			programsMenu.Items.Add(new ToolStripSeparator());
		}
		programsMenu.Items.Add("Manage programs…", null, delegate
		{
			ShowProgramManager();
		});
		programsMenu.Show(programsButton, new Point(0, programsButton.Height));
	}

	private void SelectOverflowProgram(string id)
	{
		int index = catalog.Profiles.FindIndex((AppProfile candidate) => candidate.Id == id);
		if (index < 0)
		{
			return;
		}
		if (index < visibleProgramCount || index == 0)
		{
			SelectAppProfile(id);
			return;
		}
		string previous = editingProfileId;
		AppProfile profile = catalog.Profiles[index];
		catalog.Profiles.RemoveAt(index);
		catalog.Profiles.Insert(0, profile);
		ChooseEditor(id);
		if (SaveChange(delegate
		{
			catalog.Profiles.RemoveAt(0);
			catalog.Profiles.Insert(index, profile);
			ChooseEditor(previous);
		}))
		{
			RebuildProgramTabs();
			ResetEditor();
		}
	}

	/// <summary>
	/// Lays out the editor: a header across the top, programs in a sidebar on the left,
	/// the wheel in the middle and the tool library on the right.
	/// </summary>
	private void LayoutWheelScreen()
	{
		if (addCustom == null)
		{
			return;
		}
		const int margin = 16;
		const int gap = 16;
		const int headerHeight = 64;
		int width = base.ClientSize.Width;
		int height = base.ClientSize.Height;
		SuspendLayout();

		// Header: brand on the left; status, activation key, help, settings and exit on the right.
		headerMark.SetBounds(margin + 2, 14, 34, 36);
		wordmark.SetBounds(headerMark.Right + 8, 14, 170, 36);
		exitButton.SetBounds(width - margin - 116, 12, 116, 40);
		gear.SetBounds(exitButton.Left - 44, 14, 36, 36);
		tutorialButton.SetBounds(gear.Left - 44, 14, 36, 36);
		int keyWidth = Math.Max(44, Math.Min(155, TextRenderer.MeasureText(keyButton.Text, keyButton.Font).Width + 18));
		keyButton.SetBounds(tutorialButton.Left - 16 - keyWidth, 16, keyWidth, 32);
		int labelWidth = TextRenderer.MeasureText(activationLabel.Text, activationLabel.Font).Width + 4;
		activationLabel.SetBounds(keyButton.Left - 8 - labelWidth, 16, labelWidth, 32);
		int pillWidth = Math.Min(280, statusPill.PreferredWidth);
		int pillLeft = activationLabel.Left - 20 - pillWidth;
		statusPill.Visible = pillLeft > wordmark.Right + 8;
		statusPill.SetBounds(pillLeft, 17, pillWidth, 30);

		int top = headerHeight + 8;
		int bodyHeight = height - top - margin;

		// Sidebar: one row per program, then Add program (or More programs when they do not all fit).
		int sideWidth = (width >= 1100) ? 210 : 180;
		programsHeading.SetBounds(margin + 8, top, sideWidth - 8, 24);
		const int tabHeight = 42;
		const int tabGap = 6;
		int tabTop = top + 30;
		int roomForTabs = height - margin - 52 - tabTop;
		visibleProgramCount = Math.Min(appTabs.Count, Math.Max(0, (roomForTabs + tabGap) / (tabHeight + tabGap)));
		for (int i = 0; i < appTabs.Count; i++)
		{
			appTabs[i].Visible = i < visibleProgramCount;
			if (i < visibleProgramCount)
			{
				appTabs[i].SetBounds(margin, tabTop + i * (tabHeight + tabGap), sideWidth, tabHeight);
			}
		}
		bool overflow = visibleProgramCount < appTabs.Count;
		programsButton.Text = overflow ? "+  More programs" : "+  Add program";
		programsButton.SetBounds(margin, tabTop + visibleProgramCount * (tabHeight + tabGap) + 6, sideWidth, 40);
		programsButton.SelectedAccent = appTabs.Skip(visibleProgramCount).Any((WheelButton tab) => tab.Name == editingProfileId);
		programsButton.Accent = UiPalette.ForApp(editingProfileId);
		programsButton.Invalidate();

		// Tool library on the right.
		int libraryWidth = Math.Max(300, Math.Min(400, (int)((double)width * 0.27)));
		int libraryLeft = width - margin - libraryWidth;
		toolsPanel.SetBounds(libraryLeft, top, libraryWidth, bodyHeight);
		toolsTitle.SetBounds(17, 12, libraryWidth - 34 - 88, 40);
		scanButton.SetBounds(libraryWidth - 17 - 80, 16, 80, 32);
		searchField.SetBounds(17, 60, libraryWidth - 34, 36);
		toolList.SetBounds(15, 105, libraryWidth - 30, bodyHeight - 166);
		emptySearch.SetBounds(23, 110, libraryWidth - 46, 40);
		addCustom.SetBounds(17, bodyHeight - 49, libraryWidth - 78, 34);
		deleteTools.SetBounds(libraryWidth - 53, bodyHeight - 49, 36, 34);

		// Wheel in the middle: title and hint, slot count, the wheel, then the selected wedge.
		int wheelLeft = margin + sideWidth + gap;
		int wheelWidth = libraryLeft - gap - wheelLeft;
		wheelPanel.SetBounds(wheelLeft, top, wheelWidth, bodyHeight);
		bool large = base.WindowState == FormWindowState.Maximized || width >= 1500;
		int stepWidth = large ? 44 : 34;
		int countWidth = large ? 78 : 62;
		int stepHeight = large ? 38 : 32;
		int stepTop = 34 - stepHeight / 2;
		addSlot.SetBounds(wheelWidth - 22 - stepWidth, stepTop, stepWidth, stepHeight);
		slotCount.SetBounds(addSlot.Left - countWidth, stepTop, countWidth, stepHeight);
		removeSlot.SetBounds(slotCount.Left - stepWidth, stepTop, stepWidth, stepHeight);
		SetSlotFont(removeSlot, large ? 13 : 10);
		SetSlotFont(slotCount, large ? 11 : 9);
		SetSlotFont(addSlot, large ? 13 : 10);
		wheelTitle.SetBounds(20, 12, Math.Max(60, removeSlot.Left - 32), 42);
		wheelFooter.SetBounds(22, 54, wheelWidth - 44, 24);
		wheelEditor.SetBounds(8, 88, wheelWidth - 16, bodyHeight - 88 - 72);
		selectionLabel.SetBounds(22, bodyHeight - 56, wheelWidth - 170, 34);
		clearSlot.SetBounds(wheelWidth - 22 - 116, bodyHeight - 56, 116, 34);
		ResumeLayout(performLayout: false);
	}

	private void ScanEditingProgram()
	{
		AppProfile profile = catalog.Find(editingProfileId);
		if (profile == null)
		{
			return;
		}
		using ShortcutDiscoveryDialog dialog = new ShortcutDiscoveryDialog(this, profile);
		dialog.ShowDialog(this);
	}

	private static void SetSlotFont(Control control, float size)
	{
		Font font = control.Font;
		if (font.Size != size)
		{
			control.Font = new Font("Segoe UI", size, FontStyle.Bold);
			font.Dispose();
		}
	}

	private void RefreshActivationButton()
	{
		string text = ActivationChord();
		keyButton.NeedsAttention = text.Length == 0;
		keyButton.Text = (keyButton.NeedsAttention ? "Set key" : text);
		LayoutWheelScreen();
		keyButton.Invalidate();
	}

	private void ResetEditor()
	{
		LayoutWheelScreen();
		foreach (WheelButton appTab in appTabs)
		{
			appTab.SelectedAccent = appTab.Name == editingProfileId;
			appTab.Invalidate();
		}
		AppProfile appProfile = catalog.Find(editingProfileId);
		bool flag = appProfile != null;
		toolsTitle.Text = (flag ? (((editingProfileId == "fusion") ? "Fusion" : appProfile.Definition().Name) + " tools") : "Programs");
		toolsTitle.AutoEllipsis = true;
		wheelTitle.Text = (flag ? (appProfile.Definition().Name + " wheel") : "No program selected");
		scanButton.Visible = flag;
		wheelEditor.Visible = flag;
		searchField.Visible = flag;
		toolList.Visible = flag;
		addCustom.Visible = flag;
		deleteTools.Visible = flag;
		SetDeleteMode(enabled: false);
		search.Clear();
		int num = Ranking.Wheel(settings).FindIndex((Tool t) => !t.Enabled);
		wheelEditor.SelectSlot(flag ? num : (-1));
		RefreshToolList();
	}

	private static bool SameChoice(Tool tool, ToolChoice choice)
	{
		if (string.Equals(tool.Label, choice.Label, StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(tool.Shortcut, choice.Shortcut, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private IEnumerable<ToolChoice> Choices()
	{
		foreach (Tool item in settings.Tools.Where((Tool t) => !string.IsNullOrWhiteSpace(t.Label) && ShortcutSequence.Parse(t.Shortcut) != null))
		{
			yield return new ToolChoice(item.Id, item.Label, item.Shortcut);
		}
		ShortcutPreset[] array = ShortcutPreset.ForApp(settings.AppId);
		ShortcutPreset[] array2 = array;
		foreach (ShortcutPreset shortcutPreset in array2)
		{
			ToolChoice choice = new ToolChoice(null, shortcutPreset.Name, shortcutPreset.Chord);
			if ((settings.HiddenPresets == null || !settings.HiddenPresets.Contains(choice.PresetKey, StringComparer.OrdinalIgnoreCase)) && !settings.Tools.Any((Tool t) => SameChoice(t, choice)))
			{
				yield return choice;
			}
		}
	}

	private void RefreshToolList()
	{
		string filter = search.Text.Trim();
		ToolChoice[] array = (from t in Choices()
			where t.Label.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 || t.Shortcut.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
			select t).ToArray();
		toolList.ReplaceRows(array);
		emptySearch.Text = ((editingProfileId == null) ? "Add a program from the … menu." : "No matching tools");
		emptySearch.Visible = editingProfileId == null || array.Length == 0;
		emptySearch.BringToFront();
		RefreshSelection();
	}

	private void RefreshSelection()
	{
		int selectedSlot = wheelEditor.SelectedSlot;
		Tool tool = ((selectedSlot >= 0 && selectedSlot < settings.Count) ? Ranking.Wheel(settings)[selectedSlot] : null);
		bool flag = tool?.Enabled ?? false;
		selectionLabel.Text = ((selectedSlot < 0) ? "" : ("Slot " + (selectedSlot + 1) + "  ·  " + (flag ? tool.Label : "Empty")));
		selectionLabel.ForeColor = WheelVisual.AccentText(UiPalette.ForApp(editingProfileId));
		wheelFooter.Text = ((editingProfileId == null) ? "Choose … to add a program." : ((selectedSlot < 0) ? "Drag a tool onto the wheel, or select a slot." : (flag ? "Click a tool to replace it, or drag to rearrange." : "Click a tool to assign it, or drag it here.")));
		if (toolList.DeleteMode)
		{
			wheelFooter.Text = "Click the − beside a tool to delete it.";
		}
		clearSlot.Visible = selectedSlot >= 0;
		clearSlot.Enabled = flag;
		WheelButton wheelButton = removeSlot;
		Label label = slotCount;
		bool flag3 = (addSlot.Visible = editingProfileId != null);
		bool flag4 = flag3;
		flag3 = (label.Visible = flag4);
		bool visible = flag3;
		wheelButton.Visible = visible;
		removeSlot.Enabled = settings.Count > 1;
		addSlot.Enabled = settings.Count < 12;
		slotCount.Text = settings.Count + ((settings.Count == 1) ? " slot" : " slots");
		toolList.AssignedId = (flag ? tool.Id : null);
		toolList.Invalidate();
	}

	internal bool AssignChoice(ToolChoice choice, int slot, int sourceSlot = -1)
	{
		if (editingProfileId == null || slot < 0 || slot >= settings.Count || ShortcutSequence.Parse(choice.Shortcut) == null)
		{
			return false;
		}
		Tool tool = ((choice.Id == null) ? settings.Tools.FirstOrDefault((Tool t) => SameChoice(t, choice)) : settings.Tools.FirstOrDefault((Tool t) => t.Id == choice.Id));
		if (choice.Id != null && tool == null)
		{
			return false;
		}
		if (sourceSlot >= 0 && (sourceSlot >= settings.Count || settings.WheelSlots[sourceSlot] != choice.Id))
		{
			return false;
		}
		bool added = tool == null;
		if (added)
		{
			tool = new Tool
			{
				Label = choice.Label,
				Shortcut = choice.Shortcut
			};
			settings.Tools.Add(tool);
		}
		List<string> previousSlots = settings.WheelSlots.ToList();
		bool previouslyEnabled = tool.Enabled;
		if (!WheelAssignments.Assign(settings, tool.Id, slot, sourceSlot >= 0))
		{
			return false;
		}
		if (!SaveChange(delegate
		{
			settings.WheelSlots = previousSlots;
			tool.Enabled = previouslyEnabled;
			if (added)
			{
				settings.Tools.Remove(tool);
			}
		}))
		{
			return false;
		}
		wheelEditor.SelectSlot(slot);
		if (added)
		{
			RefreshToolList();
		}
		return true;
	}

	private void SetDeleteMode(bool enabled)
	{
		toolList.DeleteMode = enabled;
		deleteTools.SelectedAccent = enabled;
		deleteTools.AccessibleName = (enabled ? "Finish deleting tools" : "Delete tools");
		deleteTools.Invalidate();
		addCustom.Enabled = !enabled;
		RefreshSelection();
	}

	internal bool DeleteTool(ToolChoice choice)
	{
		if (editingProfileId == null)
		{
			return false;
		}
		int toolIndex = ((choice.Id == null) ? (-1) : settings.Tools.FindIndex((Tool candidate) => candidate.Id == choice.Id));
		if (choice.Id != null && toolIndex < 0)
		{
			return false;
		}
		List<string> previousSlots = settings.WheelSlots.ToList();
		List<string> previousHidden = settings.HiddenPresets;
		Tool tool = ((toolIndex < 0) ? null : settings.Tools[toolIndex]);
		if (tool != null)
		{
			WheelAssignments.Remove(settings, tool.Id);
			settings.Tools.RemoveAt(toolIndex);
		}
		if (ShortcutPreset.ForApp(settings.AppId).Any((ShortcutPreset preset) => string.Equals(ToolChoice.PresetIdentity(preset.Name, preset.Chord), choice.PresetKey, StringComparison.OrdinalIgnoreCase)))
		{
			Settings obj = settings;
			IEnumerable<string> enumerable = previousHidden;
			obj.HiddenPresets = new List<string>(enumerable ?? Enumerable.Empty<string>());
			if (!settings.HiddenPresets.Contains(choice.PresetKey, StringComparer.OrdinalIgnoreCase))
			{
				settings.HiddenPresets.Add(choice.PresetKey);
			}
		}
		if (!SaveChange(delegate
		{
			if (tool != null)
			{
				settings.Tools.Insert(toolIndex, tool);
			}
			settings.WheelSlots = previousSlots;
			settings.HiddenPresets = previousHidden;
		}))
		{
			return false;
		}
		int topIndex = toolList.TopIndex;
		RefreshToolList();
		if (toolList.Items.Count > 0)
		{
			toolList.TopIndex = Math.Min(topIndex, toolList.Items.Count - 1);
		}
		wheelEditor.Invalidate();
		if (RuntimeSettings == settings)
		{
			InvalidateSession();
		}
		return true;
	}

	internal void ClearSelectedSlot()
	{
		int slot = wheelEditor.SelectedSlot;
		if (slot >= 0 && slot < settings.Count && settings.WheelSlots[slot] != null)
		{
			string previous = settings.WheelSlots[slot];
			settings.WheelSlots[slot] = null;
			if (SaveChange(delegate
			{
				settings.WheelSlots[slot] = previous;
			}))
			{
				wheelEditor.SelectSlot(slot);
			}
		}
	}

	private void ShowCustomShortcut()
	{
		using CustomShortcutDialog customShortcutDialog = new CustomShortcutDialog();
		if (customShortcutDialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		ToolChoice choice = customShortcutDialog.Choice;
		int selectedSlot = wheelEditor.SelectedSlot;
		if (selectedSlot >= 0)
		{
			AssignChoice(choice, selectedSlot);
		}
		else if (settings.Tools.FirstOrDefault((Tool t) => SameChoice(t, choice)) == null)
		{
			Tool tool = new Tool
			{
				Label = choice.Label,
				Shortcut = choice.Shortcut
			};
			settings.Tools.Add(tool);
			if (!SaveChange(delegate
			{
				settings.Tools.Remove(tool);
			}))
			{
				return;
			}
		}
		search.Clear();
		RefreshToolList();
		for (int i = 0; i < toolList.Items.Count; i++)
		{
			ToolChoice toolChoice = (ToolChoice)toolList.Items[i];
			if (toolChoice.Label == choice.Label && toolChoice.Shortcut == choice.Shortcut)
			{
				toolList.SelectedIndex = i;
				break;
			}
		}
	}

	private void ShowPreferences()
	{
		using PreferencesDialog preferencesDialog = new PreferencesDialog(this);
		preferencesDialog.ShowDialog(this);
	}
}
