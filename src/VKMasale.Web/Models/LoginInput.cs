using System.ComponentModel.DataAnnotations;

namespace VKMasale.Web.Models;

public sealed class LoginInput
{
    [Required,StringLength(80)]
    public string Username { get; set; }="";
    [Required,StringLength(128),DataType(DataType.Password)]
    public string Password { get; set; }="";
}
