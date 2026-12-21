using System.ComponentModel.DataAnnotations;

namespace eLearning.ViewModels;

public class EmailModel
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
}

public class SignInModel : EmailModel
{
    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class NewPasswordModel : SignInModel
{
    [Required, Compare(nameof(Password)), Display(Name = "Confirm password"), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public class SignUpModel : NewPasswordModel
{
    [Required, StringLength(80), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required, StringLength(80), Display(Name = "Last name")]
    public string LastName { get; set; } = "";
}

public class ResetPasswordModel : NewPasswordModel
{
    [Required]
    public string Token { get; set; } = "";
}
