#nullable enable

namespace NServiceBus.Metrics.Tests;

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

static partial class PublishWarnings
{
    public static void AssertNoWarnings(string output) =>
        Assert.That(FindUnexpectedWarnings(output), Is.Empty, "The publish emitted IL warnings.");

    public static string[] FindUnexpectedWarnings(string output) =>
        [.. FindWarnings(output).Where(line => !IsCoreWarningFixedByCorePullRequest8115(line))];

    public static string[] FindWarnings(string output) => [.. Lines(output).Where(line => WarningCode().IsMatch(line)).Distinct()];

    public static void AssertNoMetricsWarnings(string output) =>
        Assert.That(FindMetricsWarnings(output), Is.Empty, "NServiceBus.Metrics emitted trim or Native AOT warnings.");

    public static string[] FindMetricsWarnings(string output) => [.. FindWarnings(output).Where(IsMetricsWarning)];

    public static string[] FindConsumerWarnings(string output, string projectDirectory, params string[] warningCodes)
    {
        var comparison = projectDirectory.Contains('\\')
            ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var directory = NormalizePath(projectDirectory).TrimEnd('/') + "/";
        return [.. Lines(output).Where(line =>
        {
            var file = WarningFilePath().Match(line);
            var warning = WarningCode().Match(line);
            return file.Success && warning.Success && warningCodes.Contains(warning.Groups["code"].Value, StringComparer.OrdinalIgnoreCase)
                && NormalizePath(file.Groups["path"].Value).StartsWith(directory, comparison);
        }).Distinct()];
    }

    // Remove when the referenced Core alpha contains https://github.com/Particular/NServiceBus/pull/8115.
    static bool IsCoreWarningFixedByCorePullRequest8115(string line) =>
        CoreWarning().IsMatch(line) && !IsMetricsWarning(line)
        && WarningCode().Match(line).Groups["code"].Value.ToUpperInvariant() is "IL2057" or "IL2110";

    static bool IsMetricsWarning(string line)
    {
        if (!TrimOrAotWarningCode().IsMatch(line))
        {
            return false;
        }

        if (MetricsAssemblyWarning().IsMatch(line))
        {
            return true;
        }

        var member = WarningMember().Match(line);
        return member.Success && MetricsTypeNames.Any(typeName =>
            StartsWithType(member.Groups["origin"].Value, typeName) || StartsWithType(member.Groups["member"].Value, typeName));
    }

    static bool StartsWithType(string text, string typeName) =>
        text.StartsWith(typeName, StringComparison.Ordinal)
        && (text.Length == typeName.Length || !(char.IsLetterOrDigit(text[typeName.Length]) || text[typeName.Length] == '_'));

    static string[] Lines(string output) => output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    // On macOS the compiler can resolve the /var symlink in a temporary project path.
    static string NormalizePath(string path) =>
        path.StartsWith("/private/var/", StringComparison.Ordinal) ? path["/private".Length..] : path.Replace('\\', '/');

    // ILLink reports a member without a source location by its type name, and most NServiceBus.Metrics types are outside the NServiceBus.Metrics namespace.
    static readonly string[] MetricsTypeNames = [.. typeof(MetricsFeature).Assembly.GetTypes()
        .Where(type => !type.IsNested && !type.IsDefined(typeof(CompilerGeneratedAttribute), false))
        .Select(type => type.FullName!.Split('`')[0])];

    [GeneratedRegex(@"warning (?<code>IL\d{4}):", RegexOptions.IgnoreCase)]
    private static partial Regex WarningCode();

    [GeneratedRegex(@"warning\s+IL[23]\d{3}:", RegexOptions.IgnoreCase)]
    private static partial Regex TrimOrAotWarningCode();

    [GeneratedRegex(@"^\s*(?<path>.+?)\(\d+(,\d+)*\): ")]
    private static partial Regex WarningFilePath();

    [GeneratedRegex(@"^\s*(?:(?<origin>.*?)\s*:\s*)?(?:(?:Trim|AOT)\s+analysis\s+)?warning\s+IL\d{4}:\s*(?:(?:Method|Field|Type)\s+'?)?(?<member>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex WarningMember();

    // Checkouts and CI runners use NServiceBus.Metrics as the repository folder name, so a source path must include src.
    [GeneratedRegex(@"(?:\bsrc[/\\]NServiceBus\.Metrics[/\\]|\bNServiceBus\.Metrics\.dll\b).*?warning\s+IL\d{4}:|warning\s+IL\d{4}:.*Assembly\s+'NServiceBus\.Metrics'", RegexOptions.IgnoreCase)]
    private static partial Regex MetricsAssemblyWarning();

    // ILLink can report a Core member without a source location or attribute it to a source package.
    [GeneratedRegex("""
        (?:
            (?:\bNServiceBus\.Core(?:[/\\]|\.dll\b)|fastexpressioncompiler\.internal\.src|particular\.licensing\.sources)
            .*? warning\s IL[23]\d{3}:
          | ^\s* (?:NServiceBus\.|FastExpressionCompiler\.|Particular\.Licensing\.) .*? :\s*
            (?:(?:Trim|AOT)\s analysis\s)? warning\s IL[23]\d{3}:
          | warning\s IL[23]\d{3}: \s* (?:(?:Method|Field|Type)\s+'?)?
            (?:NServiceBus\.|FastExpressionCompiler\.|Particular\.Licensing\.|Assembly\s 'NServiceBus\.Core')
        )
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex CoreWarning();
}
