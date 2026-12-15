using Despensa.Domain.Usuarios;

namespace Despensa.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string Generar(Usuario usuario);
}
