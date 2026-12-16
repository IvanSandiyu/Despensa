using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Autenticacion.IniciarSesion;

public sealed class IniciarSesionHandler
{
    // Hash ficticio (BCrypt) para verificar siempre una contraseña aunque el usuario no exista
    // y evitar diferencias de tiempo que permitan enumerar usuarios.
    private const string DummyPasswordHash = "$2a$11$WqHun1QJ2OHSwmetRJgUSucUxzJL8zkvFYCx5vb0891N.v7JeSUMK";

    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IValidator<IniciarSesionCommand> _validator;

    public IniciarSesionHandler(
        IUsuarioRepository usuarioRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IValidator<IniciarSesionCommand> validator)
    {
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _validator = validator;
    }

    public async Task<IniciarSesionResponse> HandleAsync(IniciarSesionCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var usuarioNormalizado = command.Usuario.Trim().ToLowerInvariant();
        var usuario = await _usuarioRepository.ObtenerPorEmailAsync(usuarioNormalizado, cancellationToken);

        var passwordHash = usuario?.PasswordHash ?? DummyPasswordHash;
        var passwordValida = _passwordHasher.Verify(command.Password, passwordHash);

        if (usuario is null || !usuario.Activo || !passwordValida)
        {
            throw new UnauthorizedDomainException();
        }

        var token = _jwtTokenGenerator.Generar(usuario);

        return new IniciarSesionResponse(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol.ToString(),
            token);
    }
}
