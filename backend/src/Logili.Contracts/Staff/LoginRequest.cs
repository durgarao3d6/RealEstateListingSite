using System.ComponentModel.DataAnnotations;

namespace Logili.Contracts.Staff;
public sealed record LoginRequest([Required, StringLength(128)] string Password);
