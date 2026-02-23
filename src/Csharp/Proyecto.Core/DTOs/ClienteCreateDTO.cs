using System.ComponentModel.DataAnnotations;

namespace Proyecto.Core.DTOs;

public class ClienteCreateDTO
{
    [Range(1, int.MaxValue, ErrorMessage = "DNI debe ser un número válido")]
    public required int DNI { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
    public required string Nombre { get; set; }

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 100 caracteres")]
    public required string Apellido { get; set; }

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "El email no es válido")]
    public required string Email { get; set; }

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "El teléfono debe tener entre 7 y 20 caracteres")]
    public required string Telefono { get; set; }
}
