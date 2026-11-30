# Real password-reset emails for NOVA

These settings belong to **NOVA (`src/Client.Web`) only**. Each developer running NOVA on a separate laptop configures a sender once on that laptop. Warehouse does not use these settings.

## Gmail setup on each laptop

Once NOVA runs locally, open PowerShell 7.4+ in the repository root:

```powershell
./scripts/Set-Email.ps1 -SenderEmail "your-sender@gmail.com"
```

Sign in to the Google account that owns the sender address. Enable two-step verification if needed, then create a NOVA App Password at [Google App Passwords](https://myaccount.google.com/apppasswords). Paste that App Password into the script's hidden prompt. Do not use the normal Google password or commit credentials. Google documents eligibility and account restrictions in [App Passwords help](https://support.google.com/mail/answer/185833?hl=en).

The helper uses `smtp.gmail.com:587` with STARTTLS, sends one setup email **to the sender account**, and only saves the configuration after SMTP accepts that message. Check Inbox and Spam. Settings are stored in the NOVA project's .NET user-secrets outside Git. This is local development storage, not an encrypted production vault.

Restart the NOVA process after setup. For a normal local launch:

```powershell
dotnet run --project src/Client.Web --launch-profile https
```

If using `Start-FullDemo.ps1`, restart only Store with its stop/start helpers. Do not start two copies on port 7143.

The default link address is `https://localhost:7143`. This is correct when each friend runs NOVA on their own laptop: request the reset from that laptop and open the email link on **the same laptop**, with that same NOVA instance running. The email must belong to an account registered in that laptop's NOVA database. A teammate's separately installed database and token-protection keys do not share accounts or reset tokens automatically.

If using a different HTTPS port or hosting NOVA at a shared address, pass the matching address:

```powershell
./scripts/Set-Email.ps1 -SenderEmail "your-sender@gmail.com" -PublicBaseUrl "https://localhost:7243"
```

Do not open localhost reset links on a different laptop or phone that is not running that NOVA instance. A shared website requires a reachable HTTPS deployment and its matching `PublicBaseUrl`; email configuration alone does not publish the website.

## What is saved

| Setting | Purpose |
|---|---|
| `Email:Host` / `Email:Port` | SMTP server and STARTTLS port; Gmail uses `smtp.gmail.com` / `587` |
| `Email:EnableSsl` | `true`; SMTP upgrades the connection using STARTTLS |
| `Email:From` / `Email:UserName` | Sender account and SMTP login |
| `Email:Password` | App Password, entered only in the hidden prompt |
| `Email:PublicBaseUrl` | HTTPS URL of the NOVA instance issuing the reset token |

For another SMTP provider, the helper also accepts `-SmtpHost` and `-Port`. It expects STARTTLS and an email-address username. The normal Gmail settings support delivery to registered Gmail and other valid email addresses; the recipient does not need to use the same provider as the sender.

Each laptop needs its own local secret configuration. Use a separate revocable App Password for each authorized device, or each developer's own sender. Pulling the repository deliberately does not copy credentials.

## Reset behavior

- A registered address receives a one-hour ASP.NET Core Identity reset link. A completed password reset invalidates that token for reuse.
- Unknown addresses receive the same public acknowledgement, without sending a message.
- SMTP failures are logged without reset tokens. They do not expose account existence in the page response or fall back to showing the reset link on the page.
- Without SMTP, Development stores messages in its local mailbox and clearly displays that no external email is sent. Production requires valid SMTP configuration.
- Configured SMTP links use `Email:PublicBaseUrl`, not the browser request's Host header. Tokens never appear in forgot-password responses or email body logs.
- NOVA's existing order-confirmation sender also uses these SMTP settings. No Warehouse email integration was added.

## Verification on 30 November 2026

- NOVA Release build: zero warnings/errors.
- 86 .NET tests pass, including 9 real SQL integration tests and 14 new email/reset tests.
- 88 store HTTP acceptance checks pass in a disposable database, including the full reset → new password → login flow, rejection of token reuse, and no reset link in the HTML.
- SMTP protocol tests use a loopback capture server, verifying delivery and provider rejection without sending email to real accounts. These tests are **not proof of Gmail inbox delivery**.
- Gmail authentication and inbox delivery must be verified with the sender's App Password. The helper verifies SMTP acceptance; the user must confirm inbox receipt.

`Start-QA.ps1` explicitly disables external SMTP and RabbitMQ for automated fixture tests, even if a developer has real email credentials configured. No database schema or existing customer records are changed by email setup.
