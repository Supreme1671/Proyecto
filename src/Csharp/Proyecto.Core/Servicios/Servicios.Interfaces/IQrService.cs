using Proyecto.Core.DTOs;
using Proyecto.Core.Entidades;

namespace Proyecto.Core.Servicios.Interfaces
{
    public interface IQrService
    {
        QrDTO GenerarQr(int idEntrada);
        byte[] GenerarQr(string qrContent);
        string GenerarQrConFirma(int idEntrada, int? idFuncion);
        QrDTO GenerarYGuardarQr(int idEntrada, int? idFuncion);
        QrDTO ObtenerQrPorEntrada(int idEntrada);
        
        /// <summary>
        /// Genera la URL completa que debe codificarse en el QR. El enlace apunta
        /// al endpoint de validación y contiene el contenido firmado como parámetro.
        /// </summary>
        /// <summary>
    /// Crea la URL que irá en el QR.
    /// <paramref name="validationBaseUrl"/> permite especificar la
    /// dirección completa del endpoint de validación (por ejemplo
    /// "http://192.168.1.42:5240/api/qr/validar"). Si se deja null se
    /// usa la configuración o el valor por defecto local.
    /// </summary>
    string GenerarUrlQr(int idEntrada, string? validationBaseUrl = null);

        /// <summary>
        /// Valida un contenido extraído directamente del QR (no la entrada a secas).
        /// Comprueba firma, expiración y finalmente marca la entrada como usada.
        /// </summary>
        QrValidacionDTO ValidarQr(string qrContent);

        // método original queda disponible por compatibilidad interna
        QrValidacionDTO ValidarEntrada(int idEntrada);
        QrDTO Update(QR qr);
    }
}
