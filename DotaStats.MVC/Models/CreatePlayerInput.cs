using System.ComponentModel.DataAnnotations;
using DotaStats.Application.Player;

namespace DotaStats.MVC.Models;

public sealed class CreatePlayerInput : IValidatableObject
{
    [Range(1L, uint.MaxValue - 1L, ErrorMessage = "Podaj prawidłowy identyfikator konta.")]
    public long AccountId { get; init; }

    [StringLength(64, ErrorMessage = "Nazwa gracza może mieć najwyżej 64 znaki.")]
    public string? PersonaName { get; init; }

    [StringLength(17, ErrorMessage = "SteamID64 musi mieć 17 cyfr.")]
    public string? SteamId64 { get; init; }

    [StringLength(SteamAvatar.MaxUrlLength, ErrorMessage = "Adres awatara jest za długi.")]
    public string? AvatarUrl { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SteamId64 is not null && SteamId64 != SteamId.FromAccountId(AccountId))
            yield return new ValidationResult("SteamID64 nie odpowiada numerowi konta.", [nameof(SteamId64)]);

        if (AvatarUrl is not null && SteamAvatar.GetUrl(AvatarUrl) is null)
            yield return new ValidationResult("Podaj adres HTTPS awatara z serwera Steam.", [nameof(AvatarUrl)]);
    }
}
