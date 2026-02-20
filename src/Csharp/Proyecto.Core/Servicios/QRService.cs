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

        QrDTO IQrService.ValidarQr(string qrContent)
        {
            var resultado = new QrDTO();

            if (string.IsNullOrWhiteSpace(qrContent))
            {
                resultado.Estado = "FirmaInvalida";
                return resultado;
            }

            try
            {
                var partes = qrContent.Split('|');
                if (partes.Length != 4)
                {
                    resultado.Estado = "FirmaInvalida";
                    return resultado;
                }

                if (!int.TryParse(partes[0], out int idEntrada))
                {
                    resultado.Estado = "FirmaInvalida";
                    return resultado;
                }

                if (!int.TryParse(partes[1], out int idFuncion))
                {
                    resultado.Estado = "FirmaInvalida";
                    return resultado;
                }

                if (!long.TryParse(partes[2], out long timestamp))
                {
                    resultado.Estado = "FirmaInvalida";
                    return resultado;
                }

                string recibidaSignature = partes[3];
                string key = _config["Qr:Key"] ?? "Trigge3rs!";

                string baseContent = $"{idEntrada}|{idFuncion}|{timestamp}";
                using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
                {
                    byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(baseContent));
                    string expectedSignature = Convert.ToBase64String(hash).Replace("=", "").Replace("+", "-").Replace("/", "_").Substring(0, 12);
                    
                    if (recibidaSignature != expectedSignature)
                    {
                        resultado.Estado = "FirmaInvalida";
                        return resultado;
                    }
                }

                var fechaQr = DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
                if ((DateTime.UtcNow - fechaQr).TotalHours > 24)
                {
                    resultado.Estado = "Expirada";
                    return resultado;
                }

                var entrada = _entradaRepo.GetById(idEntrada);
                if (entrada == null)
                {
                    resultado.Estado = "NoExiste";
                    return resultado;
                }

                if (entrada.Usada)
                {
                    resultado.Estado = "YaUsada";
                    resultado.IdEntrada = idEntrada;
                    resultado.FechaCreacion = DateTime.Now;
                    return resultado;
                }
                 
                if (entrada.IdDetalleOrden.HasValue && entrada.IdDetalleOrden.Value > 0)
                {
                    try
                    {
                        var orden = _ordenRepo.GetById(entrada.IdDetalleOrden.Value);
                        if (orden == null || !string.Equals(orden.Estado, "Pagada", StringComparison.OrdinalIgnoreCase))
                        {
                            resultado.Estado = "OrdenNoPagada";
                            return resultado;
                        }
                    }
                    catch
                    {
                        resultado.Estado = "OrdenNoPagada";
                        return resultado;
                    }
                }

                if (entrada.IdFuncion.HasValue && entrada.IdFuncion.Value != idFuncion)
                {
                    resultado.Estado = "FirmaInvalida";
                    return resultado;
                }

                QR qrRecord = null;
                try
                {
                    qrRecord = _qrRepo.GetByEntrada(idEntrada);
                }
                catch
                {
                    qrRecord = null;
                }

                if (qrRecord != null)
                {
                    if (qrRecord.Codigo != qrContent)
                    {
                        resultado.Estado = "FirmaInvalida";
                        return resultado;
                    }
                }

                entrada.Usada = true;
                entrada.Estado = "Usada";
                _entradaRepo.Update(entrada);

                try
                {
                    if (qrRecord == null)
                    {
                        qrRecord = new QR
                        {
                            IdEntrada = idEntrada,
                            Codigo = qrContent,
                            FechaCreacion = DateTime.Now,
                            FechaUso = DateTime.Now
                        };
                        _qrRepo.Add(qrRecord);
                    }
                    else
                    {
                        qrRecord.FechaUso = DateTime.Now;
                        _qrRepo.Update(qrRecord);
                    }
                }
                catch
                {
                }

                resultado.Estado = "Ok";
                resultado.idQR = qrRecord?.idQR ?? 0;
                resultado.IdEntrada = idEntrada;
                resultado.FechaCreacion = DateTime.Now;

                return resultado;
            }
            catch (Exception ex)
            {
                resultado.Estado = "FirmaInvalida";
                return resultado;
            }
        }
    }
}


