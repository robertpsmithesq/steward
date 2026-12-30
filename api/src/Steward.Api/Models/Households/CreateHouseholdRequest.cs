using System.ComponentModel.DataAnnotations;

namespace Steward.Api.Models.Households;

public sealed record CreateHouseholdRequest(
    [Required]
    [StringLength(200)]
    string Name);
