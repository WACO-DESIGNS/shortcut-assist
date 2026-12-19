using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FusionAssist;

internal static class Program
{
	[STAThread]
	private static void Main()
	{
		if (Activation.RestoreExisting(Store.Root, includeLegacy: false))
		{
			return;
		}
		string text;
		using (SHA256 sHA = SHA256.Create())
		{
			text = BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(Store.Root).ToUpperInvariant()))).Replace("-", "");
		}
		bool createdNew;
		using (new Mutex(initiallyOwned: true, "Local\\FusionAssist_" + text, out createdNew))
		{
			if (!createdNew)
			{
				if (!Activation.RestoreExisting(Store.Root, includeLegacy: false))
				{
					Activation.RestoreExisting(Store.Root);
					MessageBox.Show("Save your edits and choose Exit from the running Shortcut Assist tray icon, then open Shortcut Assist again. The X button only hides it.", "Restart Shortcut Assist");
				}
				return;
			}
			Application.EnableVisualStyles();
			Native.SetProcessDPIAware();
			Application.SetCompatibleTextRenderingDefault(defaultValue: false);
			try
			{
				using LaunchContext context = new LaunchContext();
				Application.Run(context);
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Shortcut Assist could not start");
			}
		}
	}
}
