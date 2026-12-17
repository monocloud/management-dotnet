---
"@monocloud/management-dotnet": minor
---

Exposed `ErrorCode` on `MonoCloudUnauthorizedException`, which now derives from `MonoCloudCodedException`. The error code of a 401 was previously only readable from `Response.ErrorCode`
