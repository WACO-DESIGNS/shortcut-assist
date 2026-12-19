namespace FusionAssist;

public class DetectionNotice
{
	private string pending;

	private string last;

	private double since;

	private double lastTime;

	public void Focus(string id, double now)
	{
		pending = id;
		since = now;
	}

	public string Poll(string active, bool enabled, double now)
	{
		if (!enabled || active != pending)
		{
			pending = null;
			return null;
		}
		if (pending == null || now - since < 0.25)
		{
			return null;
		}
		string text = pending;
		pending = null;
		if (text == last && now - lastTime < 3.0)
		{
			return null;
		}
		last = text;
		lastTime = now;
		return text;
	}
}
