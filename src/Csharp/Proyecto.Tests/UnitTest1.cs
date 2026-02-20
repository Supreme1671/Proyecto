using Moq;
using Proyecto.Core.Entidades;
using Proyecto.Core.Repositorios;
using Proyecto.Core.Servicios;
using Proyecto.Core.Servicios.Interfaces;
using Microsoft.Extensions.Configuration;
using Proyecto.Core.DTOs;

namespace Proyecto.Tests;

public class QRServiceTests
{
    private readonly Mock<IEntradaRepository> _mockEntradaRepo;
    private readonly Mock<IQRRepository> _mockQrRepo;
    private readonly Mock<IOrdenRepository> _mockOrdenRepo;
    private readonly Mock<IConfiguration> _mockConfig;
    private readonly IQrService _qrService;

    public QRServiceTests()
    {
        _mockEntradaRepo = new Mock<IEntradaRepository>();
        _mockQrRepo = new Mock<IQRRepository>();
        _mockOrdenRepo = new Mock<IOrdenRepository>();
        _mockConfig = new Mock<IConfiguration>();

        // Configurar clave QR por defecto
        _mockConfig.Setup(c => c["Qr:Key"]).Returns("Trigge3rs!");

        _qrService = new QrService(_mockEntradaRepo.Object, _mockQrRepo.Object, _mockOrdenRepo.Object, _mockConfig.Object);
    }

    [Fact]
    public void GenerarQrConFirma_DebeGenerarStringConFormatoCorrecto()
    {
        // Arrange
        int idEntrada = 1;
        int? idFuncion = 2;

        // Act
        string qr = _qrService.GenerarQrConFirma(idEntrada, idFuncion);

        // Assert
        Assert.NotNull(qr);
        var parts = qr.Split('|');
        Assert.Equal(4, parts.Length); // idEntrada|idFuncion|timestamp|firma
        Assert.Equal(idEntrada.ToString(), parts[0]);
        Assert.Equal(idFuncion.ToString(), parts[1]);
        Assert.True(long.TryParse(parts[2], out _)); // timestamp
        Assert.NotEmpty(parts[3]); // firma
    }

    [Fact]
    public void ValidarQr_QrValido_DebeRetornarOk()
    {
        // Arrange
        string qrContent = _qrService.GenerarQrConFirma(1, 2);
        var entrada = new Entrada { IdEntrada = 1, Numero = "ENT001", Usada = false, Estado = "Vendida", IdFuncion = 2 };
        _mockEntradaRepo.Setup(r => r.GetById(1)).Returns(entrada);
        _mockQrRepo.Setup(r => r.GetByEntrada(1)).Returns((QR)null);

        // Act
        var result = _qrService.ValidarQr(qrContent);

        // Assert
        Assert.Equal("Ok", result.Estado);
        Assert.Equal(1, result.IdEntrada);
    }

    [Fact]
    public void ValidarQr_QrYaUsada_DebeRetornarYaUsada()
    {
        // Arrange
        string qrContent = _qrService.GenerarQrConFirma(1, 2);
        var entrada = new Entrada { IdEntrada = 1, Numero = "ENT001", Usada = true, Estado = "Usada", IdFuncion = 2 };
        _mockEntradaRepo.Setup(r => r.GetById(1)).Returns(entrada);

        // Act
        var result = _qrService.ValidarQr(qrContent);

        // Assert
        Assert.Equal("YaUsada", result.Estado);
        Assert.Equal(1, result.IdEntrada);
    }

    [Fact]
    public void ValidarQr_QrExpirado_DebeRetornarExpirada()
    {
        // Arrange
        // Generar QR con timestamp antiguo (más de 24h atrás)
        long oldTimestamp = DateTimeOffset.UtcNow.AddHours(-25).ToUnixTimeSeconds();
        string key = "Trigge3rs!";
        string baseContent = $"1|2|{oldTimestamp}";
        string qrContent;
        using (var hmac = new System.Security.Cryptography.HMACSHA256(System.Text.Encoding.UTF8.GetBytes(key)))
        {
            byte[] hash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(baseContent));
            string signature = Convert.ToBase64String(hash).Replace("=", "").Replace("+", "-").Replace("/", "_").Substring(0, 12);
            qrContent = $"{baseContent}|{signature}";
        }
        var entrada = new Entrada { IdEntrada = 1, Numero = "ENT001", Usada = false, IdFuncion = 2 };
        _mockEntradaRepo.Setup(r => r.GetById(1)).Returns(entrada);

        // Act
        var result = _qrService.ValidarQr(qrContent);

        // Assert
        Assert.Equal("Expirada", result.Estado);
    }

    [Fact]
    public void ValidarQr_FirmaInvalida_DebeRetornarFirmaInvalida()
    {
        // Arrange
        string qrContent = "1|2|1234567890|invalidfirma";
        var entrada = new Entrada { IdEntrada = 1, Numero = "ENT001", Usada = false, IdFuncion = 2 };
        _mockEntradaRepo.Setup(r => r.GetById(1)).Returns(entrada);

        // Act
        var result = _qrService.ValidarQr(qrContent);

        // Assert
        Assert.Equal("FirmaInvalida", result.Estado);
    }

    [Fact]
    public void ValidarQr_EntradaNoExiste_DebeRetornarNoExiste()
    {
        // Arrange
        string qrContent = _qrService.GenerarQrConFirma(999, 2);
        _mockEntradaRepo.Setup(r => r.GetById(999)).Returns((Entrada)null);

        // Act
        var result = _qrService.ValidarQr(qrContent);

        // Assert
        Assert.Equal("NoExiste", result.Estado);
    }
}
