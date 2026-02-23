namespace Proyecto.Core.DTOs;
public class EntradaUpdateDTO
{
    public decimal Precio { get; set; }
    public required string Numero { get; set; }
    public string Estado { get; set; } = "Disponible";
}
