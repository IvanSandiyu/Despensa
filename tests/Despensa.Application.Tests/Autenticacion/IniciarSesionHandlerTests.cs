using Despensa.Application.Autenticacion.IniciarSesion;
using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Usuarios;
using NSubstitute;

namespace Despensa.Application.Tests.Autenticacion;

public class IniciarSesionHandlerTests
{
    private readonly IUsuarioRepository _usuarioRepository = Substitute.For<IUsuarioRepository>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly IJwtTokenGenerator _jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
    private readonly IniciarSesionHandler _handler;

    public IniciarSesionHandlerTests()
    {
        _handler = new IniciarSesionHandler(
            _usuarioRepository,
            _passwordHasher,
            _jwtTokenGenerator,
            new IniciarSesionValidator());
    }

    [Fact]
    public async Task UsuarioInexistente_VerificaUnHashFicticioYLanzaNoAutorizado()
    {
        _usuarioRepository
            .ObtenerPorEmailAsync("noexiste", Arg.Any<CancellationToken>())
            .Returns((Usuario?)null);
        _passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedDomainException>(() =>
            _handler.HandleAsync(new IniciarSesionCommand("noexiste", "cualquiera")));

        _passwordHasher.Received(1).Verify(
            "cualquiera",
            Arg.Is<string>(hash => hash.StartsWith("$2", StringComparison.Ordinal)));
        _jwtTokenGenerator.DidNotReceive().Generar(Arg.Any<Usuario>());
    }

    [Fact]
    public async Task PasswordIncorrecta_NoGeneraToken()
    {
        var usuario = new Usuario(Guid.NewGuid(), "Administrador", "admin", "hash-real", RolUsuario.Admin);
        _usuarioRepository
            .ObtenerPorEmailAsync("admin", Arg.Any<CancellationToken>())
            .Returns(usuario);
        _passwordHasher.Verify("incorrecta", "hash-real").Returns(false);

        await Assert.ThrowsAsync<UnauthorizedDomainException>(() =>
            _handler.HandleAsync(new IniciarSesionCommand("ADMIN", "incorrecta")));

        await _usuarioRepository.Received(1).ObtenerPorEmailAsync("admin", Arg.Any<CancellationToken>());
        _passwordHasher.Received(1).Verify("incorrecta", "hash-real");
        _jwtTokenGenerator.DidNotReceive().Generar(Arg.Any<Usuario>());
    }

    [Fact]
    public async Task CredencialesValidas_DevuelveSesionYToken()
    {
        var usuario = new Usuario(Guid.NewGuid(), "Administrador", "admin", "hash-real", RolUsuario.Admin);
        _usuarioRepository
            .ObtenerPorEmailAsync("admin", Arg.Any<CancellationToken>())
            .Returns(usuario);
        _passwordHasher.Verify("secreto", "hash-real").Returns(true);
        _jwtTokenGenerator.Generar(usuario).Returns("token-jwt");

        var resultado = await _handler.HandleAsync(new IniciarSesionCommand("  ADMIN  ", "secreto"));

        Assert.Equal(usuario.Id, resultado.UsuarioId);
        Assert.Equal("Administrador", resultado.Nombre);
        Assert.Equal("admin", resultado.Email);
        Assert.Equal("Admin", resultado.Rol);
        Assert.Equal("token-jwt", resultado.Token);
    }
}
