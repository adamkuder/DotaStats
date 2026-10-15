using DotaStats.Application.Match;
using DotaStats.Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace DotaStats.Application.Mappings;

[Mapper]
public static partial class MatchBuildMapper
{
    public static partial MatchPlayerBuildDto? ToDto(this MatchPlayerBuild? build);
    public static partial MatchPlayerBuild? ToEntity(this MatchPlayerBuildDto? build);
}