namespace SylgPortal;

public class ApiResult
{
	public int Code;

	public string Msg;

	public ApiResult(int code, string msg)
	{
		Code = code;
		Msg = msg;
	}
}
