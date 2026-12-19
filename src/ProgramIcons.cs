using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;

namespace FusionAssist;

internal sealed class ProgramIcons : IDisposable
{
	private readonly Dictionary<string, Bitmap> images = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> observedPaths = new Dictionary<string, string>();

	internal Bitmap Get(AppProfile profile)
	{
		Bitmap bitmap = Load(profile.ExecutablePath);
		if (bitmap != null)
		{
			return bitmap;
		}
		AppDefinition appDefinition = SupportedApps.ById(profile.Id);
		if (appDefinition == null)
		{
			return null;
		}
		if (observedPaths.TryGetValue(appDefinition.Id, out var value))
		{
			bitmap = Load(value);
			if (bitmap != null)
			{
				return bitmap;
			}
		}
		return Load(RegisteredPath(appDefinition.Process + ".exe")) ?? Load(CommonPath(appDefinition));
	}

	internal Bitmap Observe(string id, uint processId)
	{
		if (processId == 0 || SupportedApps.ById(id) == null)
		{
			return null;
		}
		try
		{
			using Process process = Process.GetProcessById((int)processId);
			string fileName = process.MainModule.FileName;
			if (SupportedApps.ByProcess(Path.GetFileName(fileName)) != SupportedApps.ById(id))
			{
				return null;
			}
			Bitmap bitmap = Load(fileName);
			if (bitmap != null)
			{
				observedPaths[id] = fileName;
			}
			return bitmap;
		}
		catch (ArgumentException)
		{
			return null;
		}
		catch (InvalidOperationException)
		{
			return null;
		}
		catch (Win32Exception)
		{
			return null;
		}
	}

	private Bitmap Load(string path)
	{
		if (!Native.IsLocalDrivePath(path) || !File.Exists(path))
		{
			return null;
		}
		if (images.TryGetValue(path, out var value))
		{
			return value;
		}
		try
		{
			using Icon icon = Icon.ExtractAssociatedIcon(path);
			if (icon == null)
			{
				return null;
			}
			value = icon.ToBitmap();
			images.Add(path, value);
			return value;
		}
		catch (ArgumentException)
		{
			return null;
		}
		catch (ExternalException)
		{
			return null;
		}
	}

	private static string RegisteredPath(string fileName)
	{
		string name = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\App Paths\\" + fileName;
		RegistryKey[] array = new RegistryKey[2]
		{
			Registry.CurrentUser,
			Registry.LocalMachine
		};
		foreach (RegistryKey registryKey in array)
		{
			try
			{
				using RegistryKey registryKey2 = registryKey.OpenSubKey(name);
				string text = ((registryKey2 == null) ? null : (registryKey2.GetValue("") as string));
				if (text != null)
				{
					string text2 = text.Trim('"');
					if (Native.IsLocalDrivePath(text2) && File.Exists(text2))
					{
						return text2;
					}
				}
			}
			catch (UnauthorizedAccessException)
			{
			}
			catch (SecurityException)
			{
			}
		}
		return null;
	}

	private static string CommonPath(AppDefinition app)
	{
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
		if (app.Id == "solidworks")
		{
			return Path.Combine(folderPath, "SOLIDWORKS Corp", "SOLIDWORKS", "SLDWORKS.exe");
		}
		if (app.Id != "fusion")
		{
			return null;
		}
		string folderPath2 = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local");
		foreach (string item in new string[3] { folderPath2, text, folderPath }.Distinct(StringComparer.OrdinalIgnoreCase))
		{
			string path = Path.Combine(item, "Autodesk", "webdeploy", "production");
			if (!Native.IsLocalDrivePath(path) || !Directory.Exists(path))
			{
				continue;
			}
			try
			{
				FileInfo fileInfo = (from folder in Directory.EnumerateDirectories(path)
					select new FileInfo(Path.Combine(folder, "Fusion360.exe")) into file
					where file.Exists
					orderby file.LastWriteTimeUtc descending
					select file).FirstOrDefault();
				if (fileInfo != null)
				{
					return fileInfo.FullName;
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
		return null;
	}

	public void Dispose()
	{
		foreach (Bitmap value in images.Values)
		{
			value.Dispose();
		}
		images.Clear();
	}
}
