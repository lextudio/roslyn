// Licensed to the .NET Foundation under one or more agreements.
// The OpenDevelop changes in this file are licensed under the MIT license.

using System;
using System.IO;
using System.Threading.Tasks;

namespace Microsoft.VisualStudio.RemoteControl;

/// <summary>
/// Local source-built compatibility surface for hosts that do not distribute
/// Visual Studio Remote Control. The implementation intentionally performs no
/// network requests and always reports that no remote file is available.
/// </summary>
public sealed class RemoteControlClient : IDisposable
{
    public RemoteControlClient(string hostId, string baseUrl, string serverPath, int pollingMinutes)
    {
    }

    public Task<Stream?> ReadFileAsync(BehaviorOnStale behavior)
        => Task.FromResult<Stream?>(null);

    public void Dispose()
    {
    }
}

public enum BehaviorOnStale
{
    ReturnStale,
    ForceDownload,
}
