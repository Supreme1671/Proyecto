namespace Proyecto.Core.DTOs
{
    // usado por la API para deserializar el cuerpo del POST /api/qr/validar
    public class QrValidationRequest
    {
        public string Codigo { get; set; }
    }
}