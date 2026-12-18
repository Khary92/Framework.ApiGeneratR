using System.Collections.Immutable;

namespace ApiGeneratR.Mapper;

public record EventData(
    string Target,
    string Namespace,
    string TypeName,
    string FullTypeName,
    string EventType,
    ImmutableArray<FieldData> Properties);