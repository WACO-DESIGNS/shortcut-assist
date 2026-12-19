using System;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

public class PageHost : TabControl
{
	public PageHost()
	{
		base.Appearance = TabAppearance.FlatButtons;
		base.SizeMode = TabSizeMode.Fixed;
		base.ItemSize = new Size(0, 1);
		base.Multiline = true;
	}

	protected override void WndProc(ref Message message)
	{
		if (message.Msg == 4904 && !base.DesignMode)
		{
			message.Result = (IntPtr)1;
		}
		else
		{
			base.WndProc(ref message);
		}
	}

	private void ClipFrame()
	{
		if (base.IsHandleCreated)
		{
			Region region = base.Region;
			base.Region = new Region(DisplayRectangle);
			region?.Dispose();
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		ClipFrame();
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		ClipFrame();
	}
}
