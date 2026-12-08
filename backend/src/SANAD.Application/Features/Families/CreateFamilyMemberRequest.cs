using System.ComponentModel.DataAnnotations;

namespace SANAD.Application.Features.Families;

public sealed class CreateFamilyMemberRequest
{
    [Required(ErrorMessage = "Member full name is required.")]
    [StringLength(200, ErrorMessage = "Full name cannot exceed 200 characters.")]
    public required string FullName { get; set; }

    public string? NationalId { get; set; }

    [Required(ErrorMessage = "Birth date is required.")]
    public required DateOnly BirthDate { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [StringLength(20, ErrorMessage = "Gender cannot exceed 20 characters.")]
    public required string Gender { get; set; }

    [Required(ErrorMessage = "Relation is required.")]
    [StringLength(50, ErrorMessage = "Relation cannot exceed 50 characters.")]
    public required string Relation { get; set; }

    public bool IsProvider { get; set; }

    public bool IsHouseholdHead { get; set; }
}
