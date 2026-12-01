<img width="1166" height="753" alt="mailbox" src="https://github.com/user-attachments/assets/5a67d2d3-a36c-49c0-99ee-4f85dcd0f9c0" />
# MailClient — WinUI 3 IMAP mail client

A desktop mail client built with **C# / .NET 8 / WinUI 3**. Logs in with an email
authorization code (QQ / 163 / 126), pulls the inbox over IMAP, and shows messages in a
list + detail layout.

Built over a weekend as a personal project — not client work.

> Screenshots: `docs/welcome.png` (login wizard) · `docs/mailbox.png` (list + detail)

## Features

- **Two-step login wizard** — pick a provider, enter the address, then the authorization code;
  the two steps slide horizontally with a fade
- **Live validation** — the "Next" button only enables when the address looks valid, the
  "Sign in" button only when the code is long enough
- **IMAP via MailKit** — host lookup by provider, TLS on 993, clear error messages for
  wrong codes and disabled IMAP
- **Summary-first loading** — only envelope + flags + UID for the last 30 messages; the
  newest 10 also get their body, the rest load on demand
- **List + detail layout** — sender / recipient / date header on top, scrollable body below,
  with text selection enabled
- **Async throughout** — no UI freeze while connecting or fetching

## How the mail loading works

```
ConnectAsync(host, 993, SslOnConnect)
  → AuthenticateAsync(address, authCode)
  → Inbox.OpenAsync(ReadOnly)
  → FetchAsync(start, end, Envelope | Flags | UniqueId)   // summaries only
  → GetMessageAsync(uid) for the newest 10                 // bodies on demand
```

Fetching every message body up front is the classic mistake — a 5,000-message inbox turns
into hundreds of megabytes. Fetching summaries first keeps login under a second.

## Project layout

```
MainWindow.xaml / .cs     welcome wizard + mailbox layout + login flow + IMAP fetch
Models/MailItem.cs        one message (from, to, subject, date, preview, body)
App.xaml.cs               app entry
```

## Build

Requires Visual Studio 2022+ with the **Windows application development** workload.

```
Open Email.csproj → platform x64 → F5
```

MSIX-packaged: running the raw `bin\...\exe` fails with `REGDB_E_CLASSNOTREG` — start it
through the packaged app.

To test with a real account: enable **IMAP/SMTP** in the mailbox settings and generate an
**authorization code** (not the login password).

## Status

Personal project. Only QQ / 163 / 126 are wired up; Outlook needs OAuth2 and is not
supported yet.

## Hire me

I build small, well-scoped Windows desktop apps and fix crashes / freezes / slow startup in
existing C# apps.

→ [Fiverr profile](https://www.fiverr.com/johnsmih23)

## License<img width="1166" height="753" alt="welcome" src="https://github.com/user-attachments/assets/98b1e2d7-c537-4590-ba99-e6535ba166b9" />
<img width="1166" height="753" alt="mailbox" src="https://github.com/user-attachments/assets/34c3b138-d821-451a-a5a2-33de0dbede18" />


MIT
