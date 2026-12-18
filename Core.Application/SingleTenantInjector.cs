using Api.Definitions.Generated;

namespace Core.Application;

/// <summary>
///     The example application has no tenants, so the tenant id passed in by the generated endpoints is ignored.
/// </summary>
public class SingleTenantInjector : ITenantInjector
{
    public void SetTenantId(Guid tenantId)
    {
    }
}
