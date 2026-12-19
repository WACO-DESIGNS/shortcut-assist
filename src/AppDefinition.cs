namespace FusionAssist;

public class AppDefinition
{
	public string Id;

	public string Name;

	public string Process;

	public string Badge;

	public AppDefinition(string id, string name, string process, string badge)
	{
		Id = id;
		Name = name;
		Process = process;
		Badge = badge;
	}
}
