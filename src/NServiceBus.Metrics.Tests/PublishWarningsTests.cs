namespace NServiceBus.Metrics.Tests;

using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class PublishWarningsTests
{
    [Test]
    public void Should_find_every_IL_warning()
    {
        var output = string.Join(Environment.NewLine,
            "/src/NServiceBus.Metrics/Foo.cs(57,5): warning IL4000: Return value of method or property 'X' is not a constant value.",
            "/_/src/NServiceBus.Core/EndpointCreator.cs(10,9): Trim analysis warning IL2026: NServiceBus.EndpointCreator.Configure(): Using member 'X' which has 'RequiresUnreferencedCodeAttribute'.",
            "/src/Sample/Program.cs(3,1): AOT analysis warning IL3050: Program.Main(): Using member 'Y' which has 'RequiresDynamicCodeAttribute'.",
            "/src/Sample/Program.cs(4,1): warning CS0618: 'Endpoint' is obsolete.",
            "Build succeeded.");

        Assert.That(PublishWarnings.FindWarnings(output), Has.Length.EqualTo(3)
            .And.Some.Contains("warning IL4000:")
            .And.Some.Contains("warning IL2026:")
            .And.Some.Contains("warning IL3050:"));
    }

    [Test]
    public void Should_only_tolerate_the_core_warnings_fixed_by_core_pull_request_8115()
    {
        var tolerated = string.Join(Environment.NewLine,
            "/_/src/NServiceBus.Core/Pipeline/Incoming/TransportReceiveToPhysicalMessageConnector.cs(195,17): Trim analysis warning IL2057: NServiceBus.TransportReceiveToPhysicalMessageConnector.DeserializeRoutingStrategy(Dictionary<String,String>): Unrecognized value passed to 'System.Type.GetType(String,Boolean)'.",
            "ILLink : Trim analysis warning IL2110: NServiceBus.KeyedServiceCollectionAdapter.UnsafeAccessor.GetImplementationType(ServiceDescriptor): Field 'Microsoft.Extensions.DependencyInjection.ServiceDescriptor._implementationType' is accessed via reflection.");

        Assert.That(PublishWarnings.FindUnexpectedWarnings(tolerated), Is.Empty);

        foreach (var line in new[]
        {
            "/_/src/NServiceBus.Core/EndpointCreator.cs(10,9): Trim analysis warning IL2026: NServiceBus.EndpointCreator.Configure(): X",
            "/_/src/NServiceBus.Metrics/MetricsFeature.cs(1,2): Trim analysis warning IL2057: NServiceBus.Metrics.MetricsFeature.Setup(): X",
            "ILLink : Trim analysis warning IL2057: NServiceBus.MetricsOptions.RegisterObservers(Action`1<ProbeContext>): X",
            "/src/Sample/Program.cs(3,1): Trim analysis warning IL2110: Program.Main(): X"
        })
        {
            Assert.That(PublishWarnings.FindUnexpectedWarnings(tolerated + Environment.NewLine + line), Is.EqualTo(new[] { line }));
        }
    }

    [Test]
    public void Should_attribute_metrics_warnings_with_and_without_source_location()
    {
        var metrics = new[]
        {
            "/_/src/NServiceBus.Metrics/ProbeBuilders/SignalProbeBuilder.cs(19,9): Trim analysis warning IL2026: SignalProbeBuilder.GetProbe(): X",
            @"C:\repo\src\NServiceBus.Metrics\MetricsFeature.cs(1,2): warning IL3050: X",
            "/repo/src/TrimmedEndpoint/bin/NServiceBus.Metrics.dll : warning IL2104: Assembly 'NServiceBus.Metrics' produced trim warnings.",
            "warning IL2026: Assembly 'NServiceBus.Metrics' produced trim warnings.",
            "ILLink : Trim analysis warning IL2026: NServiceBus.Metrics.MetricsFeature.SetupRegisteredObservers.OnStart(IMessageSession,CancellationToken): X",
            "ILC : AOT analysis warning IL3050: NServiceBus.MetricsOptions.RegisterObservers(Action`1<ProbeContext>): X",
            "SignalProbeBuilder.GetProbe(): Trim analysis warning IL2075: X",
            "warning IL2072: Method 'NServiceBus.OnEvent<TEventType>.Invoke(TEventType&)' has a problem."
        };
        var unrelated = new[]
        {
            "/home/runner/work/NServiceBus.Metrics/NServiceBus.Metrics/src/TrimmedEndpoint/Program.cs(1,2): warning IL2026: Program.Main(): Calls NServiceBus.MetricsOptions.RegisterObservers().",
            "/_/src/NServiceBus.Core/Foo.cs(1,2): warning IL2057: NServiceBus.Foo.Bar(): X",
            "/_/src/NServiceBus.Metrics.Tests/Foo.cs(1,2): warning IL2026: X",
            "/_/src/NServiceBus.Metrics/Foo.cs(1,2): warning IL4000: X",
            "ILLink : Trim analysis warning IL2026: ProbeContextFactory.Create(): X"
        };

        Assert.That(PublishWarnings.FindMetricsWarnings(string.Join("\n", metrics.Concat(unrelated))), Is.EquivalentTo(metrics));
    }

    [TestCase("/var/tmp/Sample", "/private/var/tmp/Sample/Generated.g.cs(1,1): warning IL2026: X", "/var/tmp/Other/Generated.g.cs(1,1): warning IL2026: X")]
    [TestCase("/_/src/TrimmedEndpoint", "/_/src/TrimmedEndpoint/Program.cs(2,4): warning IL2026: X", "/_/src/TrimmedEndpointOther/Program.cs(1,1): warning IL2026: X")]
    [TestCase(@"C:\src\Sample", @"C:\src\Sample\obj\generated\Generator.g.cs(2,4): warning IL3050: X", @"C:\src\SampleOther\Program.cs(1,1): warning IL3050: X")]
    public void Should_find_consumer_warnings_including_generated_files(string directory, string expected, string unrelated)
    {
        var output = string.Join("\r\n", expected, expected, unrelated,
            "/src/Other/Program.cs(1,1): warning IL2026: X",
            "warning IL2026: NServiceBus.Foo(): X",
            directory + "/Program.cs(1,1): warning IL4000: X");
        Assert.That(PublishWarnings.FindConsumerWarnings(output, directory, "IL2026", "IL3050"), Is.EqualTo(new[] { expected }));
    }
}
