using System;

namespace FusionAssist;

public class ProfileFocus
{
	public string ProfileId { get; private set; }

	public IntPtr Window { get; private set; }

	public int Generation { get; private set; }

	public bool Observe(FocusedApplication application)
	{
		string text = ((application != null && !string.IsNullOrEmpty(application.ProfileId) && application.Window != IntPtr.Zero) ? application.ProfileId : null);
		IntPtr intPtr = ((text == null) ? IntPtr.Zero : application.Window);
		int num;
		if (!(text != ProfileId))
		{
			num = ((intPtr != Window) ? 1 : 0);
			if (num == 0)
			{
				goto IL_007b;
			}
		}
		else
		{
			num = 1;
		}
		ProfileId = text;
		Window = intPtr;
		Generation++;
		goto IL_007b;
		IL_007b:
		return (byte)num != 0;
	}
}
