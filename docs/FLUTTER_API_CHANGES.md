# Flutter API changes

- `POST /api/auth/register` accepts `{ "email": "..." }` only. Password and profile values are not accepted during registration.
- `POST /api/auth/confirm-email` accepts `email`, `code`, `fullName`, `password`, `confirmPassword`, and `phoneNumber`. The six-digit code is sent by email, expires after 10 minutes, and must be submitted with the account details. Password policy validation applies here.
- `POST /api/auth/forgot-password` sends a six-digit reset code to a confirmed account. `POST /api/auth/reset-password` accepts `email`, `code`, `newPassword`, and `confirmPassword`.
- Email codes allow at most five verification attempts and five sends per user and purpose per hour. Unknown emails, invalid codes, and expired codes use the same generic error response.
- A successful registration or duplicate-email attempt returns the same generic `202 Accepted` response. Registration email is sent asynchronously; clients must not infer account existence from response content.
- New authenticated endpoints: `POST /api/auth/change-password` (`currentPassword`, `newPassword`, `confirmPassword`); `POST /api/auth/logout-all`.
- New Admin endpoint: `PUT /api/admin/users/{userId}/status` with `{ "isDisabled": true|false }`.
- Disabled accounts cannot sign in or refresh; password change and logout-all revoke all active sessions.
- Phone number is collected during email confirmation but is not verified and must not be used for authentication or recovery.
- Session authorization now checks the current security stamp and active refresh-token family on each access-token request. Clients should treat a 401 as requiring sign-in.

Admin MFA remains a later phase. Suggested TOTP design: enroll only after password re-authentication; store a protected TOTP secret and one-time recovery code hashes; require a verified TOTP challenge at Admin sign-in; issue a short-lived MFA-pending challenge before access/refresh tokens; require re-authentication to rotate/disable MFA and audit those events.
