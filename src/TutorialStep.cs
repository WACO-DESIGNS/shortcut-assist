using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class TutorialStep
{
	internal readonly string Title;

	internal readonly string Description;

	internal readonly Rectangle Target;

	internal bool ShowsMiniHud;

	internal TutorialStep(string title, string description, params Control[] controls)
	{
		Title = title;
		Description = description;
		Target = controls.Select((Control control) => control.RectangleToScreen(control.ClientRectangle)).Aggregate(Rectangle.Union);
	}
}
