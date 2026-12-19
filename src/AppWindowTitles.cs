using System;

namespace FusionAssist;

/// <summary>Recognizes the main-window titles of this app across all releases.</summary>
internal static class AppWindowTitles
{
	/// <summary>
	/// True when a window title belongs to any release of this app: "Shortcut Assist  /  v1.6" and
	/// every earlier "Shortcut Assist" or "Fusion Assist" title. Without <paramref name="includeLegacy"/>,
	/// the three earliest Fusion Assist releases (v0.1 to v0.1.2) are skipped, as before.
	/// </summary>
	internal static bool Matches(string title, bool includeLegacy)
	{
		if (string.IsNullOrEmpty(title))
		{
			return false;
		}
		if (title.StartsWith("Shortcut Assist  /  v", StringComparison.Ordinal))
		{
			return true;
		}
		if (!title.StartsWith("Fusion Assist  /  v0.", StringComparison.Ordinal))
		{
			return false;
		}
		return includeLegacy || !(title == "Fusion Assist  /  v0.1" || title.StartsWith("Fusion Assist  /  v0.1.", StringComparison.Ordinal));
	}
}
