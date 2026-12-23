namespace MonoCloud.Management.UnitTests;

public class SDKTests
{
  private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
  private Dictionary<string, object> _requestMessage = new();
  private readonly MonoCloudManagementClient _managementClient;

  public SDKTests()
  {
    _httpMessageHandlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
    var httpClient = _httpMessageHandlerMock.CreateClient();
    httpClient.BaseAddress = new Uri("https://mock.com");
    _managementClient = new MonoCloudManagementClient(httpClient);
  }

  [Fact]
  public async Task Create_should_only_send_set_fields()
  {
    SetMockResponse(new CreateUserRequest());

    await _managementClient.Users.CreateUserAsync(new CreateUserRequest()
    {
      Name = "user"
    });

    Assert.NotEmpty(_requestMessage);
    Assert.Equal("user", _requestMessage["name"]);
    Assert.Single(_requestMessage);
  }

  [Fact]
  public async Task Create_should_send_correct_enum()
  {
    SetMockResponse(new ExternalAuthenticatorDisconnectRequest());

    await _managementClient.Users.ExternalAuthenticatorDisconnectAsync("user", new ExternalAuthenticatorDisconnectRequest
    {
      Provider = "apple",
      ProviderUserId = "user"
    });

    Assert.NotEmpty(_requestMessage);
    Assert.Equal("apple", _requestMessage["provider"]);
    Assert.Equal("user", _requestMessage["provider_user_id"]);
    Assert.Equal(2, _requestMessage.Count);
  }

  [Fact]
  public async Task Create_should_send_correct_list()
  {
    SetMockResponse(new Application());

    await _managementClient.Clients.CreateApplicationAsync(new CreateApplicationRequest()
    {
      AllowedIdentityScopes = ["openid"]
    });

    Assert.NotEmpty(_requestMessage);
    Assert.Equivalent(new JArray("openid"), _requestMessage["allowed_identity_scopes"]);
    Assert.Single(_requestMessage);
  }

  [Fact]
  public async Task Patch_should_send_null_fields_when_set()
  {
    SetMockResponse(new UserPrivateData());

    await _managementClient.Users.PatchPrivateDataAsync("1234", new UpdatePrivateDataRequest
    {
      PrivateData = new Dictionary<string, object>
      {
        { "Test", null! }
      }
    });

    Assert.NotEmpty(_requestMessage);
    var data = JsonConvert.DeserializeObject<Dictionary<string, object>>((_requestMessage["private_data"] as JObject)!.ToString())!;
    Assert.Null(data["Test"]);
    Assert.Single(data);
  }

  [Fact]
  public async Task Patch_should_only_send_set_fields()
  {
    SetMockResponse(new Application());

    await _managementClient.Clients.PatchApplicationAsync("1234", new PatchApplicationRequest()
    {
      ClientName = "client"
    });

    Assert.NotEmpty(_requestMessage);
    Assert.Equal("client", _requestMessage["client_name"]);
    Assert.Single(_requestMessage);
  }

  [Fact]
  public async Task Get_should_receive_correct_datetime()
  {
    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    SetMockResponse(new
    {
      creation_time = now
    });

    var result = await _managementClient.Users.FindUserByIdAsync("user");

    Assert.NotNull(result);
    Assert.Equivalent(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(now), result.Data.CreationTime);
  }

  [Fact]
  public async Task Get_should_receive_correct_nullable_datetime()
  {
    SetMockResponse(new
    {
      password_updated_at = (long?)null
    });

    var result = await _managementClient.Users.FindUserByIdAsync("user");

    Assert.Null(result.Data.PasswordUpdatedAt);
  }

  [Fact]
  public async Task Get_with_paging_should_receive_correct_result()
  {
    SetMockResponse(new List<User>
    {
      new(),
      new()
    }, headers: new Dictionary<string, string>
    {
      { "x-Pagination", """{"total_count":20,"page_size":2,"current_page":3,"has_next":true,"has_previous":true}""" }
    });

    var result = await _managementClient.Users.GetAllUsersAsync();

    Assert.Equal(2, result.Data.Count);
    Assert.Equal(20, result.PageData.TotalCount);
    Assert.Equal(2, result.PageData.PageSize);
    Assert.Equal(3, result.PageData.CurrentPage);
    Assert.True(result.PageData.HasNext);
    Assert.True(result.PageData.HasPrevious);
  }

  [Fact]
  public async Task Get_with_paging_should_handle_no_pagination_header()
  {
    SetMockResponse(new List<User>
    {
      new(),
      new()
    });

    var result = await _managementClient.Users.GetAllUsersAsync();

    Assert.Equal(2, result.Data.Count);
    Assert.Equal(0, result.PageData.TotalCount);
    Assert.Equal(0, result.PageData.PageSize);
    Assert.Equal(0, result.PageData.CurrentPage);
    Assert.False(result.PageData.HasNext);
    Assert.False(result.PageData.HasPrevious);
  }

  [Fact]
  public async Task Identity_error_should_handle_correctly()
  {
    const string response = """
    {
        "type": "https://httpstatuses.io/422#identity-validation-error",
        "title": "Unprocessable Entity",
        "status": 422,
        "errors": [
            {
                "code": "PasswordTooShort",
                "description": "Passwords must be at least 8 characters."
            },
            {
                "code": "PasswordRequiresNonAlphanumeric",
                "description": "Passwords must have at least one non alphanumeric character."
            },
            {
                "code": "PasswordRequiresUpper",
                "description": "Passwords must have at least one uppercase ('A'-'Z')."
            }
        ],
        "traceId": "00-cd3f24e893675e2dae242875e99e7c85-296286fe1c04c085-01"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.UnprocessableEntity, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    try
    {
      await _managementClient.Users.CreateUserAsync(new CreateUserRequest());
      throw new Exception("Invalid");
    }
    catch (Exception e)
    {
      Assert.True(e is MonoCloudIdentityValidationException);
      var mcError = (e as MonoCloudIdentityValidationException)!;
      Assert.StartsWith("Unprocessable Entity", mcError.Message);
      Assert.NotNull(mcError.Response);
      Assert.Equal(3, mcError.Errors.Count());
      Assert.Equal("PasswordTooShort", mcError.Errors.First().Code);
      Assert.Equal("Passwords must be at least 8 characters.", mcError.Errors.First().Description);
      Assert.Equal("PasswordRequiresNonAlphanumeric", mcError.Errors.Skip(1).First().Code);
      Assert.Equal("Passwords must have at least one non alphanumeric character.", mcError.Errors.Skip(1).First().Description);
      Assert.Equal("PasswordRequiresUpper", mcError.Errors.Last().Code);
      Assert.Equal("Passwords must have at least one uppercase ('A'-'Z').", mcError.Errors.Last().Description);
    }
  }

  [Fact]
  public async Task Key_validation_error_should_handle_correctly()
  {
    const string response = """
    {
        "type": "https://httpstatuses.io/422#validation-error",
        "title": "Unprocessable Entity",
        "status": 422,
        "errors": {
          "name": ["Invalid Name"],
          "password": ["Invalid Password"]
        },
        "traceId": "00-cd3f24e893675e2dae242875e99e7c85-296286fe1c04c085-01"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.UnprocessableEntity, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    try
    {
      await _managementClient.Users.CreateUserAsync(new CreateUserRequest());
      throw new Exception("Invalid");
    }
    catch (Exception e)
    {
      Assert.True(e is MonoCloudKeyValidationException);
      var mcError = (e as MonoCloudKeyValidationException)!;
      Assert.NotNull(mcError.Response);
      Assert.StartsWith("Unprocessable Entity", mcError.Message);
      Assert.Equal(2, mcError.Errors.Count);
      Assert.Equal("name", mcError.Errors.First().Key);
      Assert.Equal("Invalid Name", mcError.Errors.First().Value.Single());
      Assert.Equal("password", mcError.Errors.Last().Key);
      Assert.Equal("Invalid Password", mcError.Errors.Last().Value.Single());
    }
  }

  [Fact]
  public async Task Internal_server_error_should_handle_correctly()
  {
    const string response = """
    {
      "type": "https://httpstatuses.io/500",
      "title": "Internal Server Error",
      "status": 500,
      "detail": "Internal Server Error Detail",
      "traceId": "00-b2ceddefca0cf958ed678f144872e3c7-d0b2da5c8fe32598-01"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.InternalServerError, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    try
    {
      await _managementClient.Users.CreateUserAsync(new CreateUserRequest());
      throw new Exception("Invalid");
    }
    catch (Exception e)
    {
      Assert.True(e is MonoCloudServerException);
      var mcError = (e as MonoCloudServerException)!;
      Assert.NotNull(mcError.Response);
      Assert.Equal("Internal Server Error", mcError.Message);
      Assert.Equal("Internal Server Error Detail", mcError.Response.Detail);
      Assert.Equal("Internal Server Error", mcError.Response.Title);
      Assert.Equal("https://httpstatuses.io/500", mcError.Response.Type);
      Assert.Equal(500, mcError.Response.Status);
      var traceIdJsonElement = (JsonElement)mcError.Response.ExtensionData["traceId"];
      Assert.Equal("00-b2ceddefca0cf958ed678f144872e3c7-d0b2da5c8fe32598-01", traceIdJsonElement.GetString());
    }
  }

  [Fact]
  public async Task UnauthorizedErrorKeepsItsErrorCode()
  {
    const string response = """
    {
      "type": "https://httpstatuses.io/401",
      "title": "Unauthorized",
      "status": 401,
      "detail": "Unauthorized Detail",
      "error_code": "credentials_required"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.Unauthorized, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    var error = await Assert.ThrowsAsync<MonoCloudUnauthorizedException>(() => _managementClient.Users.CreateUserAsync(new CreateUserRequest()));

    Assert.Equal("Unauthorized", error.Message);
    Assert.Equal("credentials_required", error.ErrorCode);
    Assert.Equal(401, error.Response?.Status);
    Assert.Equal("Unauthorized Detail", error.Response?.Detail);
  }

  [Fact]
  public async Task ResourceExhaustedErrorKeepsItsErrorCodeAndRateLimit()
  {
    const string response = """
    {
      "type": "https://httpstatuses.io/429",
      "title": "Too Many Requests",
      "status": 429,
      "detail": "Too many requests.",
      "error_code": "rate_limited"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.TooManyRequests, new StringContent(response, Encoding.UTF8, "application/problem+json"), message =>
    {
      message.Headers.Add("Retry-After", "12");
      message.Headers.Add("X-RateLimit-Limit", "30");
      message.Headers.Add("X-RateLimit-Remaining", "0");
      message.Headers.Add("X-RateLimit-Reset", "1766486400");
    });

    var error = await Assert.ThrowsAsync<MonoCloudResourceExhaustedException>(() => _managementClient.Users.CreateUserAsync(new CreateUserRequest()));

    Assert.Equal("Too Many Requests", error.Message);
    Assert.Equal("rate_limited", error.ErrorCode);
    Assert.Equal(429, error.Response?.Status);
    Assert.Equal("Too many requests.", error.Response?.Detail);
    Assert.Equal(TimeSpan.FromSeconds(12), error.RetryAfter);
    Assert.Equal(30, error.Limit);
    Assert.Equal(0, error.Remaining);
    Assert.Equal(new DateTime(2025, 12, 23, 10, 40, 0, DateTimeKind.Utc), error.Reset);
  }

  [Fact]
  public async Task ResourceExhaustedErrorWithoutProblemDetailsReadsTheHeadersItWasSent()
  {
    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.TooManyRequests, new StringContent("Too many requests."), message => message.Headers.Add("Retry-After", "12"));

    var error = await Assert.ThrowsAsync<MonoCloudResourceExhaustedException>(() => _managementClient.Users.CreateUserAsync(new CreateUserRequest()));

    Assert.Equal("Too many requests.", error.Message);
    Assert.Null(error.ErrorCode);
    Assert.Equal(TimeSpan.FromSeconds(12), error.RetryAfter);
    Assert.Null(error.Limit);
    Assert.Null(error.Remaining);
    Assert.Null(error.Reset);
  }

  [Fact]
  public async Task ServiceUnavailableErrorKeepsItsErrorCode()
  {
    const string response = """
    {
      "type": "https://httpstatuses.io/503",
      "title": "Service Unavailable",
      "status": 503,
      "detail": "Service Unavailable Detail",
      "error_code": "sign_in_unavailable"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.ServiceUnavailable, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    var error = await Assert.ThrowsAsync<MonoCloudServiceUnavailableException>(() => _managementClient.Users.CreateUserAsync(new CreateUserRequest()));

    Assert.Equal("Service Unavailable", error.Message);
    Assert.Equal("sign_in_unavailable", error.ErrorCode);
    Assert.Equal(503, error.Response?.Status);
    Assert.Equal("Service Unavailable Detail", error.Response?.Detail);
  }

  [Fact]
  public async Task ServiceUnavailableWithoutProblemDetailsKeepsItsMessage()
  {
    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.ServiceUnavailable, new StringContent("Down for maintenance", Encoding.UTF8, "text/plain"));

    var error = await Assert.ThrowsAsync<MonoCloudServiceUnavailableException>(() => _managementClient.Users.CreateUserAsync(new CreateUserRequest()));

    Assert.Equal("Down for maintenance", error.Message);
    Assert.Null(error.ErrorCode);
  }

  [Fact]
  public async Task Bad_request_error_should_handle_correctly()
  {
    const string response = """
    {
      "type": "https://httpstatuses.io/400",
      "title": "Bad Request",
      "status": 400,
      "detail": "Bad Request Detail",
      "traceId": "00-2e0cd141be28223b233dd3907cbe58b4-2ba9f9375b4b78e0-01"
    }
    """;

    _httpMessageHandlerMock.SetupRequest(_ => Task.FromResult(true)).ReturnsResponse(HttpStatusCode.MethodNotAllowed, new StringContent(response, Encoding.UTF8, "application/problem+json"));

    try
    {
      await _managementClient.Users.CreateUserAsync(new CreateUserRequest());
      throw new Exception("Invalid");
    }
    catch (Exception e)
    {
      Assert.True(e is MonoCloudBadRequestException);
      var mcError = (e as MonoCloudBadRequestException)!;
      Assert.NotNull(mcError.Response);
      Assert.Equal("Bad Request", mcError.Message);
      Assert.Equal("Bad Request Detail", mcError.Response.Detail);
      Assert.Equal("Bad Request", mcError.Response.Title);
      Assert.Equal("https://httpstatuses.io/400", mcError.Response.Type);
      Assert.Equal(400, mcError.Response.Status);
      var traceIdJsonElement = (JsonElement)mcError.Response.ExtensionData["traceId"];
      Assert.Equal("00-2e0cd141be28223b233dd3907cbe58b4-2ba9f9375b4b78e0-01", traceIdJsonElement.GetString());
    }
  }

  private void SetMockResponse(object response, HttpStatusCode code = HttpStatusCode.OK, IDictionary<string, string>? headers = null) =>
    _httpMessageHandlerMock.SetupRequest(async message =>
    {
      try
      {
        var val = await message.Content!.ReadAsStringAsync();
        _requestMessage = JsonConvert.DeserializeObject<Dictionary<string, object>>(val)!;
      }
      catch
      {
        //
      }
      return true;
    }).ReturnsJsonResponse(code, response, configure: (message) =>
    {
      if (headers is not null)
      {
        foreach (var httpResponseHeader in headers)
        {
          message.Headers.Add(httpResponseHeader.Key, httpResponseHeader.Value);
        }
      }
    });
}
