using FluentValidation;

namespace Despensa.Application.Fiado.CondonarDeudaFiado;

public sealed record CondonarDeudaFiadoCommand(Guid ClienteFiadoId);
