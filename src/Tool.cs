using System;

namespace FusionAssist;

public class Tool
{
	public string Id { get; set; }

	public string Label { get; set; }

	public string Command { get; set; }

	public int Priority { get; set; }

	public bool Enabled { get; set; }

	public string Shortcut { get; set; }

	public Tool()
	{
		Id = Guid.NewGuid().ToString("N");
		Enabled = true;
	}
}
