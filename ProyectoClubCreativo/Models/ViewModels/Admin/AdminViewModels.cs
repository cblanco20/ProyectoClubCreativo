using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoClubCreativo.Models.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace ProyectoClubCreativo.Models.ViewModels.Admin
{
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        public string Contrasena { get; set; } = string.Empty;
    }

    public class DashboardAdminViewModel
    {
        public int TotalUsuarios { get; set; }
        public int EmprendimientosRegistrados { get; set; }
        public int SolicitudesPendientes { get; set; }
        public int ProductosActivos { get; set; }
        public decimal VentasTotal { get; set; }
        public int VariacionVentasPorcentaje { get; set; }

        public FiltroDashboardViewModel Filtro { get; set; } = new();

        public List<PuntoGraficoViewModel> VentasPorMes { get; set; } = [];
        public List<PuntoGraficoViewModel> ProductosPorCategoria { get; set; } = [];

        public List<EventoAdminViewModel> ProximosEventos { get; set; } = [];
        public List<TallerAdminViewModel> TalleresDisponibles { get; set; } = [];
        public List<AlertaAdminViewModel> Alertas { get; set; } = [];
        public List<ActividadAdminViewModel> ActividadReciente { get; set; } = [];
        public List<SelectListItem> EmprendimientosFiltro { get; set; } = new();
        public List<SelectListItem> EventosFiltro { get; set; } = new();
    }

    public class FiltroDashboardViewModel
    {
        [Display(Name = "Desde")]
        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Hasta")]
        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }

        [Display(Name = "Evento")]
        public int? Evento { get; set; }

        [Display(Name = "Emprendimiento")]
        public int? Emprendimiento { get; set; }
    }

    public class PuntoGraficoViewModel
    {
        public string Etiqueta { get; set; } = string.Empty;
        public int Valor { get; set; }
    }

  
    public class AlertaAdminViewModel
    {
        public string Tipo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;
        public string Icono { get; set; } = "bi-exclamation-triangle-fill";
        public string Nivel { get; set; } = "alerta";
    }

    public class ActividadAdminViewModel
    {
        public string Mensaje { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;
        public string Icono { get; set; } = "bi-clock-history";
    }

    public class UsuarioAdminViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Rol { get; set; } = "Usuario";
        public string Estado { get; set; } = "Activo";
        public string FechaRegistro { get; set; } = string.Empty;
        public string Foto { get; set; } = "/images/logo.jpg";
    }

    public class ListadoUsuariosAdminViewModel
    {
        public string? Busqueda { get; set; }
        public string? RolFiltro { get; set; }
        public List<UsuarioAdminViewModel> Usuarios { get; set; } = [];
    }

    public class PerfilUsuarioAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [Display(Name = "Apellidos")]
        public string Apellidos { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
        public string Correo { get; set; } = string.Empty;

        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        public string? Provincia { get; set; }

        [Required(ErrorMessage = "Seleccione un rol.")]
        public string Rol { get; set; } = "Usuario";

        [Required(ErrorMessage = "Seleccione un estado.")]
        public string Estado { get; set; } = "Activo";

        public string FechaRegistro { get; set; } = string.Empty;
        public string Foto { get; set; } = "/images/logo.jpg";

        public int ComprasRealizadas { get; set; }
        public int PuntosAcumulados { get; set; }
    }

    public class SolicitudEmprendimientoAdminViewModel
    {
        public int Id { get; set; }
        public string NombreComercial { get; set; } = string.Empty;
        public string Solicitante { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string FechaSolicitud { get; set; } = string.Empty;
        public string Estado { get; set; } = "Pendiente";
        public string Descripcion { get; set; } = string.Empty;
        public string Logo { get; set; } = "/images/logo.jpg";
        public string? MotivoRechazo { get; set; }
        public bool Activo { get; set; } = true;
        public string? InformacionCambios { get; set; }
    }

    public class ListadoEmprendimientosAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Pendiente";
        public List<SolicitudEmprendimientoAdminViewModel> Solicitudes { get; set; } = [];
        public int TotalPendientes { get; set; }
        public int TotalAprobados { get; set; }
        public int TotalRechazados { get; set; }
    }

    public class RechazarSolicitudViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Debe escribir el motivo del rechazo.")]
        [StringLength(400, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 400 caracteres.")]
        [Display(Name = "Motivo del rechazo")]
        public string Motivo { get; set; } = string.Empty;
    }

    public class PlanSuscripcionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del plan es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El precio es obligatorio.")]
        [Range(0, 1000000, ErrorMessage = "Ingrese un precio válido.")]
        public decimal Precio { get; set; }

        [Required(ErrorMessage = "Seleccione la periodicidad.")]
        public string Periodicidad { get; set; } = "Mensual";

        [Display(Name = "Beneficios (uno por línea)")]
        public string Beneficios { get; set; } = string.Empty;

        [Display(Name = "Máximo de productos")]
        [Range(1, 10000, ErrorMessage = "La cantidad de productos debe estar entre 1 y 10000.")]
        public int? MaximoProductos { get; set; }

        public int CantidadSuscriptores { get; set; }
        public bool Activo { get; set; } = true;
    }

    public class SuscripcionActivaViewModel
    {
        public int Id { get; set; }
        public string Emprendimiento { get; set; } = string.Empty;
        public string Plan { get; set; } = string.Empty;
        public string FechaInicio { get; set; } = string.Empty;
        public string FechaVencimiento { get; set; } = string.Empty;
        public string Estado { get; set; } = "Vigente";
    }

    public class GestionSuscripcionesViewModel
    {
        public List<PlanSuscripcionViewModel> Planes { get; set; } = [];
        public List<SuscripcionActivaViewModel> Activas { get; set; } = [];
        public int TotalPorVencer { get; set; }
        public List<DetallePagoSinpeAdminViewModel> SolicitudesSinpe { get; set; } = new();
        public int TotalSolicitudesSinpePendientes { get; set; }
    }

    public class ProductoAdminViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Emprendimiento { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public string Estado { get; set; } = "Activo";
        public string Imagen { get; set; } = "/images/producto-1.jpg";
        public string FechaPublicacion { get; set; } = string.Empty;
        public int Reportes { get; set; }
        public string Descripcion { get; set; } = string.Empty;
    }

    public class ListadoProductosAdminViewModel
    {
        public string? Busqueda { get; set; }
        public string? FiltroCategoria { get; set; }
        public string? FiltroEstado { get; set; }
        public List<ProductoAdminViewModel> Productos { get; set; } = [];
    }
    public class ItemVentaAdminViewModel
    {
        public string Producto { get; set; } = "";
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }

    public class VentaAdminViewModel
    {
        public int Id { get; set; }
        public string NumeroOrden { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Emprendimiento { get; set; } = "";
        public string Fecha { get; set; } = "";
        public decimal Total { get; set; }
        public string Estado { get; set; } = "";
        public string EstadoPago { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = "";
        public string? NumeroReferenciaSinpe { get; set; }
        public List<ItemVentaAdminViewModel> Items { get; set; } = [];
        public string? MotivoCancelacion { get; set; }
    }

    public class ListadoVentasAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todas";
        public List<VentaAdminViewModel> Ventas { get; set; } = [];
        public decimal TotalVendido { get; set; }
        public int TotalOrdenes { get; set; }
        public int TotalPendientes { get; set; }
        public int TotalCanceladas { get; set; }
    }
    public class ParticipanteEventoAdminViewModel
    {
        public string Nombre { get; set; } = "";
        public string Emprendimiento { get; set; } = "";
        public string Correo { get; set; } = "";
        public string Estado { get; set; } = "";
    }

    public class EventoAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del evento es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = "";

        public string Fecha { get; set; } = "";

        [Required(ErrorMessage = "La fecha y hora de inicio son obligatorias.")]
        [Display(Name = "Fecha y hora de inicio")]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Fecha y hora de finalización")]
        public DateTime? FechaFin { get; set; }

        [Required(ErrorMessage = "La ubicación es obligatoria.")]
        [StringLength(250, ErrorMessage = "La ubicación no puede superar los 250 caracteres.")]
        [Display(Name = "Ubicación")]
        public string Ubicacion { get; set; } = "";

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(1500, ErrorMessage = "La descripción no puede superar los 1500 caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = "";

        [Required(ErrorMessage = "Seleccione una categoría.")]
        [Display(Name = "Categoría")]
        public int? IdCategoria { get; set; }

        [Display(Name = "Etiquetas")]
        public List<int> IdEtiquetas { get; set; } = new();

        [Range(1, 100000, ErrorMessage = "El cupo debe ser mayor a 0.")]
        [Display(Name = "Cupo total")]
        public int CupoTotal { get; set; }

        [Display(Name = "Imagen del evento")]
        public IFormFile? Imagen { get; set; }

        public string? ImagenUrl { get; set; }

        public int Inscritos { get; set; }

        public bool EsPasado { get; set; }

        public string Estado { get; set; } = "Programado";

        public bool QrGenerado { get; set; }

        [Display(Name = "Emprendimientos participantes")]
        public List<int> IdsEmprendimientos { get; set; } = [];

        public List<string> EmprendimientosAsignados { get; set; } = [];

        public List<ParticipanteEventoAdminViewModel> Participantes { get; set; } = [];
    }

    public class ListadoEventosAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todos";
        public List<EventoAdminViewModel> Eventos { get; set; } = [];
    }
    public class InscritoTallerAdminViewModel
    {
        public string Nombre { get; set; } = "";
        public string Correo { get; set; } = "";
        public string Estado { get; set; } = "";
        public string Fecha { get; set; } = "";
    }

    public class TallerAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del taller es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = "";

        public string Fecha { get; set; } = "";

        [Display(Name = "Fecha y hora de inicio")]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Fecha y hora de finalización")]
        public DateTime? FechaFin { get; set; }

        [StringLength(250, ErrorMessage = "La ubicación no puede superar los 250 caracteres.")]
        [Display(Name = "Ubicación")]
        public string? Ubicacion { get; set; }

        [StringLength(1500, ErrorMessage = "La descripción no puede superar los 1500 caracteres.")]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }
        // HU-73: La categoría es obligatoria para los talleres.
        [Display(Name = "Categoría")]
        public int? IdCategoria { get; set; }

        // HU-73: Etiquetas opcionales del taller.
        [Display(Name = "Etiquetas")]
        public List<int> IdEtiquetas { get; set; } = new();

        [Range(0, 100000, ErrorMessage = "El cupo máximo debe ser un número válido.")]
        [Display(Name = "Cupo máximo")]
        public int? CupoTotal { get; set; }

        [StringLength(150, ErrorMessage = "El nombre del responsable no puede superar los 150 caracteres.")]
        [Display(Name = "Persona responsable")]
        public string? ResponsableNombre { get; set; }

        [EmailAddress(ErrorMessage = "Ingrese un correo válido para el responsable.")]
        [StringLength(254)]
        [Display(Name = "Correo del responsable")]
        public string? ResponsableCorreo { get; set; }

        [StringLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
        [Display(Name = "Teléfono del responsable")]
        public string? ResponsableTelefono { get; set; }

        [Display(Name = "Imagen del taller")]
        public IFormFile? Imagen { get; set; }

        public string? ImagenUrl { get; set; }

        public string Estado { get; set; } = "Programado";
        public bool QrGenerado { get; set; }
        public bool EsPasado { get; set; }

        public int Inscritos { get; set; }
        public int CuposTotales => CupoTotal ?? 0;
        public int CuposDisponibles => Math.Max(CuposTotales - Inscritos, 0);

        public List<InscritoTallerAdminViewModel> ListaInscritos { get; set; } = [];
    }

    public class ListadoTalleresAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todos";
        public List<TallerAdminViewModel> Talleres { get; set; } = [];
    }
    public class RecompensaAdminViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public int CostoPuntos { get; set; }
        public bool Activa { get; set; } = true;
        public int CantidadCanjes { get; set; }
    }

    public class MovimientoPuntosAdminViewModel
    {
        public string Usuario { get; set; } = "";
        public string Tipo { get; set; } = "";
        public int Puntos { get; set; }
        public string Motivo { get; set; } = "";
        public string Fecha { get; set; } = "";
    }

    public class PuntosRecompensasAdminViewModel
    {
        public string Pestana { get; set; } = "Recompensas";

        public List<RecompensaAdminViewModel> Recompensas { get; set; } = [];

        public List<MovimientoPuntosAdminViewModel> Movimientos { get; set; } = [];

        // HU-40: Configuración de puntos por compra
        public decimal ColonesPorPunto { get; set; }
    }

    public class AjustarPuntosViewModel
    {
        public string Correo { get; set; } = "";
        public int Puntos { get; set; }
        public string Motivo { get; set; } = "";
    }
    public class AsistenteQrAdminViewModel
    {
        public string Nombre { get; set; } = "";
        public string Correo { get; set; } = "";
        public bool Presente { get; set; }
        public int IdUsuario { get; set; }
    }

    public class ActividadQrAdminViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Fecha { get; set; } = "";
        public bool QrGenerado { get; set; }
        public List<AsistenteQrAdminViewModel> Asistentes { get; set; } = [];
    }

}
