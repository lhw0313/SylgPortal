using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace SylgPortal;

public static class PortalApi
{
	private const string AppIp = "42.177.95.156";

	private const string AppHost = "xyrhy.tbkjkf.com:9919";

	private const string ApiBase = "http://42.177.95.156:9919";

	private const string BrasIp = "218.25.0.157";

	private const string Domain = "@edu.sylgdx";

	private const string AppId = "unicomportal";

	private const string SignSecret = "gesvmkzgoijf883..";

	private const string SM4Key = "gesoft01gesoft01";

	private const string SM4Iv = "1q2w3e4r5t6y7u8i";

	private static string Md5Hex(string s)
	{
		using MD5 mD = MD5.Create();
		byte[] array = mD.ComputeHash(Encoding.UTF8.GetBytes(s));
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append(array[i].ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	private static Dictionary<string, string> BuildHeaders()
	{
		Random random = new Random();
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 11; i++)
		{
			stringBuilder.Append(random.Next(0, 10));
		}
		string text = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds).ToString();
		string value = Md5Hex("unicomportal" + text + "gesvmkzgoijf883.." + stringBuilder.ToString());
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary["appId"] = "unicomportal";
		dictionary["timestamp"] = text;
		dictionary["sign"] = value;
		dictionary["nonce"] = stringBuilder.ToString();
		return dictionary;
	}

	private static string HttpJson(string method, string url, Dictionary<string, string> headers, string body)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.Method = method;
		httpWebRequest.Timeout = 20000;
		httpWebRequest.ContentType = "application/json";
		httpWebRequest.UserAgent = "Mozilla/5.0";
		try
		{
			httpWebRequest.Host = "xyrhy.tbkjkf.com:9919";
		}
		catch
		{
		}
		if (headers != null)
		{
			foreach (KeyValuePair<string, string> header in headers)
			{
				try
				{
					httpWebRequest.Headers[header.Key] = header.Value;
				}
				catch
				{
				}
			}
		}
		if (method == "POST")
		{
			byte[] bytes = Encoding.UTF8.GetBytes((body == null) ? "{}" : body);
			httpWebRequest.ContentLength = bytes.Length;
			using Stream stream = httpWebRequest.GetRequestStream();
			stream.Write(bytes, 0, bytes.Length);
		}
		using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
		using Stream stream2 = httpWebResponse.GetResponseStream();
		using StreamReader streamReader = new StreamReader(stream2, Encoding.UTF8);
		return streamReader.ReadToEnd();
	}

	private static ApiResult ParseCodeMsg(string json)
	{
		int code = -1;
		string msg = "";
		try
		{
			Match match = Regex.Match(json, "\"code\"\\s*:\\s*(-?\\d+)");
			if (match.Success)
			{
				code = int.Parse(match.Groups[1].Value);
			}
			Match match2 = Regex.Match(json, "\"msg\"\\s*:\\s*\"([^\"]*)\"");
			if (match2.Success)
			{
				msg = match2.Groups[1].Value;
			}
		}
		catch
		{
		}
		return new ApiResult(code, msg);
	}

	public static ApiResult AccountAuth(string user, string pass)
	{
		Dictionary<string, string> headers = BuildHeaders();
		string url = "http://42.177.95.156:9919/adsl-api/adsl/accountAuth?userName=" + Uri.EscapeDataString(user + "@edu.sylgdx") + "&password=" + Uri.EscapeDataString(pass);
		return ParseCodeMsg(HttpJson("POST", url, headers, "{}"));
	}

	public static ApiResult PortalAuth(string user, string pass, string userIp)
	{
		string stringToEscape = SylgSM4.EncryptCBC("gesoft01gesoft01", "1q2w3e4r5t6y7u8i", user);
		string stringToEscape2 = SylgSM4.EncryptCBC("gesoft01gesoft01", "1q2w3e4r5t6y7u8i", pass);
		string url = "http://42.177.95.156:9919/api/portal/auth?userName=" + Uri.EscapeDataString(stringToEscape) + "&password=" + Uri.EscapeDataString(stringToEscape2) + "&userIp=" + userIp + "&brasIp=218.25.0.157";
		return ParseCodeMsg(HttpJson("POST", url, null, "{}"));
	}

	public static ApiResult Offline(string userIp)
	{
		string url = "http://42.177.95.156:9919/api/portal/offline?userIp=" + userIp + "&brasIp=218.25.0.157";
		return ParseCodeMsg(HttpJson("GET", url, null, null));
	}

	public static List<SessionInfo> GetSessions(string user)
	{
		Dictionary<string, string> headers = BuildHeaders();
		string url = "http://42.177.95.156:9919/adsl-api/session/school?login=" + Uri.EscapeDataString(user + "@edu.sylgdx");
		string input = HttpJson("GET", url, headers, null);
		List<SessionInfo> list = new List<SessionInfo>();
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			Dictionary<string, object> dictionary = (Dictionary<string, object>)javaScriptSerializer.DeserializeObject(input);
			if (dictionary != null && dictionary.ContainsKey("data") && dictionary["data"] != null)
			{
				object[] array = (object[])dictionary["data"];
				object[] array2 = array;
				foreach (object obj in array2)
				{
					Dictionary<string, object> dictionary2 = (Dictionary<string, object>)obj;
					SessionInfo sessionInfo = new SessionInfo();
					if (dictionary2.ContainsKey("ipAddress") && dictionary2["ipAddress"] != null)
					{
						sessionInfo.IpAddress = dictionary2["ipAddress"].ToString();
					}
					if (dictionary2.ContainsKey("login") && dictionary2["login"] != null)
					{
						sessionInfo.Login = dictionary2["login"].ToString();
					}
					if (dictionary2.ContainsKey("startT") && dictionary2["startT"] != null)
					{
						long.TryParse(dictionary2["startT"].ToString(), out var result);
						sessionInfo.StartT = result;
					}
					if (dictionary2.ContainsKey("sessionId") && dictionary2["sessionId"] != null)
					{
						sessionInfo.SessionId = dictionary2["sessionId"].ToString();
					}
					list.Add(sessionInfo);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public static string GetLocalCampusIp()
	{
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			if (networkInterface.OperationalStatus != OperationalStatus.Up)
			{
				continue;
			}
			IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
			foreach (UnicastIPAddressInformation unicastAddress in iPProperties.UnicastAddresses)
			{
				if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork && unicastAddress.Address.ToString().StartsWith("172.20."))
				{
					return unicastAddress.Address.ToString();
				}
			}
		}
		return null;
	}
}
