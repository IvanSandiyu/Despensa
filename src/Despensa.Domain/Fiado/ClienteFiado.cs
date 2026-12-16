using Despensa.Domain.Common;

namespace Despensa.Domain.Fiado;

public sealed class ClienteFiado
{
    public const int NombreMaxLength = 150;
    public const int TelefonoMaxLength = 40;
    public const decimal MontoMaximo = 99_999_999_999.99m;

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }
    public decimal Deuda { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime FechaActualizacionUtc { get; private set; }

    private ClienteFiado()
    {
    }

    public static ClienteFiado Crear(string nombre, string? telefono = null)
    {
        var ahora = DateTime.UtcNow;

        var cliente = new ClienteFiado
        {
            Id = Guid.NewGuid(),
            Activo = true,
            Deuda = 0m,
            FechaCreacionUtc = ahora,
            FechaActualizacionUtc = ahora
        };

        cliente.DefinirDatos(nombre, telefono);
        return cliente;
    }

    public void Actualizar(string nombre, string? telefono)
    {
        DefinirDatos(nombre, telefono);
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Activar()
    {
        Activo = true;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Desactivar()
    {
        Activo = false;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void RegistrarDeuda(decimal monto, DateTime? fechaUtc = null)
    {
        var montoValidado = ValidarMonto(monto);
        if (Deuda + montoValidado > MontoMaximo)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "La deuda del cliente supera el máximo permitido.");
        }

        Deuda += montoValidado;
        FechaActualizacionUtc = fechaUtc ?? DateTime.UtcNow;
    }

    public void RegistrarPago(decimal monto, DateTime? fechaUtc = null)
    {
        var montoValidado = ValidarMonto(monto);
        if (montoValidado > Deuda)
        {
            throw new BusinessRuleException(
                "fiado_pago_excede_deuda",
                $"El pago de {montoValidado:N2} supera la deuda actual de {Deuda:N2}.");
        }

        Deuda -= montoValidado;
        FechaActualizacionUtc = fechaUtc ?? DateTime.UtcNow;
    }

    public void RegistrarAnulacionDeuda(decimal monto, DateTime? fechaUtc = null)
    {
        var montoValidado = AsegurarSaldoParaAnulacion(monto);
        Deuda -= montoValidado;
        FechaActualizacionUtc = fechaUtc ?? DateTime.UtcNow;
    }

    public decimal AsegurarSaldoParaAnulacion(decimal monto)
    {
        var montoValidado = ValidarMonto(monto);
        if (montoValidado > Deuda)
        {
            throw new BusinessRuleException(
                "fiado_saldo_insuficiente_anulacion",
                "No se puede anular la venta fiada: la deuda actual del cliente es menor al total de la venta.");
        }

        return montoValidado;
    }

    public decimal CondonarDeuda(DateTime? fechaUtc = null)
    {
        if (Deuda <= 0)
        {
            throw new BusinessRuleException(
                "fiado_condonacion_invalida",
                "El cliente no tiene deuda para condonar.");
        }

        var monto = Deuda;
        Deuda = 0m;
        FechaActualizacionUtc = fechaUtc ?? DateTime.UtcNow;
        return monto;
    }

    private void DefinirDatos(string nombre, string? telefono)
    {
        var nombreNormalizado = (nombre ?? string.Empty).Trim();
        if (nombreNormalizado.Length == 0)
        {
            throw new BusinessRuleException(
                "fiado_nombre_invalido",
                "El nombre del cliente es obligatorio.");
        }

        if (nombreNormalizado.Length > NombreMaxLength)
        {
            throw new BusinessRuleException(
                "fiado_nombre_invalido",
                $"El nombre del cliente no puede superar los {NombreMaxLength} caracteres.");
        }

        var telefonoNormalizado = (telefono ?? string.Empty).Trim();
        if (telefonoNormalizado.Length == 0)
        {
            telefonoNormalizado = null;
        }

        if (telefonoNormalizado is not null && telefonoNormalizado.Length > TelefonoMaxLength)
        {
            throw new BusinessRuleException(
                "fiado_telefono_invalido",
                $"El teléfono del cliente no puede superar los {TelefonoMaxLength} caracteres.");
        }

        Nombre = nombreNormalizado;
        Telefono = telefonoNormalizado;
    }

    private static decimal ValidarMonto(decimal monto)
    {
        if (monto <= 0)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto debe ser mayor a cero.");
        }

        if (monto > MontoMaximo)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto supera el máximo permitido.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto no puede tener más de 2 decimales.");
        }

        return monto;
    }
}
