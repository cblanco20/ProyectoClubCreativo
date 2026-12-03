using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace ProyectoClubCreativo.Models.ViewModels.Admin
{
    // ---------- NOTIFICACIONES ----------
    public class NotificacionFormViewModel
    {
        [Required(ErrorMessage = "El título es obligatorio.")]
        [Display(Name = "Título")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El mensaje es obligatorio.")]
        [Display(Name = "Mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione el tipo de destinatario.")]
        [Display(Name = "Destinatario")]
        public string TipoDestinatario { get; set; } = "Todos";

        [Display(Name = "Correo del usuario")]
        public string? UsuarioDestino { get; set; }

        [Display(Name = "Grupo")]
        public string? GrupoDestino { get; set; }
    }

    public class NotificacionEnviadaViewModel
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Mensaje { get; set; } = "";
        public string Destinatario { get; set; } = "";
        public string Fecha { get; set; } = "";
        public int TotalDestinatarios { get; set; }
    }
    public class NotificacionRecibidaAdminViewModel
    {
        public long Id { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Mensaje { get; set; } = string.Empty;

        public string Tipo { get; set; } = string.Empty;

        public string Fecha { get; set; } = string.Empty;

        public bool Leida { get; set; }

        public string? TipoReferencia { get; set; }

        public int? IdReferencia { get; set; }
    }
    public class NotificacionesAdminViewModel
    {
        public string Pestana { get; set; } = "Enviar";

        public NotificacionFormViewModel Nueva { get; set; } = new();

        public List<NotificacionEnviadaViewModel> Historial { get; set; } = [];

        public List<NotificacionRecibidaAdminViewModel> Recibidas { get; set; } = [];

        public int CantidadNoLeidas { get; set; }

        public string Filtro { get; set; } = "todas";
    }

    // ---------- GALERÍAS ----------
    public class ImagenGaleriaViewModel
    {
        public int Id { get; set; }
        public string Url { get; set; } = "/images/logo.jpg";
        public string NombreArchivo { get; set; } = "";
    }

    public class GaleriaAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre de la galería es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        [Display(Name = "Nombre de la galería")]
        public string Nombre { get; set; } = "";

        [StringLength(800, ErrorMessage = "La descripción no puede superar los 800 caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = "";

        // Contenido relacionado con el formato "Evento:5", "Emprendimiento:3" o "Producto:9".
        [Required(ErrorMessage = "Seleccione el contenido relacionado.")]
        [Display(Name = "Contenido relacionado")]
        public string Contenido { get; set; } = "";

        // Etiqueta de solo lectura para el listado (Evento, Emprendimiento, Producto o General).
        public string Categoria { get; set; } = "";

        public string Estado { get; set; } = "Publicada";
        public string Portada { get; set; } = "/images/logo.jpg";
        public string FechaCreacion { get; set; } = "";
        public List<ImagenGaleriaViewModel> Imagenes { get; set; } = [];

        [Display(Name = "Imágenes")]
        public List<IFormFile> NuevasImagenes { get; set; } = [];

        public List<SelectListItem> Contenidos { get; set; } = [];
    }

    // ---------- NOTICIAS Y ANUNCIOS ----------
    public class NoticiaAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(180, ErrorMessage = "El título no puede superar los 180 caracteres.")]
        public string Titulo { get; set; } = "";

        [Required(ErrorMessage = "El contenido es obligatorio.")]
        public string Contenido { get; set; } = "";

        [Required(ErrorMessage = "Seleccione una categoría.")]
        public string Categoria { get; set; } = "Anuncio";

        public string Estado { get; set; } = "Borrador";
        public string Imagen { get; set; } = "/images/logo.jpg";
        public string Autor { get; set; } = "";
        public string FechaPublicacion { get; set; } = "";

        [Display(Name = "Imagen")]
        public IFormFile? ImagenArchivo { get; set; }
    }

    public class ListadoNoticiasAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todas";
        public List<NoticiaAdminViewModel> Noticias { get; set; } = [];
    }

    // ---------- REPORTES Y ESTADÍSTICAS ----------
    public class FiltroReporteViewModel
    {
        [Display(Name = "Reporte")]
        public string TipoReporte { get; set; } = "Ventas";

        [Display(Name = "Desde")]
        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Hasta")]
        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }

        [Display(Name = "Categoría")]
        public string? Categoria { get; set; }
    }

    public class FilaReporteViewModel
    {
        public string Columna1 { get; set; } = "";
        public string Columna2 { get; set; } = "";
        public string Columna3 { get; set; } = "";
        public string Columna4 { get; set; } = "";
    }

    public class ReporteAdminViewModel
    {
        public FiltroReporteViewModel Filtro { get; set; } = new();
        public List<PuntoGraficoViewModel> GraficoBarras { get; set; } = [];
        public List<PuntoGraficoViewModel> GraficoDona { get; set; } = [];
        public List<string> Columnas { get; set; } = [];
        public List<FilaReporteViewModel> Filas { get; set; } = [];
        public string Titulo { get; set; } = "";
        public bool Generado { get; set; }
        public List<string> Errores { get; set; } = [];
    }

    // ---------- ESTADÍSTICAS DE HECHO EN CR ----------
    public class FiltroEstadisticasViewModel
    {
        [Display(Name = "Desde")]
        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Hasta")]
        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }
    }

    public class EmprendimientoEstadisticaViewModel
    {
        public string Nombre { get; set; } = "";
        public int Productos { get; set; }
        public int UnidadesVendidas { get; set; }
        public decimal Ingresos { get; set; }
        public int Participaciones { get; set; }
    }

    public class EstadisticasHechoEnCrViewModel
    {
        public FiltroEstadisticasViewModel Filtro { get; set; } = new();
        public bool HayDatos { get; set; }
        public string FechaConsulta { get; set; } = "";
        public int EmprendimientosParticipantes { get; set; }
        public int ProductosPublicados { get; set; }
        public int ParticipacionesEventos { get; set; }
        public int UnidadesVendidas { get; set; }
        public decimal IngresosTotales { get; set; }
        public List<PuntoGraficoViewModel> VentasPorMes { get; set; } = [];
        public List<PuntoGraficoViewModel> UnidadesPorEmprendimiento { get; set; } = [];
        public List<EmprendimientoEstadisticaViewModel> Emprendimientos { get; set; } = [];
        public List<string> Errores { get; set; } = [];
    }

    // ---------- MODERACIÓN DE COMENTARIOS ----------
    public class ComentarioAdminViewModel
    {
        public long Id { get; set; }
        public string Autor { get; set; } = "";
        public string Contenido { get; set; } = "";
        public string Origen { get; set; } = "";
        public string ElementoRelacionado { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string Estado { get; set; } = "Visible";
        public int Reportes { get; set; }
        public string? MotivoEliminacion { get; set; }
    }

    public class ListadoComentariosAdminViewModel
    {
        public string? Busqueda { get; set; }
        public string FiltroEstado { get; set; } = "Todos";
        public string FiltroOrigen { get; set; } = "Todos";
        public List<ComentarioAdminViewModel> Comentarios { get; set; } = [];
    }

    // ---------- CATEGORÍAS Y ETIQUETAS ----------
    public class CategoriaAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = "";

        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "Seleccione el tipo.")]
        public string Tipo { get; set; } = "Categoria";

        public string Modulo { get; set; } = "Productos";

        public int ElementosAsociados { get; set; }
    }

    public class ListadoCategoriasAdminViewModel
    {
        public string FiltroTipo { get; set; } = "Categoria";
        public List<CategoriaAdminViewModel> Categorias { get; set; } = [];
    }

    public class ElementoAsociadoViewModel
    {
        public string Nombre { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Estado { get; set; } = "";
    }

    public class ElementosCategoriaViewModel
    {
        public CategoriaAdminViewModel Categoria { get; set; } = new();
        public List<ElementoAsociadoViewModel> Elementos { get; set; } = [];
    }

    // ---------- PROMOCIONES Y CAMPAÑAS ----------
    public class PromocionAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = "";

        [StringLength(1000, ErrorMessage = "La descripción no puede superar los 1000 caracteres.")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "Seleccione el tipo de descuento.")]
        [Display(Name = "Tipo de descuento")]
        public string TipoDescuento { get; set; } = "Porcentaje";

        [Required(ErrorMessage = "El valor del descuento es obligatorio.")]
        [Range(0.01, 1000000, ErrorMessage = "Ingrese un valor de descuento válido.")]
        [Display(Name = "Valor del descuento")]
        public decimal? ValorDescuento { get; set; }

        [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de inicio")]
        public DateTime? FechaInicio { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "La fecha de fin es obligatoria.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de fin")]
        public DateTime? FechaFin { get; set; } = DateTime.Today.AddDays(7);

        [Range(1, 1000000, ErrorMessage = "El límite de usos debe ser mayor que cero.")]
        [Display(Name = "Límite de usos")]
        public int? LimiteUsos { get; set; }

        [Display(Name = "Emprendimiento")]
        public int? IdEmprendimiento { get; set; }

        [Display(Name = "Producto")]
        public int? IdProducto { get; set; }

        [Display(Name = "Evento")]
        public int? IdEvento { get; set; }

        public string Estado { get; set; } = "Programada";
        public string Emprendimiento { get; set; } = "Todos";
        public int Usos { get; set; }
    }

    public class ListadoPromocionesAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todas";
        public List<PromocionAdminViewModel> Promociones { get; set; } = [];
    }

    // ---------- ENCUESTAS ----------
    public class OpcionPreguntaViewModel
    {
        public string Texto { get; set; } = "";
        public int Votos { get; set; }
    }

    public class PreguntaEncuestaViewModel
    {
        public string Texto { get; set; } = "";
        public string Tipo { get; set; } = "";
        public int Respuestas { get; set; }
        public decimal? Promedio { get; set; }
        public List<OpcionPreguntaViewModel> Opciones { get; set; } = [];
        public List<string> RespuestasTexto { get; set; } = [];
    }

    public class PreguntaFormViewModel
    {
        public string? Texto { get; set; }
        public string Tipo { get; set; } = "OpcionUnica";
        public bool Obligatoria { get; set; } = true;
        public string? OpcionesTexto { get; set; }
    }

    public class EncuestaAdminViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(200, ErrorMessage = "El título no puede superar los 200 caracteres.")]
        public string Titulo { get; set; } = "";

        [StringLength(1000, ErrorMessage = "La descripción no puede superar los 1000 caracteres.")]
        public string? Descripcion { get; set; }

        public string Estado { get; set; } = "Borrador";
        public string FechaCreacion { get; set; } = "";
        public int TotalRespuestas { get; set; }
        public int TotalPreguntas { get; set; }
        public string Asociada { get; set; } = "";
        public List<int> IdEventos { get; set; } = [];
        public List<int> IdTalleres { get; set; } = [];
        public List<PreguntaFormViewModel> Preguntas { get; set; } = [];
        public List<PreguntaEncuestaViewModel> Resultados { get; set; } = [];
    }

    public class ListadoEncuestasAdminViewModel
    {
        public string FiltroEstado { get; set; } = "Todas";
        public List<EncuestaAdminViewModel> Encuestas { get; set; } = [];
    }

    // ---------- SEGURIDAD Y AUDITORÍA ----------
    public class MovimientoBitacoraViewModel
    {
        public int Id { get; set; }
        public string Usuario { get; set; } = "";
        public string Accion { get; set; } = "";
        public string Modulo { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string DireccionIp { get; set; } = "";
        public string Detalle { get; set; } = "";
        public string Nivel { get; set; } = "informativa";
    }

    public class FiltroBitacoraViewModel
    {
        [Display(Name = "Usuario")]
        public string? Usuario { get; set; }

        [Display(Name = "Desde")]
        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Hasta")]
        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }

        [Display(Name = "Acción")]
        public string? Accion { get; set; }
    }

    public class IntentoFallidoViewModel
    {
        public string Correo { get; set; } = "";
        public string DireccionIp { get; set; } = "";
        public string Fecha { get; set; } = "";
        public int Intentos { get; set; }
        public bool Bloqueado { get; set; }
    }

    public class BitacoraAdminViewModel
    {
        public FiltroBitacoraViewModel Filtro { get; set; } = new();
        public List<MovimientoBitacoraViewModel> Movimientos { get; set; } = [];
        public List<AlertaAdminViewModel> Alertas { get; set; } = [];
        public List<IntentoFallidoViewModel> IntentosFallidos { get; set; } = [];
    }
}
