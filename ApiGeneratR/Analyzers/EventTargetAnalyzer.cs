using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ApiGeneratR.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class EventTargetAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "APIANALYZE01",
        "Invalid event target",
        "The target '{0}' is not configured. Allowed target channels are: {1}.",
        "Security",
        DiagnosticSeverity.Error,
        true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.NamedType);
    }

    private static void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        var globalOptions = context.Options.AnalyzerConfigOptionsProvider.GlobalOptions;

        globalOptions.TryGetValue("apigeneratr_auth_profiles", out var authProfilesRaw);

        var allowedProfiles = authProfilesRaw?.Split(',')
            .Select(profile => profile.Trim())
            .Where(profile => profile.Length > 0) ?? Enumerable.Empty<string>();
        var allowedTargets = new[] { "Single", "Tenant" }
            .Concat(allowedProfiles)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var symbol = (INamedTypeSymbol)context.Symbol;
        var attribute = symbol.GetAttributes().FirstOrDefault(a =>
            a.AttributeClass?.ToDisplayString() == "ApiGeneratR.Attributes.EventAttribute");

        if (attribute == null || attribute.ConstructorArguments.Length < 2) return;

        var authPolicyValue = attribute.ConstructorArguments[1].Value as string;

        if (authPolicyValue == null || allowedTargets.Contains(authPolicyValue)) return;

        var diagnostic = Diagnostic.Create(
            Rule,
            attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation(),
            authPolicyValue,
            string.Join(", ", allowedTargets));
        context.ReportDiagnostic(diagnostic);
    }
}