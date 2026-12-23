namespace MonoCloud.Management.Core.Exception;

/// <summary>
/// The MonoCloud Resource Exhausted Exception
/// </summary>
public class MonoCloudResourceExhaustedException : MonoCloudCodedException
{
  /// <summary>
  /// Initializes the MonoCloudResourceExhaustedException Class
  /// </summary>
  /// <param name="response">The problem details returned from the server.</param>
  public MonoCloudResourceExhaustedException(ProblemDetails response) : base(response)
  {
  }

  /// <summary>
  /// Initializes the MonoCloudResourceExhaustedException Class
  /// </summary>
  /// <param name="message">The error message returned from the server.</param>
  public MonoCloudResourceExhaustedException(string message) : base(message)
  {
  }

  /// <summary>
  /// The time to wait before retrying. Null when the server did not send a <c>Retry-After</c> header in seconds.
  /// </summary>
  public TimeSpan? RetryAfter { get; internal set; }

  /// <summary>
  /// The number of requests the exceeded limit allows. Null when the server did not send it.
  /// </summary>
  public long? Limit { get; internal set; }

  /// <summary>
  /// The number of requests left in the exceeded limit. Null when the server did not send it.
  /// </summary>
  public long? Remaining { get; internal set; }

  /// <summary>
  /// The time at which the exceeded limit next frees up, in UTC. Null when the server did not send it.
  /// </summary>
  public DateTime? Reset { get; internal set; }
}
