using System.Linq;
using FusionAssist;
using NUnit.Framework;

namespace ShortcutAssist.Tests;

[TestFixture]
public class ShortcutParsingTests
{
	[TestCase("E", 'E')]
	[TestCase("e", 'E')]
	[TestCase("5", '5')]
	public void ParsesSingleKey(string text, char key)
	{
		ShortcutSpec spec = ShortcutSpec.Parse(text);
		Assert.That(spec, Is.Not.Null);
		Assert.That(spec.Key, Is.EqualTo(key));
		Assert.That(spec.Modifiers, Is.Empty);
	}

	[TestCase("Ctrl+Shift+Z")]
	[TestCase("ctrl + shift + z")]
	[TestCase("Control plus Shift plus Z")]
	public void ParsesModifiers(string text)
	{
		ShortcutSpec spec = ShortcutSpec.Parse(text);
		Assert.That(spec.Key, Is.EqualTo('Z'));
		Assert.That(spec.Modifiers, Is.EqualTo(new[] { 17, 16 }));
	}

	[TestCase("Esc", 27)]
	[TestCase("ArrowLeft", 37)]
	[TestCase("F5", 116)]
	[TestCase("`", 192)]
	public void ParsesNamedKeys(string text, int key)
	{
		Assert.That(ShortcutSpec.Parse(text).Key, Is.EqualTo(key));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("Ctrl+Ctrl+A")]
	[TestCase("A+B")]
	[TestCase("Ctrl+")]
	[TestCase("NotAKey")]
	[TestCase("LWin")]
	[TestCase("A,B")]
	public void RejectsInvalidShortcuts(string text)
	{
		Assert.That(ShortcutSpec.Parse(text), Is.Null);
	}

	[Test]
	public void ParsesSequenceOnCommasAndLines()
	{
		var steps = ShortcutSequence.Parse("Ctrl+A, Ctrl+C\nEsc");
		Assert.That(steps.Select(s => s.Key), Is.EqualTo(new[] { 'A', 'C', 27 }));
	}

	[Test]
	public void RejectsSequenceWithAnyBadStepOrOver64Steps()
	{
		Assert.That(ShortcutSequence.Parse("A, Nope"), Is.Null);
		Assert.That(ShortcutSequence.Parse(string.Join(",", Enumerable.Repeat("A", 65))), Is.Null);
		Assert.That(ShortcutSequence.Parse(string.Join(",", Enumerable.Repeat("A", 64))), Has.Count.EqualTo(64));
	}

	[TestCase("A", "A")]
	[TestCase("A,B", "Macro")]
	public void BadgeShowsMacroForSequences(string shortcut, string badge)
	{
		Assert.That(ShortcutSequence.Badge(shortcut), Is.EqualTo(badge));
	}

	[TestCase("&Save\tCtrl+S", "Save", "Ctrl+S")]
	[TestCase("Save &As...\tCtrl+Shift+S", "Save As", "Ctrl+Shift+S")]
	[TestCase("Fish && Chips\tF2", "Fish & Chips", "F2")]
	[TestCase("Zoom In\tCtrl+Page Up", "Zoom In", "Ctrl+PageUp")]
	public void ReadsMenuItems(string menuText, string name, string chord)
	{
		ShortcutPreset preset = ShortcutDiscovery.FromMenu(menuText, null);
		Assert.That(preset.Name, Is.EqualTo(name));
		Assert.That(preset.Chord, Is.EqualTo(chord));
	}

	[TestCase("Open")]
	[TestCase("")]
	[TestCase("Open\tNotAKey")]
	public void SkipsMenuItemsWithoutUsableShortcut(string menuText)
	{
		Assert.That(ShortcutDiscovery.FromMenu(menuText, null), Is.Null);
	}

	[Test]
	public void AdobeProgramsUseCtrlShiftZForRedo()
	{
		Assert.That(ShortcutPreset.ForApp("photoshop").First(p => p.Name == "Redo").Chord, Is.EqualTo("Ctrl+Shift+Z"));
		Assert.That(ShortcutPreset.ForApp("fusion").First(p => p.Name == "Redo").Chord, Is.EqualTo("Ctrl+Y"));
	}

	[TestCase("Ctrl+Page Down", "Ctrl+PageDown")]
	[TestCase("Enter", "Enter")]
	public void UsesStableNamesForKeysWithTwoNames(string shortcut, string chord)
	{
		Assert.That(ShortcutDiscovery.FromMenu("Item", shortcut).Chord, Is.EqualTo(chord));
	}

	[TestCase("Shortcut Assist  /  v1.6", true, true)]
	[TestCase("Shortcut Assist  /  v2.0", false, true)]
	[TestCase("Shortcut Assist  /  v1.1.16", false, true)]
	[TestCase("Fusion Assist  /  v0.3 - Shortcuts", false, true)]
	[TestCase("Fusion Assist  /  v0.1.2", false, false)]
	[TestCase("Fusion Assist  /  v0.1.2", true, true)]
	[TestCase("Fusion Assist  /  v0.1", false, false)]
	[TestCase("Fusion Assist  /  v0.1", true, true)]
	[TestCase("Shortcut Assist startup host", true, false)]
	[TestCase("Notepad", true, false)]
	[TestCase(null, true, false)]
	public void RecognizesWindowTitlesOfEveryRelease(string title, bool includeLegacy, bool expected)
	{
		Assert.That(AppWindowTitles.Matches(title, includeLegacy), Is.EqualTo(expected));
	}
}
