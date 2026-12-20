# Account pages: the site's look

The pages under `/Account` are Razor Pages in `FantasyCritic.Web/Pages/Account`, not part of the Vue client. They have
their own layout, `Pages/Shared/_Layout.cshtml`, which loads a different stack from the rest of the site: Bootstrap
4.0 with the Bootswatch Superhero theme from a CDN, jQuery 3.2, the Font Awesome 4 kit, and `wwwroot/css/identity.css`.
So they look like another site: Superhero's blue-grey forms and buttons, a bare logo bar, forms at a third of the
page's width, and no panels.

32 pages, in two groups:

- **Sign-in flow**, standalone pages: Login, Register, RegisterConfirmation, ConfirmEmail, ConfirmEmailChange,
  ResendEmailConfirmation, ForgotPassword, ForgotPasswordConfirmation, ResetPassword, ResetPasswordConfirmation,
  ExternalLogin, LoginWith2fa, LoginWithRecoveryCode, Lockout, AccessDenied, Logout.
- **Manage account**, under `Manage/_Layout.cshtml` with a side nav: Profile, General Settings, Email, Password (and
  Set Password), External Logins, Two-factor Authentication (Enable Authenticator, Disable 2FA, Reset Authenticator,
  Generate and Show Recovery Codes), Support Ticket, Delete Account.

The site's words are written by a human (see CLAUDE.md): no step changes any wording. Field names, ids, labels and
button text stay as they are, so `LoginTests`, the integration tests' `ApiSession` (which posts the Register and Login
forms by field name) and anything else that finds these pages keep working. Anything that would need new words, such
as an "or" between the password form and the external sign-in buttons, goes in as `STEVEWRITES`.

## 1. The site's theme

- The layout moves to Bootstrap 5.3, the client's version, with `data-bs-theme="dark"` as in the client's
  `index.html`, and `identity.css` sets the brand colours the client's `_custom-bootstrap.scss` sets (primary
  `#d6993a`, secondary `#3a3a3a`, info `#3aacd6`, danger `#aa1e1e`, dark `#15171a`), its button and link styles, and a
  `.text-well` like the client's. Bootswatch goes.
- The markup follows Bootstrap 5: `form-group` becomes `mb-3`, checkboxes become `form-check`, `data-toggle` becomes
  `data-bs-toggle`, and the one popover (display number) is started with Bootstrap 5's own API.
- jQuery stays, only for the unobtrusive validation scripts.
- Bootstrap 5 from the CDN rather than built from the client's SCSS: the account pages then don't depend on the
  client's build, and sign-in works even when the SPA is broken. The cost is the colours written twice; a comment in
  each file points at the other.

## 2. The sign-in flow

- Each page is one centred panel (`.text-well`) under its heading, narrow enough for a form: the short confirmation
  pages are a sentence or two in it.
- Login and Register: the password form and the external sign-in buttons side by side from md, one above the other on
  a phone, with the buttons full width and the same size as each other.
- The links under the login form (forgot password, register, resend confirmation) grouped below the button.

As built: the panel is `.account-page` (30rem) with a `.text-well` inside; Login and Register widen to
`.account-page-wide` (50rem) only when at least one external provider is set up, which isn't the case locally, so
without one they show the form alone at the narrow width. A line sets the buttons off from the form (on their left
from md, above them on a phone), with no "or" in it. Each form's submit button is full width. The `<hr />`s under the
headings go; the subheadings ("Enter your email.") move into the panel.

## 3. Manage account

- The side nav styled as the site's pills (orange when active), turning into a row that wraps above the content on a
  phone.
- Each page's content in a panel, its forms at a readable width.
- Delete Account's panel edged in the danger colour.

As built: `Manage/_Layout.cshtml` puts every page's body in one `.text-well.manage-content`, and adds
`manage-content-danger` when the active page is Delete Account, so the pages themselves only lose their
`row`/`col-md-6` wrappers: forms are capped at 32rem instead. The nav is `flex-md-column`, a wrapping row below md.
The General Settings and Email checkboxes become `form-check`s with their description as `form-text` under the label.
Support Ticket's cards become sections of the panel (a darker fill and a thin border), not panels of their own.

## 4. The header

- The logo bar matched to the client's top nav: its height, background and the logo's size, with the Manage Account,
  Logout, Log In and Sign Up links styled as the client's.

As built: the header is the client's `bg-dark` navbar with no vertical padding, a `container-fluid` with 1rem sides and
the one 47px logo (Plus or not), cut to its emblem below 551px rather than swapped for a second image. Signed in, the
Manage Account and Logout links become the client's menu under the user's name, with its "Manage Account" and "Log Off"
items; signed out, Log In and Sign Up are the client's buttons, as links styled as buttons rather than buttons inside
links, their icons hidden below 1500px as the client's are. The site's page links (How to Play, Games...) stay off the
account pages.

## 5. Manage account, with more life

- The nav goes back above the panel as a row of equal pills (four across at the page's 60rem), and the page is centred.
- Every pill, and each page's title, has its section's icon (Font Awesome 4, hidden from screen readers): user,
  sliders, envelope, key, link, shield, life-ring, trash. `ManageNavPages.Icon` holds the map.
- A strip above the nav: a circle with the display name's first letter, the name with its `#number`, and the email.
- The panel's headings have a thin orange rule under them, as section headings; blocks within a page are
  `.manage-section`s (a darker fill, a thin border).
- Delete Account's pill is outlined in the danger colour, and red when active.
- Profile: the name and number on one line, `Name #1234`, as the site shows users.
- General Settings and Email: each checkbox a switch in a bordered row, its description beneath.
- Email: the current address as text with the ✓ as a green badge, not a disabled field.
- Two-factor: an "Authenticator app" block and a "Recovery codes" block (the title of the codes page), with Forget
  this browser and Disable 2FA below them; the recovery codes shown as a grid of tiles.
- Enable Authenticator: the steps numbered in circles, the QR code on a white tile, the key in a monospace box.
- Support Ticket: the verification code as a large monospace tile; each resolved ticket with its dates beside it.
- External Logins: linked accounts as rows in their provider's colour with its logo.
- Delete Account: a warning icon by "Warning!", and the password and button in their own box under the list, the same box as the other sections.

No new words: everything shown is already on the pages or is their data.
