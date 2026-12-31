using System.ComponentModel.DataAnnotations;
using Steward.Domain.Households;

namespace Steward.Api.Models.Households;

public sealed record RenameHouseholdRequest(
    [Required]
    [StringLength(Household.MaxNameLength)]
    string Name);
