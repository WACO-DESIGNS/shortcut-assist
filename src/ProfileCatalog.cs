using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FusionAssist;

public class ProfileCatalog
{
	internal const int CompleteProgramListVersion = 5;

	private const int PerProgramSlotsVersion = 6;

	public int Version { get; set; }

	public string UiTheme { get; set; }

	public string LastEditedId { get; set; }

	public List<AppProfile> Profiles { get; set; }

	public bool ShowDetectionNotifications { get; set; }

	public SharedWheel Wheel { get; set; }

	public SharedActivation Activation { get; set; }

	public bool ShowMiniHud { get; set; }

	public ProfileCatalog()
	{
		ShowMiniHud = true;
		Version = 2;
		Profiles = new List<AppProfile>();
		LastEditedId = "fusion";
		UiTheme = "Dark";
		ShowDetectionNotifications = true;
	}

	public AppProfile Find(string id)
	{
		return Profiles.FirstOrDefault((AppProfile p) => p != null && p.Id == id);
	}

	internal AppProfile FindExecutable(string path)
	{
		AppDefinition appDefinition = SupportedApps.ByProcess(Path.GetFileName(path));
		if (appDefinition == null)
		{
			return Profiles.FirstOrDefault((AppProfile p) => string.Equals(p.ExecutablePath, path, StringComparison.OrdinalIgnoreCase));
		}
		return Find(appDefinition.Id);
	}

	internal string MatchProcess(string process, Func<string> readPath)
	{
		AppDefinition appDefinition = SupportedApps.ByProcess(process);
		if (appDefinition != null)
		{
			if (Find(appDefinition.Id) != null)
			{
				return appDefinition.Id;
			}
			return null;
		}
		string text = null;
		foreach (AppProfile profile in Profiles)
		{
			AppDefinition appDefinition2 = profile.Definition();
			if (profile.ExecutablePath != null && string.Equals(appDefinition2.Process, process, StringComparison.OrdinalIgnoreCase))
			{
				if (text == null)
				{
					text = readPath() ?? "";
				}
				if (string.Equals(text, profile.ExecutablePath, StringComparison.OrdinalIgnoreCase))
				{
					return profile.Id;
				}
			}
		}
		return null;
	}

	public static ProfileCatalog Create(Settings fusion)
	{
		ProfileCatalog profileCatalog = new ProfileCatalog
		{
			UiTheme = fusion.UiTheme
		};
		AppDefinition[] all = SupportedApps.All;
		foreach (AppDefinition appDefinition in all)
		{
			Settings settings = ((appDefinition.Id == "fusion") ? fusion : Store.Json.Deserialize<Settings>(Store.Json.Serialize(fusion)));
			settings.AppId = appDefinition.Id;
			if (appDefinition.Id != "fusion")
			{
				settings.Tools = new List<Tool>();
				settings.WheelSlots = null;
			}
			profileCatalog.Profiles.Add(new AppProfile
			{
				Id = appDefinition.Id,
				WheelEnabled = true,
				Preferences = settings
			});
		}
		return profileCatalog;
	}

	public void Normalize(Settings legacyFusion)
	{
		if (Profiles == null)
		{
			Profiles = new List<AppProfile>();
		}
		Profiles = (from p in Profiles
			where p != null && p.Definition() != null
			group p by p.Id into g
			select g.First()).ToList();
		ProfileCatalog profileCatalog = Create(legacyFusion);
		AppDefinition[] all = SupportedApps.All;
		foreach (AppDefinition appDefinition in all)
		{
			AppProfile appProfile = Find(appDefinition.Id);
			if (appProfile == null && Version < 5)
			{
				Profiles.Add(profileCatalog.Find(appDefinition.Id));
			}
			else if (appProfile != null && appProfile.Preferences == null)
			{
				appProfile.Preferences = profileCatalog.Find(appDefinition.Id).Preferences;
			}
		}
		Profiles.RemoveAll((AppProfile profile) => profile.Removed);
		foreach (AppProfile profile in Profiles)
		{
			Settings settings = profile.Preferences;
			if (settings == null)
			{
				Settings obj = new Settings
				{
					Tools = new List<Tool>()
				};
				Settings settings2 = obj;
				profile.Preferences = obj;
				settings = settings2;
			}
			Settings settings3 = settings;
			if (settings3.Tools == null)
			{
				settings3.Tools = new List<Tool>();
			}
			if (Version < 6 && Wheel != null && Wheel.Count > 0)
			{
				settings3.Count = Wheel.Count;
			}
			settings3.Count = Math.Max(1, Math.Min(12, settings3.Count));
			settings3.Radius = Math.Max(80, Math.Min(400, settings3.Radius));
			settings3.AppId = profile.Id;
			WheelAssignments.Ensure(settings3);
		}
		if (Find(LastEditedId) == null)
		{
			LastEditedId = Profiles.Select((AppProfile p) => p.Id).FirstOrDefault();
		}
		UiTheme = (UiPalette.For(UiTheme).Dark ? "Dark" : "Light");
		if (Wheel == null)
		{
			Wheel = SharedWheel.From((Find("fusion") == null) ? legacyFusion : Find("fusion").Preferences);
		}
		ApplySharedWheel();
		foreach (AppProfile profile2 in Profiles)
		{
			profile2.Preferences.UiTheme = UiTheme;
			StarterTools.Seed(profile2);
		}
		if (Activation == null)
		{
			Activation = SharedActivation.From((Find(LastEditedId) == null) ? legacyFusion : Find(LastEditedId).Preferences);
		}
		ApplyActivation();
		foreach (AppProfile profile3 in Profiles)
		{
			profile3.WheelEnabled = true;
		}
		Version = 6;
	}

	public void ApplySharedWheel()
	{
		if (Wheel == null)
		{
			return;
		}
		foreach (AppProfile profile in Profiles)
		{
			Wheel.Apply(profile.Preferences);
		}
	}

	public void UpdateSharedWheel(Settings source)
	{
		Wheel = SharedWheel.From(source);
		ApplySharedWheel();
	}

	public void ApplyActivation()
	{
		if (Activation == null)
		{
			return;
		}
		foreach (AppProfile profile in Profiles)
		{
			Activation.Apply(profile.Preferences);
		}
	}

	public void UpdateActivation(Settings source)
	{
		Activation = SharedActivation.From(source);
		ApplyActivation();
	}
}
