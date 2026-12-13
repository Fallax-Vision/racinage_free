# Racinage Free

Racinage Free is the open-source Windows portable edition of Racinage for the Lite Free plan. It runs locally on one Windows device and stores family data under `%LOCALAPPDATA%\Racinage Free`. The optional Plugins tab connects only to the signed public Racinage plugin catalog and hosted purchase pages; it does not connect the local family database to the hosted Racinage database.

Version `v0.19.0` adds a sync center for opt-in connected messaging. The Windows executable is unsigned, so SmartScreen may show an unknown publisher warning. Check the file against the SHA-256 below before running it.

![Finance Manager running fully offline in Racinage Free](docs/images/racinage-free-finance-manager.png)

![NameGen helping parents discover names offline](docs/images/racinage-free-namegen.png)

![Sync center with one queued message and one message to review](docs/images/racinage-free-connected-messages.jpg)

![The offline family tree with birth positions and an external partner branch](docs/images/racinage-free-family-tree.jpg)

![Manage Persons: search the local family and open each person or show them on the tree](docs/images/racinage-free-manage-persons.jpg)

## Messages > Sync center

Connect your hosted account in Messages. The sync center lists pending messages and attachments on this device, with items needing review first. Use **Sync now** to resume sending, or **Refresh** to check progress without losing what you are typing. A message stays queued until the hosted service confirms delivery.

For each conflict, **Retry** reuses the original request. **Discard** removes just that local copy after confirmation. Resolve any attachment errors before retrying the message. Files still needed by a pending message cannot be discarded as unused.

The queue follows the connected account. Disconnecting keeps unsent items encrypted for that account. Older items with no known account are retained locally and never sent automatically. Family records and the local change history stay on this device.

## Download

- Latest release: [`RacinageFree-v0.19.0.exe`](https://github.com/Fallax-Vision/racinage_free/releases/download/racinage-free-v0.19.0/RacinageFree-v0.19.0.exe) (unsigned)
- Version: `racinage-free-v0.19.0`
- SHA-256: `15e97806deb71d082853cf7e3602dd23c615cd7b8f8ae99da9b84dbeda4853cb` ([checksums.txt](https://github.com/Fallax-Vision/racinage_free/releases/download/racinage-free-v0.19.0/checksums.txt))

## What Is Included

- Borderless native C# WinForms/WebView2 host with one custom app bar.
- Local loopback server and embedded SQLite storage.
- Hosted-style Manage sections without collaboration controls.
- Offline family tree with the hosted Racinage tree front end: up to 2 trees, horizontal and vertical views, pan and zoom, print preview, parents, spouses, partners and children, birth positions, main couple and partner changes, hide, life status, profile photos, a private photo and video gallery, statistics, important dates, and Temporary and Permanent Partial Trees with signed export, copy and paste. Manage Persons lists everyone in the local family with search, grid and list views, read-only details, Show on tree and Add to tree. People from the earlier flat list are migrated unplaced and can be added from there. See `desktop/RacinageFree/tree/VENDORED.md`.
- Private offline Progress analytics with local levels, weekly consistency, badges, and optional static interface accents. See [Progress in Racinage Free](docs/progress.md).
- Optional hosted messaging connection through browser-based device authorization. Password and two-factor authentication are entered only on `racinage.com`.
- Windows DPAPI-protected hosted tokens, an encrypted local message cache, an encrypted ordered offline outbox, resumable file uploads, event-stream recovery, and explicit reconnect conflict reporting.
- First-class Ollama, LM Studio, and custom local OpenAI-compatible setup, model discovery, capability testing, streaming chat, and typed local change previews.
- Strict loopback-only AI endpoints with no cloud fallback. Optional local provider tokens are protected for the current Windows user with DPAPI.
- Preinstalled Finance Manager with offline workspaces, accounts, transactions, budgets, goals, debts, investments, forecasts, reports, circles, imports, exports, and private attachments.
- Installable completely free NameGen companion for parents, with a bundled offline name finder, custom names, favorites, personal ratings and notes, private groups, solo baby projects, and JSON import/export.
- User display currency and manually maintained offline currency rates.
- Bundled Inter variable fonts for consistent offline typography.
- Signed online catalog for reviewed local-compatible plugins, including monthly/yearly pricing and active hosted reductions, with checksum and archive-path verification.
- Sandboxed portable plugin pages with an asynchronous manifest-authorized local bridge and hosted links for optional Pro purchases and entitlements.
- Local Share with Racinage receipts for URI and text payloads, with actions discovered only from signed, installed plugin contracts and a paste/clipboard fallback when Windows package identity is unavailable.
- Kitchen Planner source imports queue traditional structured-data and semantic-page extraction before optional loopback AI. Racinage Free never consumes hosted AI credits.
- Single-file bootstrap executable with payload refresh.
- Racinage icon, screenshot, build script, release manifest, and checksums.

This repository intentionally does not include the hosted Racinage PHP/MySQL web app, production credentials, private uploads, or paid-plan server features.

## Build From Source

Requirements:

- Windows 10 or newer.
- .NET Framework C# compiler, usually available at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.
- NuGet packages in the standard global package folder:
  - `Microsoft.Web.WebView2` `1.0.4022.49`
  - `SQLitePCLRaw.lib.e_sqlite3` `2.1.6`

Build:

```powershell
powershell -ExecutionPolicy Bypass -File desktop\RacinageFree\build\build-racinage-free.ps1 -Development
```

Output:

```text
desktop\RacinageFree\dist\development\RacinageFree-v0.19.0-dev.exe
```

Run the sync checks after the development build. They use an isolated SQLite database with encrypted sample data and simulated server receipts. Node.js checks the generated script syntax.

```powershell
powershell -ExecutionPolicy Bypass -File desktop\RacinageFree\tests\run-connected-sync-checks.ps1
```

Tree checks (golden markup against the hosted PHP renderer, the local tree endpoints, the SQLite migration and a 600-person tree):

```powershell
powershell -ExecutionPolicy Bypass -File desktop\RacinageFree\tests\family-tree\run-family-tree-checks.ps1
```

Development builds are unsigned. For v0.19.0, the owner approved publishing the verified development executable under the release filename. Signed public builds require the protected `RACINAGE_WINDOWS_SIGNTOOL` plus a signing certificate path or thumbprint. The build verifies signatures on both the native host and bootstrapper.

## Local Data

Racinage Free keeps mutable data outside the executable:

```text
%LOCALAPPDATA%\Racinage Free\data
%LOCALAPPDATA%\Racinage Free\media
%LOCALAPPDATA%\Racinage Free\logs
%LOCALAPPDATA%\Racinage Free\webview
%LOCALAPPDATA%\Racinage Free\plugins
%LOCALAPPDATA%\Racinage Free\plugin-cache
%LOCALAPPDATA%\Racinage Free\ai
%LOCALAPPDATA%\Racinage Free\connected
```

Refreshing or rebuilding the same version preserves local data. Portable AI and Progress never synchronize or expose the local SQLite database to hosted Racinage. Connected messaging synchronizes only the hosted conversations and files authorized for the connected account; it never uploads the local family database.

## Repository

Public repo: <https://github.com/Fallax-Vision/racinage_free>

Hosted Racinage and paid-plan features live at <https://racinage.com>.
