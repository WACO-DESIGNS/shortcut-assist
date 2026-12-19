using System.Linq;

namespace FusionAssist;

public class ShortcutPreset
{
	public string Name;

	public string Chord;

	public static readonly ShortcutPreset[] All = new ShortcutPreset[9]
	{
		new ShortcutPreset("Undo", "Ctrl+Z"),
		new ShortcutPreset("Redo", "Ctrl+Y"),
		new ShortcutPreset("Redo (alternate)", "Ctrl+Shift+Z"),
		new ShortcutPreset("Undo (alternate)", "Ctrl+Alt+Z"),
		new ShortcutPreset("Copy", "Ctrl+C"),
		new ShortcutPreset("Paste", "Ctrl+V"),
		new ShortcutPreset("Cut", "Ctrl+X"),
		new ShortcutPreset("Save", "Ctrl+S"),
		new ShortcutPreset("Select all", "Ctrl+A")
	};

	public ShortcutPreset(string name, string chord)
	{
		Name = name;
		Chord = chord;
	}

	public override string ToString()
	{
		return Name + "  ·  " + Chord;
	}

	public static ShortcutPreset[] ForApp(string id)
	{
		bool adobe = id == "photoshop" || id == "illustrator";
		return (from p in All.Select(delegate(ShortcutPreset p)
			{
				if (adobe && p.Name == "Redo")
				{
					return new ShortcutPreset("Redo", "Ctrl+Shift+Z");
				}
				return (adobe && p.Name == "Redo (alternate)") ? new ShortcutPreset("Redo (alternate)", "Ctrl+Y") : p;
			}).Concat(from t in StarterTools.For(id)
				select new ShortcutPreset(t.Label, t.Shortcut))
			group p by p.Chord into g
			select g.First()).ToArray();
	}
}
