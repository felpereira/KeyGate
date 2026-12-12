using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using Riok.Mapperly.Abstractions;

namespace KeyGate.Service.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class UserMapper
{
    public static partial UserResponse MapToResponse(KeyGateUser user);
}
