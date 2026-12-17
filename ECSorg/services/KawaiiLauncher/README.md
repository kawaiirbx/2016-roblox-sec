# Kawaii Launcher

Kawaii Launcher opens `https://kwi.us.ci/index.html` in a Windows WebView2 window. Its browser profile is stored under the current Windows user's Local AppData directory, so site cookies and sign-in state persist when the launcher closes. This is a local browser profile and is not shared between Windows accounts or computers.

Enter a Discord **Application ID** once to enable Rich Presence. The launcher saves this public configuration locally, connects automatically when Discord is running, and retries if Discord starts later. Set the Discord application's name to **Kawaii** in the Discord Developer Portal for the activity to display as playing Kawaii.

The Application ID is public configuration, not a bot token. The optional large-image key must be uploaded as an asset to that Discord application. No `.env` values, Discord tokens, or signing secrets belong in this launcher.

## Build a self-contained Windows executable

Install the .NET 10 SDK and the Microsoft Edge WebView2 Runtime on Windows, then run from this directory:

```powershell
dotnet publish .\KawaiiLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true
```

The single-file executable is written to:

```text
bin\Release\net10.0-windows\win-x64\publish\Kawaii Launcher.exe
```

The executable bundles the app, .NET runtime, and its content without sidecar DLLs or other files. The target Windows machine still needs the Microsoft Edge WebView2 Runtime. The launcher uses a persistent WebView2 profile under the current Windows user's Local AppData, so cookies survive closing and reopening the launcher on that same Windows account. The profile does not roam between computers or Windows accounts.

Enter a Discord Application ID once to enable Rich Presence; the ID is saved locally and presence reconnects automatically while Discord is running. The launcher loads `https://kwi.us.ci/index.html`, so that domain and its tunnel must be reachable.
