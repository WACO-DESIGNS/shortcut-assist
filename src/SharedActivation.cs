using System.Windows.Forms;

namespace FusionAssist;

public class SharedActivation
{
	public string Trigger { get; set; }

	public bool Ctrl { get; set; }

	public bool Alt { get; set; }

	public bool Shift { get; set; }

	public static SharedActivation From(Settings s)
	{
		return new SharedActivation
		{
			Trigger = s.Trigger,
			Ctrl = s.Ctrl,
			Alt = s.Alt,
			Shift = s.Shift
		};
	}

	public static SharedActivation Parse(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		string[] array = text.Split('+');
		string text2 = array[array.Length - 1].Trim();
		int num;
		switch (text2)
		{
		default:
			num = ((text2 == "Mouse right") ? 1 : 0);
			break;
		case "Mouse middle":
		case "Mouse side 1":
		case "Mouse side 2":
		case "Mouse left":
			num = 1;
			break;
		}
		bool flag = (byte)num != 0;
		ShortcutSpec shortcutSpec = ShortcutSpec.Parse(flag ? (text.Substring(0, text.LastIndexOf(text2)) + "F8") : text);
		if (shortcutSpec == null)
		{
			return null;
		}
		return new SharedActivation
		{
			Trigger = (flag ? text2 : ShortcutInput.KeyName((Keys)shortcutSpec.Key)),
			Ctrl = shortcutSpec.Modifiers.Contains(VirtualKey.Control),
			Alt = shortcutSpec.Modifiers.Contains(VirtualKey.Alt),
			Shift = shortcutSpec.Modifiers.Contains(VirtualKey.Shift)
		};
	}

	public void Apply(Settings s)
	{
		bool flag = !string.IsNullOrWhiteSpace(Trigger);
		s.Trigger = ((!flag) ? "" : ((Native.TriggerCode(Trigger) == 0) ? "F8" : Trigger));
		s.Ctrl = flag && Ctrl;
		s.Alt = flag && Alt;
		s.Shift = flag && Shift;
	}
}
