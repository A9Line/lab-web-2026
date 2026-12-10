using System.ComponentModel.DataAnnotations;

namespace backend.Auth;

public sealed record LoginRequest
{
    [Required, StringLength(100)]
    public string Login { get; init; } = "";

    [Required, StringLength(256)]
    public string Password { get; init; } = "";
}
