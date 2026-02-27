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
        private const int PixelsPerModule = 4;

        public QrService(IEntradaRepository entradaRepo, IQRRepository qrRepo, IOrdenRepository ordenRepo, Microsoft.Extensions.Configuration.IConfiguration config)
        {
            _entradaRepo = entradaRepo;
            _qrRepo = qrRepo;
            _ordenRepo = ordenRepo;
            _config = config;
            _ = _config;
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

        public string GenerarUrlQr(int idEntrada, string? validationBaseUrl = null)
        {
            string contenido = GenerarQrConFirma(idEntrada, null);
            return GenerarUrlDesdeContenido(contenido, validationBaseUrl);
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
            string enlace = GenerarUrlDesdeContenido(contenido);

            QRCodeGenerator qrGenerator = new QRCodeGenerator();
            QRCodeData qrData = qrGenerator.CreateQrCode(enlace, QRCodeGenerator.ECCLevel.Q);
            PngByteQRCode qrCode = new PngByteQRCode(qrData);
            byte[] imagenBytes = qrCode.GetGraphic(PixelsPerModule);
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
            return qrCode.GetGraphic(PixelsPerModule);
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
                resultado.IdEntrada = idEntrada;
                return resultado;
            }

            if (entrada.Estado == "Anulada")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Entrada anulada";
                resultado.Estado = "Anulada";
                resultado.IdEntrada = idEntrada;
                return resultado;
            }

            if (entrada.Estado == "Usada")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Entrada ya usada";
                resultado.Estado = "YaUsada";
                resultado.IdEntrada = idEntrada;
                return resultado;
            }

            if (entrada.Estado == "Pendiente")
            {
                resultado.EsValido = false;
                resultado.Mensaje = "La orden no está pagada aún";
                resultado.Estado = "OrdenNoPagada";
                resultado.IdEntrada = idEntrada;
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
            resultado.IdEntrada = entrada.IdEntrada;

            return resultado;
        }

        private string GenerarUrlDesdeContenido(string contenido, string? overrideBaseUrl = null)
        {
            string baseUrl = overrideBaseUrl ?? _config["Qr:ValidationUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = "http://localhost:5240/swagger/#/QR/POST_api_qr_validar";
            }

            var separator = baseUrl.Contains('?') ? '&' : '?';
            return $"{baseUrl}{separator}codigo={Uri.EscapeDataString(contenido)}";
        }

        public QrValidacionDTO ValidarQr(string qrContent)
        {
            var resultado = new QrValidacionDTO();
            resultado.IdEntrada = 0;

            try
            {
                qrContent = Uri.UnescapeDataString(qrContent);
            }
            catch
            {
            }

            if (string.IsNullOrWhiteSpace(qrContent))
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Contenido vacío";
                resultado.Estado = "QRInvalido";
                return resultado;
            }

            var parts = qrContent.Split('|');
            if (parts.Length != 4)
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Formato incorrecto";
                resultado.Estado = "QRInvalido";
                return resultado;
            }

            if (!int.TryParse(parts[0], out int idEntrada))
            {
                resultado.EsValido = false;
                resultado.Mensaje = "ID de entrada inválido";
                resultado.Estado = "QRInvalido";
                return resultado;
            }
            resultado.IdEntrada = idEntrada;

            if (!long.TryParse(parts[2], out long timestamp))
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Timestamp inválido";
                resultado.Estado = "QRInvalido";
                return resultado;
            }

            string key = _config["Qr:Key"] ?? "Trigge3rs!";
            string baseContent = $"{parts[0]}|{parts[1]}|{parts[2]}";
            string expected;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(baseContent));
                expected = Convert.ToBase64String(hash).Replace("=", "").Replace("+", "-").Replace("/", "_").Substring(0, 12);
            }

            if (parts[3] != expected)
            {
                resultado.EsValido = false;
                resultado.Mensaje = "Firma inválida";
                resultado.Estado = "FirmaInvalida";
                return resultado;
            }

            long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (ahora - timestamp > 24 * 60 * 60)
            {
                resultado.EsValido = false;
                resultado.Mensaje = "QR expirado";
                resultado.Estado = "Expirada";
                return resultado;
            }

            var baseResult = ((IQrService)this).ValidarEntrada(idEntrada);
            resultado.EsValido = baseResult.EsValido;
            resultado.Mensaje = baseResult.Mensaje;
            resultado.Estado = baseResult.Estado;
            resultado.Entrada = baseResult.Entrada;
            resultado.IdEntrada = baseResult.Entrada?.idEntrada ?? idEntrada;

            return resultado;
        }
    }
}


