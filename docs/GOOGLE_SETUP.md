# Google features in NOVA

These optional features belong to `src/Client.Web`. Warehouse's Gemini key is separate and cannot enable Google sign-in or Maps lookup. Existing password login and manual address entry work when Google features are disabled.

## Continue with Google

1. Sign in to [Google Cloud Console](https://console.cloud.google.com/) and choose a project you own or have permission to configure.
2. Open **Google Auth Platform**. Configure the app branding as **NOVA**, with your support/contact email. For a team demo, use an **External** audience in **Testing** and add the Google accounts that will test it. Do not publish the app as part of local setup.
3. Under **Clients**, create an OAuth client of type **Web application**. A Maps/Gemini API key is not an OAuth client.
4. Add this exact authorized redirect URI:

   ```text
   https://localhost:7143/signin-google
   ```

   If NOVA uses another HTTPS port, register that exact URI too. Production needs its own HTTPS redirect URI and the applicable Google consent/verification setup.
5. Copy the **Client ID** and **Client secret**. Open PowerShell 7.4+ in the repository root and run:

   ```powershell
   .\scripts\Set-Google.ps1 -Feature SignIn
   ```

6. Enter the Client ID and paste the client secret into the hidden prompt. The script saves `Authentication:Google:Enabled`, `ClientId` and `ClientSecret` in NOVA's local .NET user-secrets; no credentials go in Git.
7. Restart NOVA using the same launch method as before. **Continue with Google** appears on Login and Register.
8. Test with a permitted Google account. A new customer completes their name and phone number before an account is created. Google email must be verified. A cancelled sign-in returns to Login with a useful message.
9. If the Google email already belongs to a NOVA account, sign in with the existing NOVA password, then open **My account > Sign-in options > Connect my Google account**. Choose the matching Google email. NOVA does not automatically join accounts just because their emails match.

Google-only customers can set a NOVA password under **Sign-in options**. Existing passwords, carts and orders are retained. The app uses the existing Identity login tables; no database migration is required.

Reference: [Microsoft's Google login setup](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/social/google-logins?view=aspnetcore-10.0), [Google OAuth web application setup](https://developers.google.com/identity/protocols/oauth2/web-server).

## Use my current location

The browser asks for location access only after the customer clicks the button. NOVA sends the coordinates to Google's **Geocoding API v4**, then displays a nearby address for review. **Use this address** fills the address fields; the customer must still check them and save the address or continue checkout. Building, apartment, phone and recipient details remain editable. Denied permissions, timeouts and missing street results leave manual entry available.

1. For a university prototype, read [Google's Maps Demo Key instructions](https://developers.google.com/maps/documentation/javascript/demo-key). Eligible personal Google accounts can request a demo key without billing; it has daily limits and supports Geocoding API v4. Availability and limits are controlled by Google.
2. For production, follow [Geocoding API v4 setup](https://developers.google.com/maps/documentation/geocoding/get-api-key-v4): use a billing-enabled project and enable the Geocoding API. Review charges and configure appropriate quotas before making requests. Local setup does not enable billing automatically.
3. For a standard production key, restrict it to the Geocoding API and the server's outbound public IP where possible. This is a server-side web service: browser referrer restrictions are not appropriate. A teammate with a different outbound IP needs a matching restriction or their own key. Keep prototype keys private too.
4. Run this in PowerShell 7.4+ at the repository root:

   ```powershell
   .\scripts\Set-Google.ps1 -Feature Location
   ```

5. Paste the Maps key into the hidden prompt. The script saves `GoogleMaps:Enabled` and `GoogleMaps:ApiKey` in NOVA user-secrets. The key is sent only from the server to Google's fixed HTTPS endpoint, never to browser JavaScript.
6. Restart NOVA. Sign in, then open **My account > Addresses > Add an address**, or select **Enter a new address** at checkout. Click **Use my current location** and allow browser location access.
7. Review the suggestion and select **Use this address**. Check street, city, region, country and building/apartment information before saving. Laptop location estimates can be inaccurate; do not treat the suggestion as a verified delivery address.

Only a saved, reviewed address becomes part of the customer's address/order data. Raw coordinates are not stored in NOVA. Lookup is limited to authenticated customers, protected by antiforgery, and limited to five requests per customer per minute. Google Maps attribution accompanies suggestions. Before public deployment, make NOVA's privacy and terms notices publicly accessible and review the applicable [Geocoding policies](https://developers.google.com/maps/documentation/geocoding/policies) and [service terms](https://cloud.google.com/maps-platform/terms/maps-service-terms), including section 6.3.2 for user-facing address retention.

## Each friend's laptop

After the feature is reviewed and merged, pull the code, restore/build, then run the setup script for each feature wanted on that laptop. Each laptop needs its own local secret configuration; Git does not distribute credentials. The same localhost callback works on different laptops running NOVA on port 7143, provided they use an authorized OAuth client and permitted Google test accounts. Do not reuse or publish the Warehouse Gemini key.

Restart a normal local instance with:

```powershell
dotnet run --project src/Client.Web --launch-profile https
```

For an already prepared full-demo session, restart its existing store instead:

```powershell
.\scripts\Stop-FullDemo.ps1 -App Store
.\scripts\Start-FullDemo.ps1 -App Store
```

## Troubleshooting

| Symptom | Check |
|---|---|
| Google button is missing | Complete the appropriate setup script and restart NOVA. Missing credentials leave optional controls hidden. |
| `redirect_uri_mismatch` | Register the exact NOVA HTTPS origin, port and `/signin-google` path in the OAuth client. |
| Google rejects a test account | Add it to the OAuth app's permitted test users and check the account's organization policies. |
| Existing account needs connecting | Sign in normally first, then connect the matching Google email under Sign-in options. |
| Location is denied or unavailable | Use HTTPS, check site/browser/OS location permissions, or enter the address manually. |
| Location lookup is unavailable | Check key eligibility, enabled Geocoding API v4 access, API/IP restrictions, quota and billing requirements. The app intentionally does not expose provider errors or keys to customers. |
| Address is incomplete or imprecise | Review and edit the address; location lookup cannot determine an apartment or guarantee a delivery point. |

## Implementation and testing

The only added runtime package is Microsoft's `Microsoft.AspNetCore.Authentication.Google` 10.0.15, matching the existing .NET/Identity packages. It handles OAuth state, correlation, PKCE and external cookies. No Google JavaScript SDK or map-rendering dependency is needed.

Run .NET tests and the dependency-free JavaScript tests:

```powershell
dotnet test tests/OnlineStore.Tests/OnlineStore.Tests.csproj
node --test tests/frontend.test.cjs tests/location.test.cjs
```

Automated tests use fake Google responses and exercise account safety and error handling. They do not prove live Google consent, browser location accuracy or Maps account access. Complete the manual flows above with real credentials before approving the feature. QA startup disables real SMTP, Google and RabbitMQ integrations.
