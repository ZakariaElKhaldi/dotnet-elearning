using System.ComponentModel.DataAnnotations;

namespace eLearning.ViewModels;

public class ProfileViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public bool HasPassword { get; set; }

    [Required, StringLength(80)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(80)]
    public string LastName { get; set; } = "";

    [Phone]
    public string? PhoneNumber { get; set; }

    [StringLength(600)]
    public string? Bio { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Required, MinLength(8), DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required, Compare(nameof(NewPassword)), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}
