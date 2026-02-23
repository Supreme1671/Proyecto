using System.ComponentModel.DataAnnotations;

namespace Proyecto.Core.DTOs;

public class EntradaDTO
{
    public int idEntrada { get; set; }
    [Required]
    public decimal Precio { get; set; }
    public required string Numero { get; set; }
    public string Estado { get; set; } = "Disponible";
}