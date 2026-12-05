# Desktop subscription URL import

The macOS and Windows WPF applications register the `v2rayn` URL scheme. Subscription imports use
a separate command from the existing internal profile share format:

```text
v2rayn://install-sub?url=<percent-encoded HTTP(S) subscription URL>&name=<percent-encoded display name>
```

Encode each query value exactly once, including the entire nested URL. Existing
`v2rayn://vless/...` and other internal profile shares continue to be handled by
`InnerFmt`; they are not subscription commands.

Both applications queue cold startup activation until the main window and normal
application initialization are ready. macOS also handles running-app protocol
activation. Windows forwards subsequent activation to the existing process using
a pipe named for the executable and current Windows user; it acknowledges queue
acceptance and reports forwarding failure instead of silently discarding the link.
The pipe ACL permits only that user, with a medium integrity label to support a
normal browser launching a link while that user's client is elevated for TUN.
The pipe bounds payload length and times out stalled connections after five seconds.
Pending imports are serialized and identical URLs coalesce while an import is open.
The shared queue holds at most 16 URLs, including an import already in the editor.

An import opens the normal subscription editor. A matching stored URL reuses its
existing group and settings. Saving refreshes the groups and updates only the
selected subscription; cancelling leaves it unchanged. URLs must be absolute
HTTP(S) URLs without embedded user credentials. The display name is optional and
defaults to the subscription host. The activation URI is limited to 16,384 UTF-16
code units before parsing. URL values are not written to activation logs.

Both macOS packaging scripts include `CFBundleURLTypes`. Install or update the
complete application bundle; replacing only the executable will not register the
scheme.

On Windows, launch the new `v2rayN.exe` once from its final location. It registers
`HKCU\Software\Classes\v2rayn` with a quoted executable path and URL argument;
administrator rights are not needed for registration. Launch the app again after
moving it to refresh the path. A subsequent URL launch signals the original window
and forwards the subscription command rather than opening a second configuration
writer. The shared queue accepts links while the original process is still starting.
If an older process is running without a protocol listener, close it and start the
new client before retrying. Cross-account forwarding and a Linux browser protocol
handler are outside this implementation.

Install version 7.25.7 or later before enabling a website import button. The previously published Nowhere v7.25.6 package does not implement
this command. The Avaulon website keeps protocol import disabled by default until
its release URL and per-platform import flags are configured for the new package:
`VITE_V2RAYN_MACOS_IMPORT_ENABLED` and `VITE_V2RAYN_WINDOWS_IMPORT_ENABLED`.

## Validation status

Source implementation, parser and queue regression cases were prepared on 2026-10-30
and applied directly to `/Users/ymingpro/workspace/v2rayN-nw`.

At the user's request, macOS Apple Silicon test build 7.25.8 was compiled and
packaged in `dist/subscription-import-20261030`. Existing 7.25.7 artifacts were
preserved. Set `NOWHERE_MACOS_OUTPUT_DIR` when calling the packaging script to
choose a separate output directory. The default output remains `dist`.

Native publish, ad-hoc signing, deep signature verification, ZIP structure and
executable permissions, bundled core version checks and DMG checksum verification
passed. A read-only mount confirmed version 7.25.8, arm64, the `v2rayn` URL scheme
and valid bundle signature. One existing GlobalHotKeys CS8625 warning remains.
The package is not Apple notarized. That earlier local build did not include automated tests, GUI/protocol interaction,
Windows build, system proxy/TUN changes, GitHub push or release.

The output directory includes `subscription-import-test.html`: after installing
and opening the new app once, open that page in a browser and paste a subscription
URL to exercise protocol import. The page requests app activation; it does not
claim the import succeeded, and it does not store or transmit the URL to a server.

Required release validation:

- Verify the installed bundle's URL registration and signature.
- With the app stopped, import a synthetic HTTPS subscription from a browser.
- Repeat with the app running, hidden and minimized.
- On Windows, inspect the per-user protocol command and confirm a second process
  delivers its link to the original window, including during initial startup.
- Validate normal-browser activation while the same user's client is elevated.
- Confirm bounded forwarding failure when the listener is absent or its queue is full.
- Check saving, cancelling and repeated imports of the same URL.
- Check nested query parameters, percent escapes, spaces and Unicode names.
- Reject invalid commands and non-HTTP(S) URLs without changing saved groups.
- Confirm existing internal profile share import still works.
- Confirm the website's separate Anywhere and v2rayN cards on macOS, and copying
  on a previously released client. No customer subscription tokens belong in
  screenshots, logs or test fixtures.

## 7.25.7 release validation

The release uses `nowhere-v7.25.7` and the existing Windows x64 / macOS arm64
Actions workflow. Both native jobs must pass the parser and queue tests, shared
ServiceLib / WebAPI regression and packaged core tests before release upload.
The macOS ZIP check also verifies the final bundle version and `v2rayn` URL scheme.
Browser activation and subscription editor GUI acceptance remain manual checks;
CI does not fetch real customer subscription URLs.

The release pins Xray 26.11.9 with official SHA-256 digests for both platforms;
the previously pinned 26.10.29 download assets are no longer available (HTTP 404).
