---
"@monocloud/management-dotnet": minor
---

Exposed `ErrorCode` on `MonoCloudResourceExhaustedException`, which now derives from `MonoCloudCodedException`. The error code of a 429 was previously only readable from `Response.ErrorCode`. The exception also carries the rate limit the server reported, as `RetryAfter`, `Limit`, `Remaining` and `Reset`
