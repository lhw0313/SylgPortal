using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SylgPortal;

public static class ConfigStore
{
	public static string User;

	public static string Pass;

	public static bool AutoStart;

	public static bool AutoAuth;

	public static bool MigratedFromLegacy;

	private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunValueName = "SylgAutoAuth";

	public static string EnvFilePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".env");

	private static string LegacyFilePath
	{
		get
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SylgAutoAuth");
			return Path.Combine(path, "config.bin");
		}
	}

	public static void Load()
	{
		User = null;
		Pass = null;
		AutoStart = false;
		AutoAuth = false;
		MigratedFromLegacy = false;
		bool flag = false;
		try
		{
			if (File.Exists(EnvFilePath))
			{
				LoadFromEnv(EnvFilePath);
				flag = true;
			}
			else if (File.Exists(LegacyFilePath))
			{
				LoadFromLegacy();
				flag = true;
				try
				{
					Save(User ?? "", Pass ?? "", AutoStart, AutoAuth);
					MigratedFromLegacy = true;
				}
				catch
				{
				}
			}
		}
		catch
		{
			User = null;
			Pass = null;
			AutoStart = false;
			AutoAuth = false;
		}
		if (flag)
		{
			ApplyAutoStart(AutoStart);
		}
	}

	private static void LoadFromLegacy()
	{
		byte[] encryptedData = File.ReadAllBytes(LegacyFilePath);
		byte[] bytes = ProtectedData.Unprotect(encryptedData, null, DataProtectionScope.CurrentUser);
		string @string = Encoding.UTF8.GetString(bytes);
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		Dictionary<string, object> dictionary = (Dictionary<string, object>)javaScriptSerializer.DeserializeObject(@string);
		User = ((dictionary != null && dictionary.ContainsKey("user")) ? Convert.ToString(dictionary["user"]) : null);
		Pass = ((dictionary != null && dictionary.ContainsKey("pass")) ? Convert.ToString(dictionary["pass"]) : null);
		AutoStart = GetBool(dictionary, "autoStart");
		AutoAuth = GetBool(dictionary, "autoAuth");
	}

	private static bool GetBool(Dictionary<string, object> dictionary, string key)
	{
		if (dictionary == null || !dictionary.ContainsKey(key) || dictionary[key] == null)
		{
			return false;
		}
		object value = dictionary[key];
		if (value is bool)
		{
			return (bool)value;
		}
		bool result;
		if (bool.TryParse(Convert.ToString(value), out result))
		{
			return result;
		}
		return false;
	}

	private static void LoadFromEnv(string path)
	{
		string[] lines = File.ReadAllLines(path, Encoding.UTF8);
		foreach (string rawLine in lines)
		{
			string line = rawLine.Trim();
			if (line.Length == 0 || line.StartsWith("#"))
			{
				continue;
			}
			if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
			{
				line = line.Substring(7).Trim();
			}
			int num = line.IndexOf('=');
			if (num <= 0)
			{
				continue;
			}
			string key = line.Substring(0, num).Trim().ToUpperInvariant();
			string value = ParseValue(line.Substring(num + 1).Trim());
			switch (key)
			{
			case "SYLG_USER":
			case "USER":
			case "USERNAME":
				User = value;
				break;
			case "SYLG_PASS":
			case "PASS":
			case "PASSWORD":
				Pass = value;
				break;
			case "SYLG_AUTO_START":
			case "AUTO_START":
				AutoStart = ParseBool(value);
				break;
			case "SYLG_AUTO_AUTH":
			case "AUTO_AUTH":
				AutoAuth = ParseBool(value);
				break;
			}
		}
	}

	private static string ParseValue(string value)
	{
		if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 1; i < value.Length - 1; i++)
			{
				char c = value[i];
				if (c == '\\' && i + 1 < value.Length - 1)
				{
					i++;
					switch (value[i])
					{
					case 'n':
						stringBuilder.Append('\n');
						break;
					case 'r':
						stringBuilder.Append('\r');
						break;
					case 't':
						stringBuilder.Append('\t');
						break;
					case '\\':
						stringBuilder.Append('\\');
						break;
					case '"':
						stringBuilder.Append('"');
						break;
					default:
						stringBuilder.Append(value[i]);
						break;
					}
				}
				else
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}
		if (value.Length >= 2 && value[0] == '\'' && value[value.Length - 1] == '\'')
		{
			return value.Substring(1, value.Length - 2);
		}
		return value;
	}

	private static string EscapeValue(string value)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append('"');
		foreach (char c in value ?? "")
		{
			switch (c)
			{
			case '\\':
				stringBuilder.Append("\\\\");
				break;
			case '"':
				stringBuilder.Append("\\\"");
				break;
			case '\n':
				stringBuilder.Append("\\n");
				break;
			case '\r':
				stringBuilder.Append("\\r");
				break;
			case '\t':
				stringBuilder.Append("\\t");
				break;
			default:
				stringBuilder.Append(c);
				break;
			}
		}
		stringBuilder.Append('"');
		return stringBuilder.ToString();
	}

	private static bool ParseBool(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		string text = value.Trim().ToLowerInvariant();
		return text == "true" || text == "1" || text == "yes" || text == "on";
	}

	public static void Save(string user, string pass, bool autoStart, bool autoAuth)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# SylgPortal configuration (auto-generated)");
		stringBuilder.AppendLine("SYLG_USER=" + EscapeValue(user));
		stringBuilder.AppendLine("SYLG_PASS=" + EscapeValue(pass));
		stringBuilder.AppendLine("SYLG_AUTO_START=" + (autoStart ? "true" : "false"));
		stringBuilder.AppendLine("SYLG_AUTO_AUTH=" + (autoAuth ? "true" : "false"));
		string directoryName = Path.GetDirectoryName(EnvFilePath);
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text = EnvFilePath + ".tmp";
		File.WriteAllText(text, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		File.Copy(text, EnvFilePath, overwrite: true);
		try
		{
			File.Delete(text);
		}
		catch
		{
		}
		User = user;
		Pass = pass;
		AutoStart = autoStart;
		AutoAuth = autoAuth;
		ApplyAutoStart(autoStart);
	}

	public static string AutoStartCommand()
	{
		string location = System.Reflection.Assembly.GetExecutingAssembly().Location;
		return "\"" + location + "\" --autostart";
	}

	public static void ApplyAutoStart(bool enable)
	{
		try
		{
			using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
			{
				if (key == null)
				{
					return;
				}
				if (enable)
				{
					key.SetValue(RunValueName, AutoStartCommand(), RegistryValueKind.String);
				}
				else
				{
					key.DeleteValue(RunValueName, false);
				}
			}
		}
		catch
		{
		}
	}
}
