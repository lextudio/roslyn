# OpenDevelop language-server distribution

The `lextudio/roslyn` fork tracks a pinned upstream Roslyn commit and produces a separate, RID-specific language-server package for OpenDevelop. It does not republish the upstream `roslyn-language-server` package identity.

## Compatibility shims

The OpenDevelop distribution must not carry Microsoft Visual Studio telemetry or remote-control binaries. To preserve the existing Roslyn and Razor source call sites and minimise future upstream merge conflicts, the fork builds source-owned compatibility assemblies with the same assembly identities:

- `Microsoft.VisualStudio.Telemetry` retains the API surface used by the language server but performs no persistence, network I/O, telemetry upload, or crash-dump collection.
- `Microsoft.VisualStudio.RemoteControl` retains the file-download API used by shared Roslyn code but never contacts a remote endpoint and always reports no file.
- `Microsoft.ServiceHub.Client` provides only `HubClient`, the diagnostic `TraceSource` holder that Roslyn's test-discovery contracts reference. Service-broker proxies such as `ServiceBrokerClient` come from the MIT `Microsoft.ServiceHub.Framework` package, not from this shim. The upstream NuGet package carries Visual Studio Add-on license terms, so it must not be included in the payload.
- `Microsoft.VisualStudio.Debugger.Contracts` retains only the Hot Reload logging contract (`IHotReloadLogger`, `HotReloadLogMessage` and its enums) that the language server calls through the service broker. It is written from Roslyn's call sites, not from the closed-source package (Visual Studio add-on license, as is `Microsoft.VisualStudio.RpcContracts`). The peer is the OpenDevelop client, which implements the `HotReloadLogger` brokered service (JSON-RPC, UTF-8, HTTP-like headers) and shows the messages in its output window; the member names of the shim define that wire shape. The VS-only Edit and Continue services of that package are not part of the language-server closure; OpenDevelop applies deltas itself through SharpDbg.

The compatibility projects live under `src/LanguageServer/`. They replace the NuGet packages in every language-server transit path only when the build is invoked with `-p:OpenDevelopLanguageServerBuild=true` (restore and build/pack must both pass it). Without that property the shared projects keep the upstream packages, because they are also consumed by the Visual Studio and EditorFeatures builds, which need the real same-identity assemblies and types the shims do not carry. Do not replace them with packages in the OpenDevelop payload.

## Release gate

Release one package per RID. The workflow sets the base `PackageId` to `LeXtudio.Roslyn.LanguageServer`; packing with `--runtime <rid>` makes the .NET tool packer publish `LeXtudio.Roslyn.LanguageServer.<rid>` (for example `LeXtudio.Roslyn.LanguageServer.osx-arm64`), each with the same immutable version derived from the pinned upstream build. The workflow fails unless the output is exactly that one `.nupkg`, names its artifact with the RID, and audits that file. Before publishing, run `eng/VerifyOpenDevelopLanguageServerPackage.ps1`. The verifier compares all four compatibility assemblies inside the `.nupkg` with the locally built source assemblies.

`Microsoft.ServiceHub.Framework` remains an upstream MIT package from [`microsoft/vs-servicehub`](https://github.com/microsoft/vs-servicehub). A package must not be published until every other dependency in its runtime closure has an auditable open-source provenance. Update this document and the verifier when a replacement is added.

The verifier also fails when the package carries any `Microsoft.VisualStudio.*` or `Microsoft.ServiceHub.*` assembly outside its open-source allow-list, and it compares against the publish output (`artifacts/LanguageServer/<config>/<tfm>/<rid>/`), because publishing rewrites assembly bytes.
