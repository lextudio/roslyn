// Licensed to the .NET Foundation under one or more agreements.
// The OpenDevelop changes in this file are licensed under the MIT license.

using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.VisualStudio.Debugger.Contracts.HotReload;

// Source-owned replacement for the Hot Reload logging contract that Roslyn's language server calls through the
// service broker. It is written from the call sites in Roslyn (EditAndContinueLogReporter, HotReloadLoggerProxy) and
// not from the closed-source Microsoft.VisualStudio.Debugger.Contracts package, which is under the Visual Studio
// add-on license. The peer of this contract is the OpenDevelop client, which implements the logger service and
// shows the messages in its output window, so the member names below define the wire shape (JSON).

/// <summary>How much detail a hot reload log message carries; hosts filter on it.</summary>
public enum HotReloadVerbosity
{
    Minimal = 0,
    Detailed = 1,
    Diagnostic = 2,
}

/// <summary>Severity of a diagnostic log message.</summary>
public enum HotReloadDiagnosticErrorLevel
{
    Info = 0,
    Warning = 1,
    Error = 2,
}

/// <summary>A log message produced while a hot reload (Edit and Continue) session runs.</summary>
[DataContract]
public readonly struct HotReloadLogMessage
{
    public HotReloadLogMessage(
        HotReloadVerbosity verbosity,
        string message,
        string? projectName = null,
        string? variant = null,
        uint instanceId = 0,
        HotReloadDiagnosticErrorLevel? errorLevel = null,
        string? category = null)
    {
        Verbosity = verbosity;
        Message = message;
        ProjectName = projectName;
        Variant = variant;
        InstanceId = instanceId;
        ErrorLevel = errorLevel;
        Category = category;
    }

    [DataMember(Name = "verbosity")]
    public HotReloadVerbosity Verbosity { get; }

    [DataMember(Name = "message")]
    public string Message { get; }

    [DataMember(Name = "projectName", EmitDefaultValue = false)]
    public string? ProjectName { get; }

    [DataMember(Name = "variant", EmitDefaultValue = false)]
    public string? Variant { get; }

    [DataMember(Name = "instanceId")]
    public uint InstanceId { get; }

    [DataMember(Name = "errorLevel", EmitDefaultValue = false)]
    public HotReloadDiagnosticErrorLevel? ErrorLevel { get; }

    [DataMember(Name = "category", EmitDefaultValue = false)]
    public string? Category { get; }
}

/// <summary>Brokered service implemented by the debugger or IDE client to receive hot reload log messages.</summary>
public interface IHotReloadLogger
{
    ValueTask LogAsync(HotReloadLogMessage message, CancellationToken cancellationToken);
}
