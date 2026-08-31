using System;
using System.Collections.Generic;

namespace SmartEventAI.Dominio.Modelos
{
    public enum EstadoReserva { BORRADOR, CONFIRMADA, FINALIZADA, CANCELADA }

    public class Reserva
    {
        public int IdReserva { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public int IdCliente { get; set; }
        public int IdSalon { get; set; }
        public DateOnly FechaEvento { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public int NumeroInvitados { get; set; }
        public EstadoReserva Estado { get; set; } = EstadoReserva.BORRADOR;
        public decimal Subtotal { get; set; }
        public decimal DescuentoGlobal { get; set; }
        public decimal Impuesto { get; set; }
        public decimal Total { get; set; }
        public string? Observacion { get; set; }
        public string? MotivoCancelacion { get; set; }
        public List<ReservaDetalle> Detalles { get; set; } = new();

        /// <summary>Reglas de transición válidas — la fuente de verdad final es evt.sp_Reserva_CambiarEstado.</summary>
        public bool PuedeTransicionarA(EstadoReserva destino) => (Estado, destino) switch
        {
            (EstadoReserva.BORRADOR, EstadoReserva.CONFIRMADA) => true,
            (EstadoReserva.BORRADOR, EstadoReserva.CANCELADA) => true,
            (EstadoReserva.CONFIRMADA, EstadoReserva.FINALIZADA) => true,
            (EstadoReserva.CONFIRMADA, EstadoReserva.CANCELADA) => true,
            _ => false
        };
    }

    public class ReservaDetalle
    {
        public int IdDetalle { get; set; }
        public int IdReserva { get; set; }
        public int IdRecurso { get; set; }
        public string? NombreRecurso { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal PorcentajeDescuento { get; set; }
        public decimal SubtotalLinea => Cantidad * PrecioUnitario * (1 - PorcentajeDescuento / 100m);
    }
}
