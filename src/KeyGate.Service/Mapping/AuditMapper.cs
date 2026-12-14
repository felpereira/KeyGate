using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using Riok.Mapperly.Abstractions;

namespace KeyGate.Service.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class AuditMapper
{
    public static partial AuditEntryResponse MapToResponse(AuditEntry entry);
}
