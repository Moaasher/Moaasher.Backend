# Security deployment configuration

Development loads the JWT signing key from User Secrets. Set it with `dotnet user-secrets set "Jwt:SigningKey" "<random key of at least 32 characters>" --project EGX.Vision.API` and remove any local hard-coded key from ignored development settings. Development retains its local Data Protection key directory and permits HTTP auth links.

Before deployment outside Development, configure:

- `Jwt__SigningKey`, `Jwt__Issuer`, `Jwt__Audience`.
- `AllowedHosts` to the exact host names served by the API (wildcard is rejected).
- `AuthLinks__ClientBaseUrl` as the Flutter app's HTTPS link base.
- `DataProtection__KeysPath` as persistent storage shared by instances where needed.
- `DataProtection__CertificatePath` and `DataProtection__CertificatePassword` for the X.509 certificate used to encrypt Data Protection keys. Protect the certificate and password using the hosting environment's secret facilities.
- `ForwardedHeaders__TrustedProxies__0`, `__1`, etc. with proxy IP addresses only. An empty list ignores forwarded headers.
- `MOASHER_CONNECTION` and the existing email/bootstrap-admin configuration.

HSTS is enabled outside Development. No production hostname or hosting provider is selected here.
