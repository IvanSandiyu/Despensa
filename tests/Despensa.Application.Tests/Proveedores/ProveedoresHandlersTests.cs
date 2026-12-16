using Despensa.Application.Common.Interfaces;
using Despensa.Application.Proveedores.ActualizarProveedor;
using Despensa.Application.Proveedores.CambiarEstadoProveedor;
using Despensa.Application.Proveedores.CrearProveedor;
using Despensa.Application.Proveedores.ObtenerProveedorPorId;
using Despensa.Application.Proveedores.ObtenerProveedores;
using Despensa.Domain.Common;
using Despensa.Domain.Proveedores;
using NSubstitute;

namespace Despensa.Application.Tests.Proveedores;

public class ProveedoresHandlersTests
{
    private readonly IProveedorRepository _proveedorRepository = Substitute.For<IProveedorRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public ProveedoresHandlersTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
    }

    [Fact]
    public async Task CrearProveedor_ConDatosValidos_GuardaYDevuelveProveedor()
    {
        _proveedorRepository
            .ExisteNombreAsync("Distribuidora Norte", null, Arg.Any<CancellationToken>())
            .Returns(false);
        var handler = new CrearProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new CrearProveedorValidator());

        var resultado = await handler.HandleAsync(new CrearProveedorCommand(
            "  Distribuidora Norte  ",
            "Almacén",
            "Laura Díaz",
            "351 555-0100"));

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Distribuidora Norte", resultado.Nombre);
        Assert.Equal("Almacén", resultado.Rubro);
        Assert.Equal("Laura Díaz", resultado.Contacto);
        Assert.Equal("351 555-0100", resultado.Telefono);
        Assert.True(resultado.Activo);

        await _proveedorRepository.Received(1).AgregarAsync(
            Arg.Is<Proveedor>(proveedor =>
                proveedor.Id == resultado.Id &&
                proveedor.Nombre == "Distribuidora Norte"),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearProveedor_ConNombreDuplicado_LanzaExcepcionYNoGuarda()
    {
        _proveedorRepository
            .ExisteNombreAsync("Distribuidora Norte", null, Arg.Any<CancellationToken>())
            .Returns(true);
        var handler = new CrearProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new CrearProveedorValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearProveedorCommand("Distribuidora Norte")));

        Assert.Equal("proveedor_nombre_duplicado", excepcion.Code);
        await _proveedorRepository.DidNotReceive().AgregarAsync(Arg.Any<Proveedor>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    public async Task CrearProveedor_ConNombreInvalido_FallaLaValidacion(string nombre)
    {
        var handler = new CrearProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new CrearProveedorValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearProveedorCommand(nombre)));

        Assert.Equal("validation_error", excepcion.Code);
        await _proveedorRepository.DidNotReceive().ExisteNombreAsync(
            Arg.Any<string>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ActualizarProveedor_CambiaDatosYGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte", "Almacén", "Laura", "351 555-0100");
        _proveedorRepository.ObtenerPorIdAsync(proveedor.Id, Arg.Any<CancellationToken>()).Returns(proveedor);
        _proveedorRepository
            .ExisteNombreAsync("Distribuidora Sur", proveedor.Id, Arg.Any<CancellationToken>())
            .Returns(false);
        var handler = new ActualizarProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new ActualizarProveedorValidator());

        var resultado = await handler.HandleAsync(new ActualizarProveedorCommand(
            proveedor.Id,
            "  Distribuidora Sur  ",
            "Bebidas",
            null,
            null));

        Assert.Equal("Distribuidora Sur", resultado.Nombre);
        Assert.Equal("Bebidas", resultado.Rubro);
        Assert.Null(resultado.Contacto);
        Assert.Null(resultado.Telefono);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ActualizarProveedor_ConNombreDuplicado_LanzaExcepcionYNoGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        _proveedorRepository.ObtenerPorIdAsync(proveedor.Id, Arg.Any<CancellationToken>()).Returns(proveedor);
        _proveedorRepository
            .ExisteNombreAsync("Distribuidora Sur", proveedor.Id, Arg.Any<CancellationToken>())
            .Returns(true);
        var handler = new ActualizarProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new ActualizarProveedorValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new ActualizarProveedorCommand(proveedor.Id, "Distribuidora Sur")));

        Assert.Equal("proveedor_nombre_duplicado", excepcion.Code);
        Assert.Equal("Distribuidora Norte", proveedor.Nombre);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ActualizarProveedor_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _proveedorRepository.ObtenerPorIdAsync(id, Arg.Any<CancellationToken>()).Returns((Proveedor?)null);
        var handler = new ActualizarProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new ActualizarProveedorValidator());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new ActualizarProveedorCommand(id, "Distribuidora Sur")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CambiarEstadoProveedor_ActivaODesactivaYGuarda(bool activo)
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        if (activo)
        {
            proveedor.Desactivar();
        }

        _proveedorRepository.ObtenerPorIdAsync(proveedor.Id, Arg.Any<CancellationToken>()).Returns(proveedor);
        var handler = new CambiarEstadoProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new CambiarEstadoProveedorValidator());

        var resultado = await handler.HandleAsync(new CambiarEstadoProveedorCommand(proveedor.Id, activo));

        Assert.Equal(activo, resultado.Activo);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CambiarEstadoProveedor_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _proveedorRepository.ObtenerPorIdAsync(id, Arg.Any<CancellationToken>()).Returns((Proveedor?)null);
        var handler = new CambiarEstadoProveedorHandler(
            _proveedorRepository,
            _unitOfWork,
            new CambiarEstadoProveedorValidator());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new CambiarEstadoProveedorCommand(id, false)));
    }

    [Fact]
    public async Task ObtenerProveedores_DevuelveListadoMapeado()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte", "Almacén", "Laura", "351 555-0100");
        _proveedorRepository.ListarAsync(Arg.Any<CancellationToken>()).Returns(new[] { proveedor });
        var handler = new ObtenerProveedoresHandler(_proveedorRepository);

        var resultado = await handler.HandleAsync(new ObtenerProveedoresQuery());

        var item = Assert.Single(resultado);
        Assert.Equal(proveedor.Id, item.Id);
        Assert.Equal("Distribuidora Norte", item.Nombre);
        Assert.Equal("Almacén", item.Rubro);
    }

    [Fact]
    public async Task ObtenerProveedorPorId_ExistenteYInexistente()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        _proveedorRepository.ObtenerPorIdAsync(proveedor.Id, Arg.Any<CancellationToken>()).Returns(proveedor);
        var handler = new ObtenerProveedorPorIdHandler(_proveedorRepository);

        var resultado = await handler.HandleAsync(new ObtenerProveedorPorIdQuery(proveedor.Id));
        Assert.Equal(proveedor.Id, resultado.Id);

        var idInexistente = Guid.NewGuid();
        _proveedorRepository.ObtenerPorIdAsync(idInexistente, Arg.Any<CancellationToken>()).Returns((Proveedor?)null);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new ObtenerProveedorPorIdQuery(idInexistente)));

        var excepcionVacio = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new ObtenerProveedorPorIdQuery(Guid.Empty)));
        Assert.Equal("validation_error", excepcionVacio.Code);
    }
}
