namespace MonoCloud.Management.Core.Exception;

/// <summary>
/// The MonoCloud Service Unavailable Exception
/// </summary>
public class MonoCloudServiceUnavailableException : MonoCloudCodedException
{
  /// <summary>
  /// Initializes the MonoCloudServiceUnavailableException Class
  /// </summary>
  /// <param name="response">The problem details returned from the server.</param>
  public MonoCloudServiceUnavailableException(ProblemDetails response) : base(response)
  {
  }

  /// <summary>
  /// Initializes the MonoCloudServiceUnavailableException Class
  /// </summary>
  /// <param name="message">The error message returned from the server.</param>
  public MonoCloudServiceUnavailableException(string message) : base(message)
  {
  }
}
