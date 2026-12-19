using System.Linq;
using FusionAssist;
using NUnit.Framework;

namespace ShortcutAssist.Tests;

[TestFixture]
public class ShortcutFileTests
{
	static string[] Rows(System.Collections.Generic.IEnumerable<ShortcutPreset> presets) =>
		presets.Select(p => p.Name + " = " + p.Chord).ToArray();

	[Test]
	public void ReadsFusionHotkeys()
	{
		const string json = "{&quot;hotkeys&quot;:[" +
			"{&quot;hotkey_sequence&quot;:&quot;Shift+F&quot;,&quot;commands&quot;:[{&quot;command_id&quot;:&quot;FusionFilletEdgesCommand&quot;}]}," +
			"{&quot;hotkey_sequence&quot;:&quot;Ctrl+]&quot;,&quot;commands&quot;:[{&quot;command_id&quot;:&quot;SketchOffsetCmd&quot;}]}]}";
		string xml = "<OptionGroups><HotKeyGroup><HotKeyJSONString Value=\"" + json + "\"/></HotKeyGroup></OptionGroups>";
		Assert.That(Rows(ShortcutFiles.ParseFusion(xml)), Is.EqualTo(new[] { "Fillet = Shift+F", "Sketch Offset = Ctrl+OemCloseBrackets" }));
	}

	[Test]
	public void IgnoresFusionFileWithoutHotkeys()
	{
		Assert.That(ShortcutFiles.ParseFusion("<OptionGroups/>"), Is.Empty);
		Assert.That(ShortcutFiles.ParseFusion("<HotKeyGroup><HotKeyJSONString Value=\"not json\"/></HotKeyGroup>"), Is.Empty);
	}

	[Test]
	public void ReadsPhotoshopShortcutXml()
	{
		const string xml = "<photoshop-keyboard-shortcuts>" +
			"<command name=\"Brush Tool\"><shortcut>B</shortcut></command>" +
			"<command name=\"Merge Visible\"><shortcut>Ctrl+Shift+E</shortcut></command>" +
			"</photoshop-keyboard-shortcuts>";
		Assert.That(Rows(ShortcutFiles.ParseShortcutFile(".xml", xml)), Is.EqualTo(new[] { "Brush Tool = B", "Merge Visible = Ctrl+Shift+E" }));
	}

	[Test]
	public void IgnoresUnrelatedXml()
	{
		Assert.That(ShortcutFiles.ParseShortcutFile(".xml", "<settings><command name=\"A\"><shortcut>B</shortcut></command></settings>"), Is.Empty);
	}

	[Test]
	public void ReadsIllustratorKysFile()
	{
		const string kys = "/Tools {\n" +
			"\t/Adobe\\ Pen\\ Tool {\n\t\t/Context 0\n\t\t/Modifiers 0\n\t\t/Represent 112\n\t\t/Key 112\n\t}\n" +
			"\t/Adobe\\ Rotate\\ Tool {\n\t\t/Context 0\n\t\t/Modifiers 96\n\t\t/Represent 114\n\t\t/Key 114\n\t}\n" +
			"}\n";
		Assert.That(Rows(ShortcutFiles.ParseShortcutFile(".kys", kys)), Is.EqualTo(new[] { "Pen = P", "Rotate = Ctrl+Shift+R" }));
	}

	[Test]
	public void ReadsJsonShortcutLists()
	{
		const string json = "{\"keybindings\":[{\"command\":\"view_zoomIn\",\"key\":\"Ctrl+=\"},{\"name\":\"Export\",\"shortcut\":\"Ctrl+E\"},{\"name\":\"Broken\",\"shortcut\":\"Hyper+Q\"}]}";
		Assert.That(Rows(ShortcutFiles.ParseShortcutFile(".json", json)), Is.EqualTo(new[] { "View zoom In = Ctrl+Oemplus", "Export = Ctrl+E" }));
	}
}
