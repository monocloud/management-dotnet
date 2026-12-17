namespace MonoCloud.Management.Core.Exception;

/// <summary>
/// The MonoCloud Unauthorized Exception
/// </summary>
public class MonoCloudUnauthorizedException : MonoCloudCodedException
{
  /// <summary>
  /// Initializes the MonoCloudUnauthorizedException Class
  /// </summary>
  /// <param name="response">The problem details returned from the server.</param>
  public MonoCloudUnauthorizedException(ProblemDetails response) : base(response)
  {
  }

  /// <summary>
  /// Initializes the MonoCloudUnauthorizedException Class
  /// </summary>
  /// <param name="message">The error message returned from the server.</param>
  public MonoCloudUnauthorizedException(string message) : base(message)
  {
  }
}
