// Licensed to the .NET Foundation under one or more agreements.
// The OpenDevelop changes in this file are licensed under the MIT license.

using System;
using System.Diagnostics;

namespace Microsoft.ServiceHub.Client;

/// <summary>
/// Source-built compatibility surface for the ServiceHub client package. It
/// provides only <see cref="HubClient"/>, a diagnostic <see cref="TraceSource"/>
/// holder. Roslyn's service-broker proxies (ServiceBrokerClient and friends) come
/// from the MIT-licensed Microsoft.ServiceHub.Framework assembly, not from here.
/// </summary>
public sealed class HubClient : IDisposable
{
    public HubClient(string serviceName)
    {
        Logger = new TraceSource(serviceName);
    }

    public TraceSource Logger { get; }

    public void Dispose()
    {
        Logger.Close();
    }
}
