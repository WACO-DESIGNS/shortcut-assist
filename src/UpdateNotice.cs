using System;
using System.ComponentModel;
using System.IO;

namespace FusionAssist;

internal sealed class UpdateNotice : WheelDialog
{
	internal const string Version = "1.6";

	private const string SeenFile = "update-notice.json";

	private const string NoticeId = "1.6-starter-wheel";

	internal UpdateNotice()
		: base("What’s new in v1.6", 510, 280)
	{
		LabelAt("Scan shortcuts and set up a starter wheel", 20, 15, 470, 31, bold: true);
		LabelAt("Open the program and choose … → Manage programs → Scan shortcuts. Review what the scan finds, then click Add selected to import it.", 20, 50, 470, 58);
		LabelAt("The scan can suggest tools for your wheel. Leave the option checked to fill empty slots with the suggestions.", 20, 110, 470, 55);
		LabelAt("Scanning is experimental. If it misses a shortcut, use Add custom shortcut to enter it manually.", 20, 168, 470, 54);
		base.AcceptButton = (base.CancelButton = ButtonAt("Got it", 380, 232, 110, base.Close));
	}

	internal static bool WasSeen()
	{
		try
		{
			return Store.Read<string>("update-notice.json") == "1.6-starter-wheel";
		}
		catch (IOException)
		{
			return false;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
		catch (ArgumentException)
		{
			return false;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	internal static void MarkSeen()
	{
		try
		{
			Store.Write("update-notice.json", "1.6-starter-wheel");
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		catch (Win32Exception)
		{
		}
	}
}
