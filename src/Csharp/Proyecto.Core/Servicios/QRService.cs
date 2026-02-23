using System.Data.SqlTypes;
using System.Security.Cryptography;
using System.Text;
using Proyecto.Core.DTOs;
using Proyecto.Core.Entidades;
using Proyecto.Core.Repositorios;
using Proyecto.Core.Servicios.Interfaces;
using QRCoder;

namespace Proyecto.Core.Servicios
{
    public class QrService : IQrService
    {
        private readonly IEntradaRepository _entradaRepo;
        private readonly IQRRepository _qrRepo;
        private readonly IOrdenRepository _ordenRepo;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _config;

        public QrService(IEntradaRepository entradaRepo, IQRRepository qrRepo, IOrdenRepository ordenRepo, Microsoft.Extensions.Configuration.IConfiguration config)
        {
            _entradaRepo = entradaRepo;
            _qrRepo = qrRepo;
            _ordenRepo = ordenRepo;
            _config = config;
        }

        public string GenerarQrConFirma(int idEntrada, int? idFuncion)
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string key = _config["Qr:Key"] ?? "Trigge3rs!";
            
            string baseContent = $"{idEntrada}|{idFuncion ?? 0}|{timestamp}";
            
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(baseContent));
                string signature = Convert.ToBase64String(hash).Replace("=", "").Replace("+", "-").Replace("/", "_").Substring(0, 12);
                
                return $"{baseContent}|{signature}";
            }
        }

        public QrDTO GenerarYGuardarQr(int idEntrada, int? idFuncion)
        {
            var entrada = _entradaRepo.GetById(idEntrada);
            if (entrada == null)
                return new QrDTO { Estado = "NoExiste" };

            QR qrExistente = null;
            try
            {
                qrExistente = _qrRepo.GetByEntrada(idEntrada);
            }
            catch
            {
                qrExistente = null;
            }
            if (qrExistente != null && !string.IsNullOrWhiteSpace(qrExistente.Codigo))
            {
                return new QrDTO
                {
                    Codigo = qrExistente.Codigo,
                    IdEntrada = idEntrada,
                    FechaCreacion = qrExistente.FechaCreacion
                };
            }

            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string key = _config["Qr:Key"] ?? "Trigge3rs!";
            string baseContent = $"{idEntrada}|{idFuncion ?? 0}|{timestamp}";
            
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(baseContent));
                string signature = Convert.ToBase64String(hash).Replace("=", "").Replace("+", "-").Replace("/", "_").Substring(0, 12);
                string qrContent = $"{baseContent}|{signature}";

                try
                {
                    if (qrExistente == null)
                    {
                        qrExistente = new QR
                        {
                            IdEntrada = idEntrada,
                            Codigo = qrContent,
                            FechaCreacion = DateTime.Now,
                            FechaUso = null
                        };
                        _qrRepo.Add(qrExistente);
                    }
                }
                catch
                {
                }

                return new QrDTO
                {
                    Codigo = qrContent,
                    IdEntrada = idEntrada,
                    FechaCreacion = DateTime.Now,
                    Estado = "GeneradoExitosamente"
                };
            }
        }

        public QrDTO GenerarQr(int idEntrada)
        {
            var entrada = _entradaRepo.GetById(idEntrada);
            if (entrada == null)
                throw new Exception("La entrada no existe");

            string contenido = GenerarQrConFirma(idEntrada, entrada.IdFuncion);

            QRCodeGenerator qrGenerator = new QRCodeGenerator();
            QRCodeData qrData = qrGenerator.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
            PngByteQRCode qrCode = new PngByteQRCode(qrData);
            byte[] imagenBytes = qrCode.GetGraphic(10);
            string imagenBase64 = Convert.ToBase64String(imagenBytes);

            var qr = new QR
            {
                IdEntrada = idEntrada,
                Codigo = contenido,
                FechaCreacion = DateTime.Now
            };

            try
            {
                _qrRepo.Add(qr);
            }
            catch
            {
            }

            return new QrDTO
            {
                idQR = qr.idQR,
                IdEntrada = qr.IdEntrada,
                Codigo = imagenBase64,
                FechaCreacion = qr.FechaCreacion,
                Estado = "Generado"
            };
        }

        public byte[] GenerarQr(string qrContent)
        {
            QRCodeGenerator qrGenerator = new QRCodeGenerator();
            QRCodeData qrData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);
            PngByteQRCode qrCode = new PngByteQRCode(qrData);
            return qrCode.GetGraphic(10);
        }

        public QrDTO ObtenerQrPorEntrada(int idEntrada)
        {
            var qr = _qrRepo.GetByEntrada(idEntrada);
            if (qr == null) return new QrDTO();

            return new QrDTO
            {
                idQR = qr.idQR,
                IdEntrada = qr.IdEntrada,
                Codigo = qr.Codigo,
                FechaCreacion = qr.FechaCreacion
            };
        }

        public QrDTO Update(QR qr)
        {
            throw new NotImplementedException();
        }

        QrValidacionDTO IQrService.ValidarEntrada(int idEntrada)
        {
            var resultado = new QrValidacionDTO();

            var entrada = _entradaRepo.GetById(idEntrada);
            if (entrada == null)
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Entrada no existe";
                resultado.Estado = "NoExiste";
                return resultado;
            }

            if (entrada.Estado == "Anulada")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Entrada anulada";
                resultado.Estado = "Anulada";
                return resultado;
            }

            if (entrada.Estado == "Usada")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Entrada ya usada";
                resultado.Estado = "YaUsada";
                return resultado;
            }

            if (entrada.Estado == "Pendiente")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "La orden no está pagada aún";
                resultado.Estado = "OrdenNoPagada";
                return resultado;
            }

            entrada.Estado = "Usada";
            _entradaRepo.Update(entrada);

            resultado.EsValido = true;
            resultado.Mensaje = "Entrada válida y marcada como usada";
            resultado.Estado = "Ok";
            resultado.Entrada = new EntradaDTO
            {
                idEntrada = entrada.IdEntrada,
                Precio = entrada.Precio,
                Numero = entrada.Numero,
                Estado = "Usada"
            };

            return resultado;
        }
    }
}


