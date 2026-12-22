# Manage Account: from Razor Pages to the Vue client

The Manage Account pages (`Pages/Account/Manage`) move into the Vue client as ordinary pages, backed by new API
endpoints. The sign-in pages (Login, Register, password reset, email confirmation, 2FA login, external login, Logout)
stay Razor.

## Decisions

- **Look:** the new pages are built from the client's own components and styles (`text-well`, bootstrap-vue-next forms,
  the client's pills), with the nav as pills along the top. Nothing from `identity.css`'s Manage styles is carried over; that block is deleted
  at the end.
- **Words:** every label, button, message and status text is moved over verbatim from the Razor pages and their page
  models (the `StatusMessage` strings included). Anything that needs new words gets `STEVEWRITES`.
- **URL:** the pages move to a new client route, `/manage-account/...`, and the server answers the old
  `/Account/Manage/...` URLs with a permanent redirect to the matching new one. Those old URLs are in the public bid
  emails, the Discord bot's replies, the invite form, the Discord Bot page and people's bookmarks, so they must keep
  working. `/Account` then stays wholly the server's (the dev server proxies it there).
- **Validation:** the rules (required, lengths, matching passwords, email format, Identity's password rules) stay on
  the server in the request models. The client may check them too, for speed, but the server decides.

## Security

These are the account's most sensitive actions, so the API must be at least as safe as the Razor forms.

- **Cross-site requests (CSRF).** Today every Manage form carries an antiforgery token. The rest of the API carries
  none: it relies on JSON bodies (a cross-site form can't send `application/json` without a CORS preflight, and no
  other origin is allowed) and the cookie's `SameSite=Lax`. That is sound, but moving password, 2FA, login and delete
  actions onto it would lower their protection from two layers to one. **Fix:** the new account controller requires
  an antiforgery token in a request header (`X-XSRF-TOKEN`) as well, issued by an endpoint the client calls first.
  Every action takes a JSON body, never form fields. The one real form post left (linking an external login, below)
  validates a token in the form.
- **Only the signed-in user, always.** Every endpoint loads the user from the cookie (`GetUserAsync(User)`); no
  endpoint takes a user id. Requests that name a login to remove are checked against that user's own logins.
- **Secrets never cached or kept.** The authenticator key and recovery codes go out only in responses marked
  `Cache-Control: no-store`, are never put in the Pinia store, and are gone when the page is left, as today.
- **Sessions.** Password, login and authenticator changes keep calling `RefreshSignInAsync`, which reissues the cookie
  on the API response exactly as on the Razor post. Deleting the account signs out on the server, then the client
  reloads the site.

### Gaps that exist today

Found while reading the page models. Not caused by the move, but the move is the time to decide.

| Gap | Today | Decision |
|---|---|---|
| Removing your last way to sign in | Only the page hides the Remove button; the server would remove a login that leaves no password and no other login | **Fixed in the API:** the server refuses it |
| Delete Account's password check | Unlimited attempts; doesn't count toward lockout | Left as is for now (see the end) |
| Disable 2FA, Reset Authenticator, Remove Login | No password needed | Left as is for now (see the end) |
| Email links' host | Built from the request's Host header | Unchanged by the move (see the end) |

## What depends on server rendering, and the fix

| Feature | Why it's tied to the server | Fix | Compromised? |
|---|---|---|---|
| **Linking an external login** (Google, Discord...) | OAuth is a chain of full-page redirects: a POST that challenges the provider, then the provider's redirect back to a callback that adds the login | Keep two small server endpoints, not Razor pages: a form POST (a real page navigation, with an antiforgery token) that issues the challenge, and the callback, which adds the login, refreshes the Patreon role and redirects to `/manage-account/external-logins` with the outcome in the query string. `ExternalLoginFailure` redirects there too | No |
| **Status messages after a save** ("Your password has been changed.") | Carried across the redirect in TempData | The API answers with the outcome; the page shows the same message | No |
| **Recovery codes shown once** | Generated on a POST, passed to ShowRecoveryCodes through TempData, so a refresh drops them | The POST's response carries the codes; the page shows them in place. A refresh drops them, as now | No |
| **Change Password vs Set Password** | The server redirects to whichever applies | The API says whether the user has a password; the client shows the right form | No |
| **QR code** | `qr.js` and `qrcorejs` from the Razor layout | A QR component in the client. It needs a QR library: either an npm package (a new dependency) or a port of the existing `qrcorejs` | No |
| **Display number popover** | Bootstrap's popover started by the Razor layout | The client's own popover or tooltip component | No |
| **External Logins shown only when providers exist** | Read from the server's schemes when rendering | The API lists the providers that are set up | No |
| **Pages that work without JavaScript** | Razor forms post without it | None: the client needs JavaScript, as the rest of the site already does | **Yes, minor.** The Manage pages stop working with JavaScript off |
| **The page models' error pages** (Disable 2FA and Generate Recovery Codes throw when 2FA is off) | Server exceptions become 500 pages | The API answers 400 with a reason and the client shows it; the buttons are hidden in that state anyway | No, an improvement |

Nothing found needs server rendering to keep working or to stay secure. The only feature that loses anything is
working with JavaScript off.

## Steps

Each step is built, tested and committed alone, then reviewed before the next.

1. **The account API.** An `AccountManageController` (or new actions on `AccountController`): reading the account
   (display name and number, email and whether confirmed, email and general settings, has password, logins,
   providers, 2FA state, support tickets) and one action per Razor post. It uses request and response models,
   server-side validation, the antiforgery header check, no-store on secrets, and the gaps fix above. Integration
   tests for each action, including CSRF rejection, another user's login, and removing the last login. Regenerate
   the NSwag clients.
   *As built:* `AccountManageController` at `api/AccountManage/*`, with `[AutoValidateAntiforgeryToken]` (the header is
   `X-XSRF-TOKEN`, from `GET AntiforgeryToken`) and no-store on every answer. Removing a login names only the provider:
   the provider key never leaves the server. Making the authenticator key is a POST (`AuthenticatorSetup`), since it
   can change the account. Changes clear the base controller's session copy of the user, so `CurrentUser` sees them.
   A handful of error answers for states the pages never offer (changing a password you don't have, disabling 2FA
   that's off) are `STEVEWRITES`. `ApiSession.UseAccountManageAntiforgeryAsync` sends the token in tests.
2. **External login linking.** The challenge and callback endpoints, `ExternalLoginFailure` pointed at the new page,
   and integration tests for the callback's outcomes.
   *As built:* `AccountLinkLoginController`, outside the generated clients: `POST api/AccountManage/LinkLogin` (a form
   with `provider` and `__RequestVerificationToken`; an unknown provider is a 400) and
   `GET api/AccountManage/LinkLoginCallback`. Both end at `/manage-account/external-logins?outcome=added|not-added|failed`,
   with `&provider=<scheme name>` on a failure so the page can name it from its own list: no words travel in the URL.
   The callback no longer throws when there's no sign-in of the user's own (it answers `failed`). After linking it
   refreshes the cookie and clears the session copy of the user, so a new Plus role shows at once.
   `ExternalLoginFailure` sends a failed link to the new page only when the link was started there (the sign-in was to
   return to the new callback); otherwise it keeps the Razor page's behaviour until step 5. Tests run the real chain
   of redirects through a fake provider (`FakeExternalLoginHandler`, in its own `ExternalLoginWebApplicationFactory`),
   including the login-CSRF case: a sign-in one user started, finished in another user's browser, links to neither.
3. **The first Vue pages.** The Manage layout (heading and nav) and Profile, General Settings, Email, Password.
   After saving a display name or settings, the auth store reloads the current user so the rest of the site sees the
   change.
   *As built:* `pages/manage-account.vue` is the layout (the heading and the pills, a `nav` named by the heading) with
   `manage-account/index.vue` (Profile, at `/manage-account`), `general-settings.vue`, `email.vue` and `password.vue`
   (Change or Set, by whether the account has a password). Pills for sections that haven't moved yet link to their
   Razor pages; External logins shows only when the site has providers or the user has a login. `accountManageClient`
   fetches the antiforgery token once and sends it on every non-GET. Words are the Razor pages' own; the identity.css
   account strip and subtitle aren't carried over. UI tests (`ManageAccountTests`) cover the pills and each save.
4. **The rest of the Vue pages.** Two-factor (enable with the QR code, disable, reset, recovery codes, forget this
   browser), External Logins, Support Ticket, Delete Account.
   *As built:* each Razor page is a page under `/manage-account/`: `two-factor-authentication`, `enable-authenticator`,
   `disable-2fa`, `reset-authenticator`, `generate-recovery-codes`, `external-logins`, `support-ticket` and
   `delete-account` (ShowRecoveryCodes has no page: the codes show in place on the page that made them, from
   `components/manageAccount/recoveryCodes.vue`). Every pill is now a client link, and the Two-factor pill stays current
   on its sub-pages. A status message that followed a redirect travels as `?outcome=` and the page drops it from the URL
   once shown, as TempData forgot it. The QR code is `components/generic/qrCode.vue`, an SVG drawn with
   `qrcode-generator` (Kazuhiko Arase's, the generator inside the old `qrcorejs`); it's hidden from screen readers, as
   the key beside it says the same. External Logins posts a real form with the token from `getAntiforgeryToken()`.
   Resolved tickets show their times in the reader's own zone, like the rest of the client, not Eastern. `Totp` moved
   to IntegrationTestSupport so the UI tests can turn 2FA on.
5. **The switch.** Point every link at the new route (top nav, `_LoginPartial`, the invite form, the Discord Bot page,
   the public bid email, the Discord bot), add the redirects from the old URLs, delete the Razor Manage pages,
   `ManageNavPages` and the Manage block of `identity.css`, drop `ExternalLoginFailure`'s Razor branch (a failed link
   then always goes to the new page), and update the tests that used the Razor pages
   (`DevSignInTests`, `NavigationTests`). Add UI tests for the new pages.
   *As built:* `ManageAccountRedirects` answers every GET under `/Account/Manage` with a 301 to its client page
   (ChangePassword and SetPassword both to `password`, ShowRecoveryCodes to `two-factor-authentication`, anything
   unknown to `/manage-account`), dropping the query string. The Discord bot's "link your account" replies now go
   straight to `external-logins`; the invite form keeps a plain link, as it sits in a modal. The Razor pages' `qr.js`
   and `qrcorejs` went with them. Of the Manage block of `identity.css`, only the orange ticked box (Login's Remember
   me) stays, with the site's pills, which nothing else used, gone too. `SupportTicketResolvedHistoryTests` now read
   the tickets from the API; `ManageAccountRedirectTests` cover each old URL.
6. **Log Off in one click.** Added after step 5. The Razor Logout page only showed a button that posted its form, so
   logging off took two clicks and a page. Replace it with `AccountLogoutController` at the same path: a POST signs
   out and redirects home, checking the antiforgery token only while someone is signed in (an expired sign-in has
   nobody to log out, so it goes home rather than failing); a GET, from old bookmarks, just goes home. The client's
   Log Off posts a hidden form with the token from `getAntiforgeryToken()`, and the Razor menu posts its own form.
   The full page load resets the client. Logout stays a POST so another site can't log a user out. `LogoutTests`
   and two `NavigationTests` cover it.

The Razor pages keep working until step 5, so steps 1 to 4 can ship without changing anything users see.

## Left open

Gaps that exist today and that this work deliberately doesn't close. Each could be its own change later.

- **Delete Account's password check has no limit.** Wrong passwords can be tried without end, and they don't count
  toward lockout.
- **Disabling 2FA, resetting the authenticator and removing a login need no password.** A signed-in session alone is
  enough, so anyone at an unlocked, signed-in browser can do them.
- **Email links take their host from the request.** The confirmation and change-email links are built from the Host
  header rather than a configured address.
