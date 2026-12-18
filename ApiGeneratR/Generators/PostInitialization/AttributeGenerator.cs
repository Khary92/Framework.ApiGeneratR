using Microsoft.CodeAnalysis;

namespace ApiGeneratR.Generators.PostInitialization;

[Generator(LanguageNames.CSharp)]
public class AttributeGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.AddTenantStatic();

        context.GenerateIRequestTaggingInterface();
        context.GenerateRequestHandlerAttribute();
        context.GenerateRequestAttribute();
        context.GenerateApiConsumerAttribute();
        context.GenerateRequestTypeAttribute();
        context.GenerateEventAttribute();
    }
}