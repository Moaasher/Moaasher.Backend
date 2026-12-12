# Flutter API changes

- `POST /api/auth/register` now accepts `{ "email": "..." }` only. Password and profile values are no longer accepted during registration.
- `POST /api/auth/confirm-email` now accepts `userId`, `token`, `fullName`, `password`, `confirmPassword`, and `phoneNumber`. The email confirmation token remains in the URL fragment; the Flutter app should collect the remaining values and submit them to this endpoint. Password policy validation applies here.
- A successful registration or duplicate-email attempt returns the same generic `202 Accepted` response. Registration email is sent asynchronously; clients must not infer account existence from response content.
- New authenticated endpoints: `POST /api/auth/change-password` (`currentPassword`, `newPassword`, `confirmPassword`); `POST /api/auth/logout-all`.
- New Admin endpoint: `PUT /api/admin/users/{userId}/status` with `{ "isDisabled": true|false }`.
- Disabled accounts cannot sign in or refresh; password change and logout-all revoke all active sessions.
- Phone number is collected during email confirmation but is not verified and must not be used for authentication or recovery.
- Session authorization now checks the current security stamp and active refresh-token family on each access-token request. Clients should treat a 401 as requiring sign-in.

Admin MFA remains a later phase. Suggested TOTP design: enroll only after password re-authentication; store a protected TOTP secret and one-time recovery code hashes; require a verified TOTP challenge at Admin sign-in; issue a short-lived MFA-pending challenge before access/refresh tokens; require re-authentication to rotate/disable MFA and audit those events.
