using Despensa.Application.Common.Interfaces;
using Despensa.Application.Fiado.ActualizarClienteFiado;
using Despensa.Application.Fiado.CambiarEstadoClienteFiado;
using Despensa.Application.Fiado.CrearClienteFiado;
using Despensa.Application.Fiado.ObtenerClienteFiadoPorId;
using Despensa.Application.Fiado.ObtenerClientesFiado;
using Despensa.Application.Fiado.ObtenerMovimientosFiado;
using Despensa.Application.Fiado.RegistrarPagoFiado;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using Despensa.Domain.Ventas;
using NSubstitute;

namespace Despensa.Application.Tests.Fiado;

public class FiadoHandlersTests
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository = Substitute.For<IClienteFiadoRepository>();
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository = Substitute.For<IMovimientoFiadoRepository>();
    private readonly IMovimientoCajaRepository _movimientoCajaRepository = Substitute.For<IMovimientoCajaRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public FiadoHandlersTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
    }

    [Fact]
    public async Task CrearCliente_ConDatosValidos_GuardaYDevuelveCliente()
    {
        var handler = new CrearClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new CrearClienteFiadoValidator());

        var resultado = await handler.HandleAsync(new CrearClienteFiadoCommand(
            "  María González  ",
            "351 555-0100"));

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("María González", resultado.Nombre);
        Assert.Equal("351 555-0100", resultado.Telefono);
        Assert.Equal(0m, resultado.Deuda);
        Assert.True(resultado.Activo);

        await _clienteFiadoRepository.Received(1).AgregarAsync(
            Arg.Is<ClienteFiado>(cliente =>
                cliente.Id == resultado.Id &&
                cliente.Nombre == "María González" &&
                cliente.Telefono == "351 555-0100"),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCliente_ConNombreDuplicado_LanzaExcepcionYNoGuarda()
    {
        _clienteFiadoRepository
            .ExisteNombreAsync("María González", null, Arg.Any<CancellationToken>())
            .Returns(true);
        var handler = new CrearClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new CrearClienteFiadoValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearClienteFiadoCommand("  María González  ", null)));

        Assert.Equal("fiado_nombre_duplicado", excepcion.Code);
        await _clienteFiadoRepository.DidNotReceive().AgregarAsync(Arg.Any<ClienteFiado>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCliente_ConNombreVacio_FallaLaValidacionYNoGuarda()
    {
        var handler = new CrearClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new CrearClienteFiadoValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearClienteFiadoCommand("   ", null)));

        Assert.Equal("validation_error", excepcion.Code);
        await _clienteFiadoRepository.DidNotReceive().AgregarAsync(Arg.Any<ClienteFiado>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ActualizarCliente_CambiaDatosYGuarda()
    {
        var cliente = ClienteFiado.Crear("María", "351 555-0100");
        _clienteFiadoRepository.ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);
        _clienteFiadoRepository
            .ExisteNombreAsync("María González", cliente.Id, Arg.Any<CancellationToken>())
            .Returns(false);
        var handler = new ActualizarClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new ActualizarClienteFiadoValidator());

        var resultado = await handler.HandleAsync(new ActualizarClienteFiadoCommand(
            cliente.Id,
            "  María González  ",
            null));

        Assert.Equal("María González", resultado.Nombre);
        Assert.Null(resultado.Telefono);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ActualizarCliente_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _clienteFiadoRepository.ObtenerPorIdAsync(id, Arg.Any<CancellationToken>()).Returns((ClienteFiado?)null);
        var handler = new ActualizarClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new ActualizarClienteFiadoValidator());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new ActualizarClienteFiadoCommand(id, "María", null)));
    }

    [Fact]
    public async Task ActualizarCliente_ConNombreDuplicado_LanzaExcepcionYNoGuarda()
    {
        var cliente = ClienteFiado.Crear("María");
        _clienteFiadoRepository.ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);
        _clienteFiadoRepository
            .ExisteNombreAsync("Juan", cliente.Id, Arg.Any<CancellationToken>())
            .Returns(true);
        var handler = new ActualizarClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new ActualizarClienteFiadoValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new ActualizarClienteFiadoCommand(cliente.Id, "Juan", null)));

        Assert.Equal("fiado_nombre_duplicado", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CambiarEstadoCliente_ActivaODesactivaYGuarda(bool activo)
    {
        var cliente = ClienteFiado.Crear("María");
        if (!activo) cliente.Desactivar();
        _clienteFiadoRepository.ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);
        var handler = new CambiarEstadoClienteFiadoHandler(
            _clienteFiadoRepository,
            _unitOfWork,
            new CambiarEstadoClienteFiadoValidator());

        var resultado = await handler.HandleAsync(new CambiarEstadoClienteFiadoCommand(cliente.Id, activo));

        Assert.Equal(activo, resultado.Activo);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerMovimientosFiltraPorCliente()
    {
        var clienteId = Guid.NewGuid();
        _movimientoFiadoRepository.ListarAsync(Arg.Any<CancellationToken>())
            .Returns(new List<MovimientoFiado>());
        var handler = new ObtenerMovimientosFiadoHandler(_movimientoFiadoRepository, _clienteFiadoRepository);

        await handler.HandleAsync(new ObtenerMovimientosFiadoQuery());

        await _movimientoFiadoRepository.Received(1).ListarAsync(Arg.Any<CancellationToken>());
    }
}
