// Licensed to the .NET Foundation under one or more agreements.
// The OpenDevelop changes in this file are licensed under the MIT license.

using System;
using System.Collections.Generic;

namespace Microsoft.VisualStudio.Telemetry
{

/// <summary>
/// Source-built, local compatibility surface for hosts that must not distribute
/// the Visual Studio telemetry implementation. It intentionally performs no I/O
/// and does not send, persist, or upload telemetry.
/// </summary>
public sealed class TelemetrySession : IDisposable
{
    private readonly Dictionary<string, object?> _commonProperties = new(StringComparer.Ordinal);

    public TelemetrySession(string settings)
    {
        SessionId = ExtractSessionId(settings) ?? Guid.NewGuid().ToString();
    }

    public string SessionId { get; }
    public bool IsDisposed { get; private set; }
    public bool IsOptedIn { get; set; }
    public bool IsUserMicrosoftInternal => false;

    public bool TryAddCommonProperty(string key, object? value)
    {
        if (IsDisposed || _commonProperties.ContainsKey(key))
        {
            return false;
        }

        _commonProperties.Add(key, value);
        return true;
    }

    public bool TryGetCommonPropertyValue(string key, out object? value)
        => _commonProperties.TryGetValue(key, out value);

    public void Start()
    {
    }

    public string SerializeSettings()
        => "{}";

    public void RegisterForReliabilityEvent()
    {
    }

    public void PostEvent(TelemetryEvent telemetryEvent)
    {
    }

    public void PostMetricEvent(Metrics.Events.TelemetryMetricEvent metricEvent)
    {
    }

    public TelemetryScope<OperationEvent> StartOperation(string eventName)
        => new(new OperationEvent(eventName));

    public TelemetryScope<UserTaskEvent> StartUserTask(string eventName)
        => new(new UserTaskEvent(eventName));

    public void Dispose()
    {
        IsDisposed = true;
    }

    private static string? ExtractSessionId(string settings)
    {
        const string marker = "\"Id\":\"";
        var start = settings.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += marker.Length;
        var end = settings.IndexOf('"', start);
        return end < 0 ? null : settings.Substring(start, end - start);
    }
}

public static class TelemetryService
{
    public static TelemetrySession DefaultSession { get; } = new("{}");

    public static void SetDefaultSession(TelemetrySession session)
    {
    }
}

public enum TelemetrySeverity
{
    Normal,
    Low,
    High,
}

public class TelemetryEvent
{
    public TelemetryEvent(string name, TelemetrySeverity severity = TelemetrySeverity.Normal)
    {
        Name = name;
        Severity = severity;
    }

    public string Name { get; }
    public TelemetrySeverity Severity { get; }
    public IDictionary<string, object?> Properties { get; } = new Dictionary<string, object?>();
}

public sealed class TelemetryComplexProperty
{
    public TelemetryComplexProperty(object? value)
    {
        Value = value;
    }

    public object? Value { get; }
}

public sealed class TelemetryPiiProperty
{
    public TelemetryPiiProperty(object? value)
    {
        Value = value;
    }

    public object? Value { get; }
}

public enum TelemetryResult
{
    Success,
    UserCancel,
}

public class OperationEvent : TelemetryEvent
{
    public OperationEvent(string name) : base(name)
    {
    }
}

public sealed class UserTaskEvent : TelemetryEvent
{
    public UserTaskEvent(string name) : base(name)
    {
    }
}

public sealed class TelemetryScope<T>
    where T : TelemetryEvent
{
    public TelemetryScope(T endEvent)
    {
        EndEvent = endEvent;
    }

    public T EndEvent { get; }

    public void End(TelemetryResult result)
    {
    }
}

public enum FaultSeverity
{
    Uncategorized,
    Diagnostic,
    General,
    Critical,
}

public interface IFaultUtility
{
    void AddErrorInformation(string? information);
    void AddProcessDump(int processId);
    void AddFile(string path);
    string GetBucketParameter(int index);
    void SetBucketParameter(int index, string? value);
}

public class FaultEvent : TelemetryEvent, IFaultUtility
{
    public FaultEvent(string eventName, string description, FaultSeverity severity, Exception exceptionObject, Func<IFaultUtility, int>? gatherEventDetails)
        : base(eventName, TelemetrySeverity.High)
    {
        Description = description;
        ExceptionObject = exceptionObject;
        gatherEventDetails?.Invoke(this);
    }

    public string Description { get; }
    public Exception ExceptionObject { get; }
    public bool IsIncludedInWatsonSample => false;

    public void SetFailureParameters(string? failureParameter1, string? failureParameter2)
    {
    }

    public void AddErrorInformation(string? information)
    {
    }

    public void AddProcessDump(int processId)
    {
    }

    public void AddFile(string path)
    {
    }

    public string GetBucketParameter(int index)
        => string.Empty;

    public void SetBucketParameter(int index, string? value)
    {
    }
}

}

namespace Microsoft.VisualStudio.Telemetry.Metrics
{

public interface IInstrument
{
}

public interface IHistogram<T> : IInstrument
    where T : struct
{
    void Record(T value);
}

public interface ICounter<T> : IInstrument
    where T : struct
{
    void Add(T value);
}

public interface IMeter
{
    ICounter<T> CreateCounter<T>(string name)
        where T : struct;

    IHistogram<T> CreateHistogram<T>(string name, HistogramConfiguration? configuration = null)
        where T : struct;
}

public sealed class HistogramConfiguration
{
    public HistogramConfiguration(double[] bucketBoundaries)
    {
    }
}

public sealed class VSTelemetryMeterProvider
{
    public IMeter CreateMeter(string name, string? version = null)
        => new NoOpMeter();

    private sealed class NoOpMeter : IMeter
    {
        public ICounter<T> CreateCounter<T>(string name)
            where T : struct
            => new NoOpCounter<T>();

        public IHistogram<T> CreateHistogram<T>(string name, HistogramConfiguration? configuration = null)
            where T : struct
            => new NoOpHistogram<T>();
    }

    private sealed class NoOpHistogram<T> : IHistogram<T>
        where T : struct
    {
        public void Record(T value)
        {
        }
    }

    private sealed class NoOpCounter<T> : ICounter<T>
        where T : struct
    {
        public void Add(T value)
        {
        }
    }
}

}

namespace Microsoft.VisualStudio.Telemetry.Metrics.Events
{

using Microsoft.VisualStudio.Telemetry.Metrics;

public class TelemetryMetricEvent
{
    public TelemetryMetricEvent(TelemetryEvent telemetryEvent, IInstrument instrument)
    {
        TelemetryEvent = telemetryEvent;
        Instrument = instrument;
    }

    // Not part of the public surface: the real type does not expose them, and Razor's TelemetryInstrumentEvent declares its own
    // public Event and Instrument, which a public member here would hide (CS0108, an error in CI).
    internal TelemetryEvent TelemetryEvent { get; }
    internal IInstrument Instrument { get; }
}

public sealed class TelemetryCounterEvent<T> : TelemetryMetricEvent
    where T : struct
{
    public TelemetryCounterEvent(TelemetryEvent telemetryEvent, ICounter<T> counter)
        : base(telemetryEvent, counter)
    {
    }
}

public sealed class TelemetryHistogramEvent<T> : TelemetryMetricEvent
    where T : struct
{
    public TelemetryHistogramEvent(TelemetryEvent telemetryEvent, IHistogram<T> histogram)
        : base(telemetryEvent, histogram)
    {
    }
}

}
