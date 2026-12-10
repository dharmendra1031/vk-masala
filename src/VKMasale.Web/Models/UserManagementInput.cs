using System.ComponentModel.DataAnnotations;

namespace VKMasale.Web.Models;

public sealed class UserManagementInput
{
    public int Id { get; set; }
    [Required,RegularExpression(@"^[A-Za-z0-9._-]{3,80}$")]
    public string Username { get; set; }="";
    [Required,StringLength(150)]
    public string DisplayName { get; set; }="";
    [StringLength(128,MinimumLength=12),DataType(DataType.Password)]
    public string? Password { get; set; }
    [StringLength(128),DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
}
