using System.ComponentModel.DataAnnotations;

namespace Proyecto.Core.DTOs;

public class UsuarioLoginDTO
{
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "El email no es válido")]
    public string Email { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(255, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres")]
    public required string Contrasena { get; set; }
}
