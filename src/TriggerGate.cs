using System;

namespace FusionAssist;

public class TriggerGate
{
	private bool primed;

	private bool previous;

	public static bool Matches(Settings s, bool key, bool ctrl, bool alt, bool shift)
	{
		int num = Native.TriggerCode(s.Trigger);
		if (key && (num == 17 || s.Ctrl == ctrl) && (num == 18 || s.Alt == alt))
		{
			if (num != 16)
			{
				return s.Shift == shift;
			}
			return true;
		}
		return false;
	}

	public void Reset()
	{
		primed = false;
		previous = false;
	}

	public bool Sample(Func<bool> allowed, Func<bool> read)
	{
		if (!allowed())
		{
			Reset();
			return false;
		}
		bool flag = read();
		if (!primed)
		{
			primed = true;
			previous = flag;
			return false;
		}
		bool result = flag && !previous;
		previous = flag;
		return result;
	}
}
