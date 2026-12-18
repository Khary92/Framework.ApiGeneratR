using System.Collections.Immutable;
using System.Linq;
using System.Text;
using ApiGeneratR.Code.Builder;
using ApiGeneratR.Mapper;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ApiGeneratR.Generators.Client;

public static class DocumentationExtensions
{
    public static void CreateDocumentation(this SourceProductionContext ctx, string projectNamespace,
        ImmutableArray<EventData> events, ImmutableArray<RequestData> requests)
    {
        SourceCodeBuilder scb = new();
        scb.SetNamespace($"{projectNamespace}.Generated");
        scb.StartScope("public static class GeneratedDocumentation");
        scb.AddLine();

        scb.AddLine("private static string Markdown => \"\"\"");
        var lines = GetMarkdownText(events, requests)
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n');
        foreach (var line in lines) scb.AddLine(line);
        scb.AddLine("\"\"\";");

        scb.AddLine();
        scb.StartScope("public static void PrintDocumentationToPath(string path)");
        scb.AddLine("File.WriteAllText(path, Markdown);");
        scb.EndScope();
        scb.EndScope();

        ctx.AddSource("GeneratedDocumentation.g.cs", SourceText.From(scb.ToString(), Encoding.UTF8));
    }

    private static string GetMarkdownText(ImmutableArray<EventData> events, ImmutableArray<RequestData> requests)
    {
        var mdb = new MarkdownBuilder();
        mdb.AddHeader("API Documentation");
        mdb.AddParagraph($"Auto-generated. Endpoints: {requests.Length} · Events: {events.Length}");

        AddEndpoints(mdb, requests);
        mdb.AddHorizontalRule();
        AddEvents(mdb, events);

        return mdb.ToString();
    }

    private static void AddEndpoints(MarkdownBuilder mdb, ImmutableArray<RequestData> requests)
    {
        mdb.AddHeader("Endpoints", 2);

        if (requests.IsDefaultOrEmpty)
        {
            mdb.AddParagraph("_No endpoints defined._");
            return;
        }

        mdb.AddTable(
            ["Policy", "Kind", "Route", "Request", "Returns"],
            requests.Select(r => new[]
            {
                r.AuthPolicy,
                r.CqsType,
                Code(r.Route),
                Link(r.RequestShortName),
                Code(Readable(r.ReturnValueFullName))
            }));

        foreach (var request in requests)
        {
            mdb.AddHeader(request.RequestShortName, 3);
            mdb.AddParagraph(
                $"{request.CqsType} · Route {Code(request.Route)} · Policy {Code(request.AuthPolicy)}  \n" +
                $"Type {Code(Readable(request.RequestFullName))}  \n" +
                $"Returns {Code(Readable(request.ReturnValueFullName))}");
            AddProperties(mdb, request.Properties, "{ get; init; }");
        }
    }

    private static void AddEvents(MarkdownBuilder mdb, ImmutableArray<EventData> events)
    {
        mdb.AddHeader("Events", 2);

        if (events.IsDefaultOrEmpty)
        {
            mdb.AddParagraph("_No events defined._");
            return;
        }

        mdb.AddTable(
            ["Event", "Deserialization key"],
            events.Select(e => new[] { Link(e.TypeName), Code(e.EventType) }));

        foreach (var @event in events)
        {
            mdb.AddHeader(@event.TypeName, 3);
            mdb.AddParagraph(
                $"Key {Code(@event.EventType)}  \n" +
                $"Type {Code(Readable(@event.FullTypeName))}");
            AddProperties(mdb, @event.Properties, "{ get; }");
        }
    }

    private static void AddProperties(MarkdownBuilder mdb, ImmutableArray<FieldData> properties, string accessors)
    {
        if (properties.IsDefaultOrEmpty)
        {
            mdb.AddParagraph("_No properties._");
            return;
        }

        mdb.StartCodeBlock();
        foreach (var property in properties)
            mdb.AddRawLine($"public {property.Type} {property.Name} {accessors}");
        mdb.EndCodeBlock();
    }

    private static string Readable(string typeName) => typeName.Replace("global::", "");

    private static string Code(string text) => $"`{text}`";

    private static string Link(string typeName) => $"[{typeName}](#{typeName.ToLowerInvariant()})";
}
