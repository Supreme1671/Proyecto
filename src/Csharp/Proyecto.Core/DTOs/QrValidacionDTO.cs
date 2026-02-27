namespace Proyecto.Core.DTOs
{
    public class QrValidacionDTO
    {
        // agregado para facilitar los tests y el uso del DTO sin inspeccionar
        // la propiedad Entrada anidada.
        public int IdEntrada { get; set; }

        public bool EsValido { get; set; }
        public string Mensaje { get; set; }
        public EntradaDTO? Entrada { get; set; }
        public string Estado {get; set;}
    }
}
