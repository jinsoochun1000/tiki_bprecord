namespace BpRecord.Core.Common;

/// <summary>사용자에게 그대로 보여줄 한국어 한 줄 메시지를 가진 예외. 측정값을 메시지에 넣지 않는다.</summary>
public class UserFacingException(string message, Exception? inner = null) : Exception(message, inner);
