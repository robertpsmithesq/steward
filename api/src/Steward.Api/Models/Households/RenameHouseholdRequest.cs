using System.ComponentModel.DataAnnotations;

namespace Steward.Api.Models.Households;

public sealed record RenameHouseholdRequest(
    [Required]
    [StringLength(200)]
    string Name);
