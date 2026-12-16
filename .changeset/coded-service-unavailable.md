---
"@monocloud/management-dotnet": minor
---

Added `MonoCloudServiceUnavailableException` for 503 responses, which exposes the error code the api reports as `ErrorCode`. A 503 was previously reported as `MonoCloudServerException`, so code that catches that type for a 503 needs to catch the new one
