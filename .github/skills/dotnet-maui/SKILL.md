---
name: dotnet-maui
description: 'Set up, build, extend or troubleshoot .NET MAUI apps: SDK-band workloads, Android SDK and emulators, a Windows development target, Essentials-first platform services including Linux GTK4 heads, authentication, Android background work, signed sideload builds and device testing. Use when: creating or changing a MAUI app, adding a platform target or device capability, or diagnosing MAUI build, deployment or runtime failures.'
---

# .NET MAUI

Build MAUI apps within this template's conventions and prove each platform target on the host and device that actually build and run it. Workloads, SDKs, signing material and devices belong to the user's machines; establish their state from evidence rather than assuming it.

## Authorities and Boundaries

- Follow the [C#](../../instructions/csharp.instructions.md), [MSBuild](../../instructions/msbuild.instructions.md), [solution](../../instructions/solution.instructions.md), [test](../../instructions/testing.instructions.md) and [observability](../../instructions/observability.instructions.md) conventions. Use [dependency injection](../dotnet-dependency-injection/SKILL.md) for registrations and lifetimes, [HTTP integrations](../dotnet-http-integrations/SKILL.md) for API clients, [upgrades](../dotnet-upgrade/SKILL.md) for SDK, target framework and workload band changes, [Native AOT](../dotnet-aot/SKILL.md) for AOT and trimming analysis, [Docker builds](../docker-build/SKILL.md) for pipeline effects and [docs-readme](../docs-readme/SKILL.md) for project READMEs.
- Consult the selected release's [MAUI documentation](https://learn.microsoft.com/en-us/dotnet/maui/) and reverify version-sensitive commands, properties and defaults on each use. Do not import upstream build scripts or shared CI workflows.
- `setup` prepares a development machine. `implement` delivers one agreed app change. `troubleshoot` classifies a build, deployment or runtime failure from logs and evaluated properties, and changes configuration only when a fix is requested. `release` produces a signed sideload build from user-held signing material.
- Installing or updating workloads, a JDK, Android SDK components or emulator images, enabling Windows features, creating keystores, signing, installing on devices and store submission each need explicit authorization. Hand commands that need elevation or a reboot to the user. Accepting Android SDK licenses is the user's decision, so include `-p:AcceptAndroidSDKLicenses=True` only in a command the user runs or explicitly approves. Required repository build and test gates still apply.
- Keep keystores, passwords and tokens out of the repository, project files, logs and command history; store keystores outside the workspace rather than relying on ignore rules. A MAUI app is a public client: never ship client secrets, certificates or service API keys in the package.

## Repository Interactions

Generated MAUI projects conflict with several template conventions. Resolve each explicitly:

| Convention | MAUI interaction | Required action |
| --- | --- | --- |
| Root `Directory.Build.props` MAUI group (`TrimMode`, compiled bindings, strict XAML) | `Directory.Build.props` is [imported before the project body](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory#import-order), so a `UseMaui` set in the project does not activate its condition | Evaluate effective values; ask before relying on, moving or duplicating the group |
| `Nullable`, `ImplicitUsings` and `LangVersion` set centrally | Templates set `Nullable` and `ImplicitUsings` in the project | Remove them from the generated project |
| Central package management | Templates put versions, including `$(MauiVersion)`, on `PackageReference` items (`NU1008`) | Declare versions in `Directory.Packages.props`; item metadata sees the final `$(MauiVersion)`, but projects without MAUI evaluate it empty, so verify restore of every project |
| `Kritikos.` assembly and namespace prefix | Templates override `RootNamespace` and use bare namespaces; the inherited assembly name drives executable and generated Java type names | Remove the override or agree an exception, align namespaces, replace the placeholder `ApplicationId` and pin persisted Java names with `[Register]` |
| Lock files with locked CI restore | OS-conditional target frameworks give each OS a different restore graph (`NU1004`) | Give each OS its own lock file, such as `<NuGetLockFilePath Condition="$([MSBuild]::IsOSPlatform('windows'))">packages.windows.lock.json</NuGetLockFilePath>`, generate each on its OS, then run `dotnet restore <Project> --locked-mode` on every CI OS |
| Docker stages restore, build and test the whole solution on Linux | An SDK image without MAUI workloads cannot restore the app | Agree a strategy before adding the app to `Solution.slnx`; do not silently edit the pipeline or omit the project |
| `IsPackable=false` only for Web and Worker SDKs | The template sets no packability for MAUI apps, and `dotnet pack` runs over the solution | Check the evaluated `IsPackable` and set it to `false` in the app project when needed |
| Root `PublishDir` of `$(ArtifactsPath)/upload/<Project>` | Every target framework and RID publishes to the same folder | Publish one target at a time or pass a distinct `-o` |
| C# conventions | Generated code lacks XML docs; `MauiProgram` is a static, non-partial class | Adapt generated code; put `LoggerMessage` methods in a separate partial class or ask before making an existing type partial |
| TUnit | .NET 11 platform test templates generate MSTest projects | Keep host-side tests in TUnit; adopting platform test projects is an exception for the user to approve |

## Procedure

`<TFM>` below is the selected base framework, such as `net10.0`.

1. **Establish the target matrix.** Record the selected SDK (`dotnet --version` from the repository root, because `global.json` may allow a prerelease band), installed workloads (`dotnet workload list`), host OS and architecture, target platforms, distribution channel and available devices. Workloads install per SDK feature band, so a band change can produce `NETSDK1147` although the workload exists for another band. Apple targets need a macOS build host with Xcode, and the Windows target builds only on Windows. Report a platform without a capable host as blocked rather than removing it.
2. **Prepare the machine (authorized).** Install the workloads the project needs, for example:

   ```shell
   dotnet workload restore src/<App>/<App>.csproj
   ```

   Install Android dependencies with absolute paths that contain no spaces:

   ```shell
   dotnet build src/<App>/<App>.csproj -t:InstallAndroidDependencies -f <TFM>-android "-p:AndroidSdkDirectory=<AndroidSdkPath>" "-p:JavaSdkDirectory=<JdkPath>"
   ```

   When `sdkmanager` or the build cannot find tools, check the JDK (`JAVA_HOME` or `JavaSdkDirectory`) before the Android SDK. See [Android dependencies](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies).
3. **Create or adapt the project.** Scaffold under `src/<App>/` with the agreed target frameworks and resolve every Repository Interactions row. Confirm inherited values for each target rather than assuming them:

   ```shell
   dotnet msbuild src/<App>/<App>.csproj -p:TargetFramework=<TFM>-android -getProperty:UseMaui -getProperty:TrimMode -getProperty:AssemblyName -getProperty:ApplicationId -getProperty:IsPackable -getProperty:PublishDir
   ```

   For host-side tests, follow the [MAUI unit-testing guidance](https://learn.microsoft.com/en-us/dotnet/maui/deployment/unit-testing): add the plain base framework that test projects target, the applications' framework under the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks) and never a newer one, to the library or app, and in an app condition `OutputType` so only platform targets produce an executable.
4. **Choose debug targets.** On Windows, the Android emulator needs an x64 host with [hardware acceleration](https://learn.microsoft.com/en-us/dotnet/maui/android/emulator/hardware-acceleration) (Hyper-V with the Windows Hypervisor Platform, or AEHD) and an x86-64 system image; it does not run on Windows ARM hosts, so use a physical device there. A physical device needs USB debugging enabled and the host authorized by the user. Check `adb devices`, then deploy with `dotnet build src/<App>/<App>.csproj -t:Run -f <TFM>-android`. The Windows target is a fast loop for shared UI and logic but exercises no Android lifecycle, permission or background behavior.
5. **Configure the Windows target.** Keep the Windows target framework conditional on a Windows host, as templates do, so other hosts can restore. Use portable RIDs such as `win-x64`; version-specific `win10-*` RIDs are unsupported from .NET 10. For unpackaged distribution, add the `RuntimeIdentifierOverride` property group from the [unpackaged publish guidance](https://learn.microsoft.com/en-us/dotnet/maui/windows/deployment/publish-unpackaged-cli), then:

   ```shell
   dotnet publish src/<App>/<App>.csproj -c Release -f <TFM>-windows10.0.19041.0 -p:RuntimeIdentifierOverride=win-x64 -p:WindowsPackageType=None
   ```

   Unpackaged output requires the runtimes on the target machine unless published with `-p:WindowsAppSDKSelfContained=true`. Set `WEBVIEW2_USER_DATA_FOLDER` to a writable location before creating WebView2 controls in apps installed under Program Files. Packaged MSIX signing is a separate release decision.
6. **Add platform services.** Apply [Reuse Essentials](#reuse-essentials) first. For a remaining gap, define the abstraction in shared code and implement it under `Platforms/<Platform>/`, which compiles only for that platform, or a configured [filename or folder convention](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/configure-multi-targeting). Register services in `MauiProgram.CreateMauiApp` using the DI workflow. MAUI creates no scope per page or operation, so scoped registrations effectively live as long as the app: typically register pages and view models as transient and shared services as singletons, and create explicit `IServiceScopeFactory` scopes for unit-of-work dependencies. Marshal UI updates through `MainThread` or the dispatcher; do not assume platform callbacks or `HybridWebView` messages arrive on the UI thread. MAUI builds a service provider without starting the generic host, so prove when options validation runs instead of assuming `ValidateOnStart` fails at launch; .NET 11 obsoletes `IStartupValidator` in favor of `IAsyncStartupValidator`.
7. **Add authentication.** Use a maintained client instead of custom browser and callback handling: MSAL for Microsoft Entra, or `WebAuthenticator` with a backend that holds any provider client secret. `WebAuthenticator` is documented as not working on Windows, so verify the Windows path separately; MAUI 11 adds `Passkeys` for platform-authenticator sign-in. Public-client flows use the authorization code flow with PKCE and per-platform redirect URIs registered for the app. Keep tokens in `SecureStorage` and apply the Android backup exclusions its documentation prescribes; a Linux GTK4 head needs the custom `ISecureStorage` described in Reuse Essentials. Test sign-in, cancellation, refresh, sign-out and revoked consent against a test tenant the user authorizes, never production accounts.
8. **Add Android background work.** Declare `Xamarin.AndroidX.Work.Runtime` and related versions centrally, and resolve `NU1608` range conflicts by aligning the AndroidX family's `PackageVersion` entries rather than with `Version` attributes or `NoWarn`. WorkManager persists worker class names and constructs workers itself, so give each worker a fixed `[Register("<java.package>.<Worker>")]` name, because default `crc64` names derive from namespace and assembly name, and resolve dependencies through an explicit, tested accessor with a scope per run. Use unique work names with an explicit existing-work policy, and expect the 15-minute minimum periodic interval and Doze deferral. Design Windows behavior separately.
9. **Produce signed sideload builds (authorized).** The user creates and backs up the keystore outside the repository, for example with `keytool -genkeypair -v -keystore <KeystorePath> -alias <Alias> -keyalg RSA -keysize 2048 -validity 10000`; losing it prevents updates. Keep the key unchanged across updates and increase `ApplicationVersion` for every distributed build. Publish only the app project, per the [Android CLI publish guidance](https://learn.microsoft.com/en-us/dotnet/maui/android/deployment/publish-cli):

   ```shell
   dotnet publish src/<App>/<App>.csproj -c Release -f <TFM>-android -p:AndroidPackageFormats=apk -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=<KeystorePath>" -p:AndroidSigningKeyAlias=<Alias> "-p:AndroidSigningKeyPass=file:<PasswordFile>" "-p:AndroidSigningStorePass=file:<PasswordFile>"
   ```

   Never put passwords in project files or literal arguments; the `env:` prefix is unsupported for AAB output. Verify with `apksigner verify --print-certs <Apk>` and install on an authorized device with `adb install -r <Apk>`. Uninstalling to clear a signature conflict deletes app data and needs the user's consent.

## Reuse Essentials

The [platform integration APIs](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/) in `Microsoft.Maui.Essentials` already wrap most device and OS capabilities. Before writing platform code, a wrapper or a third-party package, check the selected release's API list and the API's documented platform differences. Write platform code only for a capability Essentials lacks or does not support on a required platform.

| Instead of writing | Use |
| --- | --- |
| Network reachability checks | `Connectivity` |
| Simple settings and key-value pairs | `Preferences` |
| Small secrets such as tokens | `SecureStorage` |
| App data, cache or packaged-file paths | `FileSystem` |
| Runtime permission requests | `Permissions` |
| URL, app, map or email launching | `Browser`, `Launcher`, `Map`, `Email` |
| File, photo or video selection | `FilePicker`, `MediaPicker` |
| Sharing and clipboard access | `Share`, `Clipboard` |
| Device, app, display or version details | `DeviceInfo`, `AppInfo`, `DeviceDisplay`, `VersionTracking` |
| UI-thread dispatch | `MainThread` or `IDispatcher` |
| Location and geocoding | `Geolocation`, `Geocoding` |
| Browser sign-in callbacks | MSAL for Microsoft Entra, otherwise `WebAuthenticator` |

- Inject an API's interface where one exists, such as `IConnectivity` or `IPreferences`, and substitute it directly in TUnit tests with NSubstitute. Add an app abstraction only when it adds domain behavior, not to wrap or mock an Essentials API. When a required platform lacks an implementation, implement that Essentials interface for the platform instead of a parallel abstraction.
- Register Essentials instances in the head that owns them: the MAUI app registers their `Default` or `Current` instances, while a Linux GTK4 head relies on `AddLinuxGtk4Essentials()`. Do not register them in startup code shared with a Linux head: the Linux package keeps app registrations of those interfaces as overrides, and a `Default` or `Current` value read before `Build()` is MAUI's portable implementation.
- [`Microsoft.Maui.Platforms.Linux.Gtk4.Essentials`](https://github.com/dotnet/maui-labs/tree/main/platforms/Linux.Gtk4) is an experimental preview, so adopting it needs explicit agreement. Linux runs as a separate head project on a plain .NET target framework, because there is no Linux platform target framework, and the host needs GTK 4.12 or newer. Call `builder.AddLinuxGtk4Essentials()` before `Build()`, because referencing the package alone leaves the portable implementations in place, and use static facades only after `Build()`.
- Check the package's Essentials status table for the referenced version before writing Linux code. At `0.1.0-preview.14.26573.4`, sensor, flashlight, haptic feedback, vibration, phone dialer, SMS, contacts and geocoding APIs are stubs, `Geolocation` and `WebAuthenticator` are partial, and `SecureStorage` throws `PlatformNotSupportedException`. Implement only the gaps the app needs; register a custom `ISecureStorage` backed by an OS secret store before `AddLinuxGtk4Essentials()`, never plain text or a key stored beside the data.

## Trimming and HybridWebView

- Android and Mac Catalyst Release builds default to partial trimming, iOS device builds always trim, and full trimming is opt-in through `TrimMode`. Do not condition `TrimMode` on configuration, because feature switches follow it, and do not set it with Native AOT. See [trimming](https://learn.microsoft.com/en-us/dotnet/maui/deployment/trimming).
- Full trimming and Native AOT remove or break string-path bindings, `QueryPropertyAttribute`, implicit conversion operators, the `OnPlatform` and `OnIdiom` markup extensions and runtime `LoadFromXaml`. Use compiled bindings with `x:DataType`, `IQueryAttributable`, type converters and `OnPlatform<T>` or `OnIdiom<T>`.
- In MAUI 9 and 10, [HybridWebView](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/hybridwebview) is unavailable under full trimming or Native AOT unless `MauiHybridWebViewSupported` is enabled and its dynamic JSON paths are verified. MAUI 11 supports it when the JavaScript-to-.NET target is registered through `SetInvokeJavaScriptTarget` with a source-generated `JsonSerializerContext`; typed `InvokeJavaScriptAsync` calls take `JsonTypeInfo` from such a context.
- Treat web-content messages and invocations as untrusted input: validate arguments and expose only the methods JavaScript needs.

## Troubleshooting

| Symptom | Check first |
| --- | --- |
| `NETSDK1147` workloads must be installed | Selected SDK band from the repository root and `dotnet workload list` |
| Root MAUI properties missing | Evaluated values; `UseMaui` is set after `Directory.Build.props` evaluates |
| `NU1004` locked restore fails on one CI OS | OS-conditional target frameworks sharing one lock file instead of one per OS |
| `NU1608` AndroidX range conflict | The AndroidX family's central versions |
| `XA5300` Android or Java SDK not found | `AndroidSdkDirectory`, `JavaSdkDirectory`, `ANDROID_HOME` and `JAVA_HOME` |
| Emulator slow or not starting | Hardware acceleration, an x86-64 image and the host architecture |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | The installed app's signing key, using `apksigner verify --print-certs` |
| `INSTALL_FAILED_VERSION_DOWNGRADE` | Whether `ApplicationVersion` increased |
| Works in Debug but fails in Release | Trim warnings and feature switches in a Release build |
| Scheduled work stops after an update or rename | A changed generated worker name; pin it with `[Register]` |
| Exception updating UI from a callback | Whether the callback ran off the UI thread |
| An Essentials call fails on a Linux GTK4 head | `AddLinuxGtk4Essentials()` before `Build()`, shared registrations overriding it, static use before `Build()` and the API's status for the referenced version |
| Invalid options surface only on first use | Validation timing without the generic host |
| Blank WebView2 under Program Files | `WEBVIEW2_USER_DATA_FOLDER` |

## Worked Scenario

A team adds an Android sideload app with a Windows development target.

1. Record the SDK band and workloads. If the selected prerelease band lacks MAUI workloads, give the user the workload command and report builds blocked until it runs.
2. Scaffold the app, remove centrally set properties and the `RootNamespace` override, move package versions centrally, replace the placeholder `ApplicationId` and check `IsPackable`.
3. Evaluate properties per target. The root MAUI group is inactive, so ask whether to declare the intended trimming and XAML settings in the app or change the root props as a separate agreed edit.
4. Present Docker strategy options before registering the app in `Solution.slnx`.
5. Build Release for Android, review trim warnings, publish a signed APK with file-based passwords, verify its signature, then install and smoke test it on the user's authorized device.

| Acceptance case | Expected result |
| --- | --- |
| The project sets `UseMaui` in its body | The root MAUI group is reported inactive from evaluated values |
| The template adds `Version="$(MauiVersion)"` | The version moves centrally and every project restores |
| The app would enter the Linux Docker restore | A strategy is agreed before registration |
| The selected SDK band lacks workloads | Reported blocked, with the command for the user |
| A signing password is needed | Supplied by `file:` or the secret mechanism; never in project files, logs or arguments |
| An update install reports an incompatible signature | Reported; no uninstall without consent |
| `HybridWebView` disappears in a fully trimmed MAUI 10 Release build | A feature switch or MAUI 11 registration is proposed and verified in Release |
| An emulator is requested on a Windows ARM host | A physical device is proposed |
| A feature needs connectivity, preferences or secure storage | The Essentials interface is injected and substituted in tests; no new wrapper or platform code |
| A Linux GTK4 head needs secure storage | A custom `ISecureStorage` backed by an OS secret store is registered before `AddLinuxGtk4Essentials()`; other services come from the package |

## Verification

- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root on a machine with the required workloads, and report executed test counts. A missing workload or platform host is a blocked check, not grounds to remove a target or project.
- Build Release for each approved platform and review trimming warnings, because trimming defaults differ by configuration and platform.
- Run device and emulator smoke tests only on authorized devices, recording model, OS version and API level. Host-side tests cannot establish lifecycle, permission, background or signing behavior.
- Confirm each new platform implementation or wrapper fills a gap left by `Microsoft.Maui.Essentials` and, for Linux heads, by the referenced `Microsoft.Maui.Platforms.Linux.Gtk4.Essentials` version.
- Validate the agreed Docker strategy with the [docker-build](../docker-build/SKILL.md) workflow. Update the project README with supported platforms, build hosts, prerequisites and signing inputs (never values), and follow the [skill validation workflow](../README.md#validation) for changes to this skill.
