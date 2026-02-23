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
        QrValidacionDTO ValidarEntrada(int idEntrada);
        QrDTO Update(QR qr);
    }
}
