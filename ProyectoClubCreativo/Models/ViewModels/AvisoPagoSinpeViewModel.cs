namespace ProyectoClubCreativo.Models.ViewModels
{
    public class AvisoPagoSinpeViewModel
    {
        public long IdNotificacion { get; set; }
        public string NumeroOrden { get; set; } = string.Empty;
        public string EstadoPago { get; set; } = string.Empty;
        public string TipoEntrega { get; set; } = string.Empty;
    }
}
