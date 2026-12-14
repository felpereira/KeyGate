using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using Riok.Mapperly.Abstractions;

namespace KeyGate.Service.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ApplicationMapper
{
    public static partial ApplicationResponse MapToResponse(Application application);

    public static partial RoleResponse MapToResponse(ApplicationRole role);
}
