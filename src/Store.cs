using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace FusionAssist;

internal static class Store
{
	public static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;

	public static readonly JavaScriptSerializer Json = new JavaScriptSerializer
	{
		MaxJsonLength = 8000000
	};

	public static string Data => Path.Combine(Root, "data");

	public static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;

	public static void Write(string name, object value)
	{
		Directory.CreateDirectory(Data);
		string text = Path.Combine(Data, name);
		string text2 = text + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			File.WriteAllText(text2, Json.Serialize(value));
			if (!Native.MoveFileEx(text2, text, 9))
			{
				throw new Win32Exception(Marshal.GetLastWin32Error());
			}
		}
		finally
		{
			try
			{
				File.Delete(text2);
			}
			catch
			{
			}
		}
	}

	public static T Read<T>(string name)
	{
		return Json.Deserialize<T>(File.ReadAllText(Path.Combine(Data, name)));
	}

	/// <summary>
	/// Keeps a copy of a settings file that could not be read, so the user's data is not lost
	/// when the app falls back to defaults and later saves over it.
	/// </summary>
	public static void BackUpUnreadable(string name)
	{
		string path = Path.Combine(Data, name);
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			File.Copy(path, path + ".unreadable-" + Guid.NewGuid().ToString("N") + ".bak");
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}

	public static void Delete(string name)
	{
		try
		{
			File.Delete(Path.Combine(Data, name));
		}
		catch
		{
		}
	}
}
