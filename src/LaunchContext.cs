using System;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class LaunchContext : ApplicationContext
{
	private readonly MainForm app;

	private readonly StartupIntro intro;

	internal LaunchContext()
		: this(CreateMainForm())
	{
	}

	internal LaunchContext(MainForm app)
	{
		this.app = app;
		base.MainForm = app;
		intro = new StartupIntro(app.Bounds);
		StartupIntro startupIntro = intro;
		Action value = delegate
		{
			app.Show();
			app.Update();
		};
		startupIntro.FadeStarted += value;
		intro.Finished += delegate
		{
			app.FinishStartup();
			intro.Close();
			app.BeginInvoke(new Action(app.ShowUpdateNotice));
		};
		intro.FormClosed += delegate
		{
			if (app.StartupPending)
			{
				app.Shutdown();
			}
		};
		intro.Show();
	}

	private static MainForm CreateMainForm()
	{
		MainForm mainForm = new MainForm(startupPending: true)
		{
			StartPosition = FormStartPosition.Manual
		};
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		mainForm.Location = new Point(workingArea.Left + Math.Max(0, (workingArea.Width - mainForm.Width) / 2), workingArea.Top + Math.Max(0, (workingArea.Height - mainForm.Height) / 2));
		return mainForm;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			intro.Dispose();
			app.Dispose();
		}
		base.Dispose(disposing);
	}
}
