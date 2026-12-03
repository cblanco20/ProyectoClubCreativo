using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProyectoClubCreativo.Data;
using ProyectoClubCreativo.Models;
using ProyectoClubCreativo.Models.Entities;
using ProyectoClubCreativo.Models.ViewModels;
using ProyectoClubCreativo.Services;
using System.Text.Json;

namespace ProyectoClubCreativo.Controllers
{
    public class UsuarioController : Controller
    {
        private readonly ClubCreativoDbContext _context;
        private readonly PagoService _pagoService;
        private readonly NotificacionService _notificaciones;
        private readonly PromocionesService _promociones;
        private readonly AuditoriaService _auditoria;
        private readonly ILogger<UsuarioController> _logger;
        private readonly IWebHostEnvironment _environment;

        public UsuarioController(
      ClubCreativoDbContext context,
      PagoService pagoService,
      NotificacionService notificaciones,
      PromocionesService promociones,
      AuditoriaService auditoria,
      ILogger<UsuarioController> logger,
      IWebHostEnvironment environment)
        {
            _auditoria = auditoria;
            _promociones = promociones;
            _context = context;
            _pagoService = pagoService;
            _notificaciones = notificaciones;
            _logger = logger;
            _environment = environment;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IrAMisComprasDesdeAviso(long idNotificacion)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            // Solo se toca una notificación que pertenezca al usuario.
            Notificacione? notificacion = await _context.Notificaciones
                .FirstOrDefaultAsync(n =>
                    n.IdNotificacion == idNotificacion &&
                    n.IdUsuario == idUsuario.Value);

            if (notificacion is not null && !notificacion.Leida)
            {
                notificacion.Leida = true;
                notificacion.FechaLectura = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("MisCompras");
        }
        [HttpGet]
        public async Task<IActionResult> Panel()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Usuario? usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo"
                );

            if (usuario is null)
            {
                HttpContext.Session.Clear();

                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            DateTime ahora = DateTime.Now;
            int id = idUsuario.Value;
            ViewBag.AvisosPagoSinpe = await _context.Notificaciones
    .AsNoTracking()
    .Where(n =>
        n.IdUsuario == id &&
        !n.Leida &&
        n.Tipo == "Compra" &&
        n.NumeroOrden != null &&
        (n.Titulo == "Pago confirmado" ||
         n.Titulo == "Pedido cancelado"))
    .Join(
        _context.Ventas.Where(v =>
            v.IdUsuario == id &&
            v.MetodoPago == "SINPE Móvil" &&
            (v.EstadoPago == "Aprobado" ||
             v.EstadoPago == "Rechazado")),
        n => n.NumeroOrden,
        v => v.NumeroOrden,
        (n, v) => new AvisoPagoSinpeViewModel
        {
            IdNotificacion = n.IdNotificacion,
            NumeroOrden = v.NumeroOrden,
            EstadoPago = v.EstadoPago,
            TipoEntrega = v.TipoEntrega
        })
    .OrderByDescending(a => a.IdNotificacion)
    .Take(3)
    .ToListAsync();
            // Consultar el estado de la solicitud de emprendimiento.
            var solicitudEmprendimiento = await _context.Emprendimientos
                .AsNoTracking()
                .Where(e => e.IdUsuarioPropietario == id)
                .Select(e => new
                {
                    e.EstadoAprobacion,
                    e.NombreComercial,

                    MotivoRechazo = e.MotivosRechazos
                        .OrderByDescending(m => m.FechaRechazo)
                        .Select(m => m.Motivo)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            ViewBag.EstadoSolicitudEmprendimiento =
                solicitudEmprendimiento?.EstadoAprobacion;

            ViewBag.NombreSolicitudEmprendimiento =
                solicitudEmprendimiento?.NombreComercial;

            ViewBag.MotivoSolicitudEmprendimiento =
                solicitudEmprendimiento?.MotivoRechazo;

            var eventos = await _context.InscripcionesEventos
                .AsNoTracking()
                .Where(i =>
                    i.IdUsuario == id &&
                    i.Estado != "Cancelada" &&
                    i.IdEventoNavigation.FechaInicio >= ahora)
                .OrderBy(i => i.IdEventoNavigation.FechaInicio)
                .Take(3)
                .Select(i => new
                {
                    i.IdEventoNavigation.Nombre,
                    i.IdEventoNavigation.FechaInicio,
                    i.IdEventoNavigation.Ubicacion,
                    i.IdEventoNavigation.ImagenUrl
                })
                .ToListAsync();

            var talleres = await _context.InscripcionesTallers
                .AsNoTracking()
                .Where(i =>
                    i.IdUsuario == id &&
                    i.Estado != "Cancelada" &&
                    i.IdTallerNavigation.Estado == ReglasTalleres.Programado &&
                    i.IdTallerNavigation.FechaInicio != null &&
                    i.IdTallerNavigation.FechaInicio >= ahora)
                .OrderBy(i => i.IdTallerNavigation.FechaInicio)
                .Take(3)
                .Select(i => new
                {
                    i.IdTallerNavigation.Nombre,
                    FechaInicio = i.IdTallerNavigation.FechaInicio!.Value,
                    i.Estado
                })
                .ToListAsync();

            var pedidos = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.IdUsuario == id)
                .OrderByDescending(v => v.FechaVenta)
                .Take(3)
                .Select(v => new { v.NumeroOrden, v.FechaVenta, v.Total, v.Estado })
                .ToListAsync();

            var notificaciones = await _context.Notificaciones
                .AsNoTracking()
                .Where(n => n.IdUsuario == id)
                .OrderByDescending(n => n.FechaEnvio)
                .Take(3)
                .Select(n => new { n.Tipo, n.Mensaje, n.FechaEnvio })
                .ToListAsync();

            PanelUsuarioViewModel modelo = new()
            {
                NombreUsuario = usuario.Nombre,
                Correo = usuario.Correo,
                FotoPerfil = string.IsNullOrWhiteSpace(usuario.FotoPerfilUrl)
                    ? "/images/logo.jpg"
                    : usuario.FotoPerfilUrl,
                PuntosAcumulados = await _context.MovimientosPuntos
                    .Where(m => m.IdUsuario == id)
                    .SumAsync(m => (int?)m.Puntos) ?? 0,
                CantidadFavoritos = await _context.Favoritos
                    .CountAsync(f => f.IdUsuario == id),
                NotificacionesPendientes = await _context.Notificaciones
                    .CountAsync(n => n.IdUsuario == id && !n.Leida),

                ProximosEventos = eventos
                    .Select(e => new EventoUsuarioViewModel
                    {
                        Nombre = e.Nombre,
                        Fecha = e.FechaInicio.ToString("d 'de' MMMM", CulturaCr),
                        Ubicacion = e.Ubicacion,
                        Imagen = string.IsNullOrWhiteSpace(e.ImagenUrl)
                            ? "/images/hero-feria.jpg"
                            : e.ImagenUrl
                    })
                    .ToList(),

                TalleresReservados = talleres
                    .Select(x => new TallerUsuarioViewModel
                    {
                        Nombre = x.Nombre,
                        Fecha = x.FechaInicio.ToString("d 'de' MMMM", CulturaCr),
                        Hora = x.FechaInicio.ToString("h:mm tt", CulturaCr),
                        Estado = x.Estado
                    })
                    .ToList(),

                PedidosRecientes = pedidos
                    .Select(v => new PedidoUsuarioViewModel
                    {
                        NumeroOrden = v.NumeroOrden,
                        Fecha = v.FechaVenta.ToString("d 'de' MMMM 'de' yyyy", CulturaCr),
                        Total = v.Total,
                        Estado = v.Estado
                    })
                    .ToList(),

                Notificaciones = notificaciones
                    .Select(n => new NotificacionUsuarioViewModel
                    {
                        Tipo = n.Tipo,
                        Mensaje = n.Mensaje,
                        Fecha = n.FechaEnvio.ToString("dd/MM/yyyy"),
                        Icono = n.Tipo == "Compra"
                            ? "bi-bag-check"
                            : n.Tipo == "Evento"
                                ? "bi-calendar-event"
                                : n.Tipo == "Puntos"
                                    ? "bi-star-fill"
                                    : "bi-bell-fill"
                    })
                    .ToList()
            };

            return View(modelo);
        }

        [HttpGet]
        public async Task<IActionResult> Perfil()
        {
            int? idUsuario =
                HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction(
                    "IniciarSesion",
                    "Cuenta"
                );
            }

            Usuario? usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo"
                );

            if (usuario == null)
            {
                HttpContext.Session.Clear();

                return RedirectToAction(
                    "IniciarSesion",
                    "Cuenta"
                );
            }

            string apellidos = usuario.ApellidoPaterno;

            if (!string.IsNullOrWhiteSpace(usuario.ApellidoMaterno))
            {
                apellidos += " " + usuario.ApellidoMaterno;
            }

            PerfilUsuarioViewModel modelo = new()
            {
                IdUsuario = usuario.IdUsuario,
                SaldoPuntos = await _context.MovimientosPuntos
    .Where(m => m.IdUsuario == usuario.IdUsuario)
    .SumAsync(m => (int?)m.Puntos) ?? 0,

                CantidadFavoritos = await _context.Favoritos
    .CountAsync(f => f.IdUsuario == usuario.IdUsuario),
                Nombre = usuario.Nombre,
                Apellidos = apellidos,
                Correo = usuario.Correo,
                Telefono = usuario.Telefono ?? string.Empty,
                IdProvincia = usuario.IdProvincia ?? 0,

                FechaNacimiento =
                    usuario.FechaNacimiento.HasValue
                        ? usuario.FechaNacimiento.Value
                            .ToDateTime(TimeOnly.MinValue)
                        : null,

                FotoActual =
                    string.IsNullOrWhiteSpace(usuario.FotoPerfilUrl)
                        ? "/images/logo.jpg"
                        : usuario.FotoPerfilUrl,

                NotificacionesCompras = true,
                NotificacionesEventos = true,
                NotificacionesTalleres = true,
                NotificacionesPromociones = false,
                CanalCorreo = true,
                CanalPlataforma = true
            };

            await CargarProvinciasPerfilAsync(modelo);

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(
     PerfilUsuarioViewModel modelo)
        {
            int? idUsuario =
                HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction(
                    "IniciarSesion",
                    "Cuenta"
                );
            }

            Usuario? usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo"
                );

            if (usuario == null)
            {
                HttpContext.Session.Clear();

                return RedirectToAction(
                    "IniciarSesion",
                    "Cuenta"
                );
            }

            if (modelo.Fotografia is not null)
            {
                string[] extensionesPermitidas =
                [
                    ".jpg",
        ".jpeg",
        ".png",
        ".webp"
                ];

                string extension = Path
                    .GetExtension(modelo.Fotografia.FileName)
                    .ToLowerInvariant();

                const long tamanoMaximo = 3 * 1024 * 1024;

                if (!extensionesPermitidas.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(modelo.Fotografia),
                        "Seleccione una imagen JPG, PNG o WEBP."
                    );
                }
                else if (modelo.Fotografia.Length == 0)
                {
                    ModelState.AddModelError(
                        nameof(modelo.Fotografia),
                        "La fotografía seleccionada está vacía."
                    );
                }
                else if (modelo.Fotografia.Length > tamanoMaximo)
                {
                    ModelState.AddModelError(
                        nameof(modelo.Fotografia),
                        "La fotografía no puede superar los 3 MB."
                    );
                }
                else
                {
                    using var lector = new BinaryReader(
                        modelo.Fotografia.OpenReadStream()
                    );

                    byte[] encabezado = lector.ReadBytes(12);

                    bool imagenValida = extension switch
                    {
                        ".jpg" or ".jpeg" =>
                            encabezado.Length >= 3 &&
                            encabezado[0] == 0xFF &&
                            encabezado[1] == 0xD8 &&
                            encabezado[2] == 0xFF,

                        ".png" =>
                            encabezado.Length >= 8 &&
                            encabezado.Take(8).SequenceEqual(
                                new byte[]
                                {
                        0x89, 0x50, 0x4E, 0x47,
                        0x0D, 0x0A, 0x1A, 0x0A
                                }
                            ),

                        ".webp" =>
                            encabezado.Length >= 12 &&
                            encabezado[0] == 0x52 &&
                            encabezado[1] == 0x49 &&
                            encabezado[2] == 0x46 &&
                            encabezado[3] == 0x46 &&
                            encabezado[8] == 0x57 &&
                            encabezado[9] == 0x45 &&
                            encabezado[10] == 0x42 &&
                            encabezado[11] == 0x50,

                        _ => false
                    };

                    if (!imagenValida)
                    {
                        ModelState.AddModelError(
                            nameof(modelo.Fotografia),
                            "El archivo seleccionado no corresponde al formato de imagen indicado."
                        );
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(modelo.NuevaContrasena) &&
                string.IsNullOrWhiteSpace(modelo.ConfirmarContrasena))
            {
                ModelState.AddModelError(
                    nameof(modelo.ConfirmarContrasena),
                    "Debe confirmar la nueva contraseña."
                );
            }

            string correoNormalizado =
                modelo.Correo?.Trim().ToLowerInvariant()
                ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(correoNormalizado))
            {
                bool correoEnUso = await _context.Usuarios
                    .AnyAsync(u =>
                        u.Correo.ToLower() == correoNormalizado &&
                        u.IdUsuario != usuario.IdUsuario
                    );

                if (correoEnUso)
                {
                    ModelState.AddModelError(
                        nameof(modelo.Correo),
                        "Ya existe otra cuenta registrada con este correo electrónico."
                    );
                }
            }

            bool provinciaExiste = await _context.Provincias
                .AnyAsync(p =>
                    p.IdProvincia == modelo.IdProvincia
                );

            if (!provinciaExiste)
            {
                ModelState.AddModelError(
                    nameof(modelo.IdProvincia),
                    "La provincia seleccionada no es válida."
                );
            }

            if (!ModelState.IsValid)
            {
                modelo.SaldoPuntos = await _context.MovimientosPuntos
                    .Where(m => m.IdUsuario == usuario.IdUsuario)
                    .SumAsync(m => (int?)m.Puntos) ?? 0;

                modelo.CantidadFavoritos = await _context.Favoritos
                    .CountAsync(f => f.IdUsuario == usuario.IdUsuario);

                modelo.FotoActual =
                    string.IsNullOrWhiteSpace(usuario.FotoPerfilUrl)
                        ? "/images/logo.jpg"
                        : usuario.FotoPerfilUrl;

                await CargarProvinciasPerfilAsync(modelo);

                return View(modelo);
            }

            string[] apellidos = modelo.Apellidos
                .Trim()
                .Split(
                    ' ',
                    2,
                    StringSplitOptions.RemoveEmptyEntries
                );

            string apellidoPaterno = apellidos[0];

            string? apellidoMaterno =
                apellidos.Length > 1
                    ? apellidos[1]
                    : null;

            if (modelo.Fotografia is not null &&
    modelo.Fotografia.Length > 0)
            {
                string carpetaPerfiles = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "perfiles"
                );

                Directory.CreateDirectory(carpetaPerfiles);

                string extension = Path
                    .GetExtension(modelo.Fotografia.FileName)
                    .ToLowerInvariant();

                string nombreArchivo = $"{Guid.NewGuid()}{extension}";

                string rutaArchivo = Path.Combine(
                    carpetaPerfiles,
                    nombreArchivo
                );

                using (var stream = new FileStream(
                    rutaArchivo, FileMode.CreateNew))
                {
                    await modelo.Fotografia.CopyToAsync(stream);
                }

                usuario.FotoPerfilUrl =
                    $"/uploads/perfiles/{nombreArchivo}";
            }

            usuario.Nombre = modelo.Nombre.Trim();
            usuario.ApellidoPaterno = apellidoPaterno;
            usuario.ApellidoMaterno = apellidoMaterno;
            usuario.Correo = correoNormalizado;
            usuario.Telefono = modelo.Telefono.Trim();
            usuario.IdProvincia = modelo.IdProvincia;

            usuario.FechaNacimiento =
                modelo.FechaNacimiento.HasValue
                    ? DateOnly.FromDateTime(
                        modelo.FechaNacimiento.Value
                    )
                    : null;

            if (!string.IsNullOrWhiteSpace(modelo.NuevaContrasena))
            {
                usuario.ContrasenaHash =
                    BCrypt.Net.BCrypt.HashPassword(
                        modelo.NuevaContrasena
                    );

                _auditoria.Agregar(
                    "Cuentas",
                    "CambioContrasena",
                    "Usuarios",
                    usuario.IdUsuario.ToString(),
                    $"{usuario.Nombre} cambió su contraseña desde el perfil.",
                    "Advertencia",
                    usuario.IdUsuario);
            }

            await _context.SaveChangesAsync();

            HttpContext.Session.SetString(
                "NombreUsuario",
                usuario.Nombre
            );

            HttpContext.Session.SetString(
                "CorreoUsuario",
                usuario.Correo
            );

            TempData["MensajePerfil"] =
                "Tus datos personales se actualizaron correctamente.";

            return RedirectToAction(nameof(Perfil));
        }

        public IActionResult CerrarSesion()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("IniciarSesion", "Cuenta");
        }

        [HttpGet]
        public async Task<IActionResult> MisCompras(
            DateTime? fechaInicio,
            DateTime? fechaFin,
            int? idEmprendimiento)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var consulta = _context.Ventas
                .AsNoTracking()
                .Where(v => v.IdUsuario == idUsuario.Value);

            if (fechaInicio.HasValue)
            {
                consulta = consulta.Where(v =>
                    v.FechaVenta >= fechaInicio.Value.Date);
            }

            if (fechaFin.HasValue)
            {
                DateTime fechaLimite = fechaFin.Value.Date.AddDays(1);

                consulta = consulta.Where(v =>
                    v.FechaVenta < fechaLimite);
            }

            if (idEmprendimiento.HasValue)
            {
                consulta = consulta.Where(v =>
                    v.VentaDetalles.Any(d =>
                        d.IdProductoNavigation.IdEmprendimiento
                            == idEmprendimiento.Value));
            }

            var ventas = await consulta
                .OrderByDescending(v => v.FechaVenta)
                .ToListAsync();

            var modelo = ventas.Select(v => new CompraUsuarioViewModel
            {
                NumeroOrden = v.NumeroOrden,
                Fecha = v.FechaVenta,
                Total = v.Total,
                Estado = v.Estado,
                MetodoEntrega = v.TipoEntrega == "Domicilio"
                    ? "Envío a domicilio"
                    : "Retiro"
            }).ToList();

            var emprendimientos = await _context.VentaDetalles
                .AsNoTracking()
                .Where(d =>
                    d.IdVentaNavigation.IdUsuario == idUsuario.Value)
                .Select(d => new
                {
                    Id = d.IdProductoNavigation.IdEmprendimiento,
                    Nombre = d.IdProductoNavigation
                        .IdEmprendimientoNavigation.NombreComercial
                })
                .Distinct()
                .OrderBy(e => e.Nombre)
                .ToListAsync();

            ViewBag.Emprendimientos = new SelectList(
                emprendimientos,
                "Id",
                "Nombre",
                idEmprendimiento);

            ViewBag.FechaInicio = fechaInicio?.ToString("yyyy-MM-dd");
            ViewBag.FechaFin = fechaFin?.ToString("yyyy-MM-dd");
            ViewBag.IdEmprendimiento = idEmprendimiento;

            return View(modelo);
        }





        [HttpGet]
        public async Task<IActionResult> DetalleCompra(string id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var venta = await _context.Ventas
                .AsNoTracking()
                .Include(v => v.VentaDetalles)
                    .ThenInclude(d => d.IdProductoNavigation)
                        .ThenInclude(p => p.ProductoImagene)
                .Include(v => v.VentaDetalles)
                    .ThenInclude(d => d.IdProductoNavigation)
                        .ThenInclude(p => p.IdEmprendimientoNavigation)
                .FirstOrDefaultAsync(v =>
                    v.NumeroOrden == id &&
                    v.IdUsuario == idUsuario.Value);

            if (venta == null)
            {
                return NotFound();
            }

            int puntosGanados = await _context.MovimientosPuntos
     .AsNoTracking()
     .Where(m =>
         m.IdVenta == venta.IdVenta &&
         m.IdUsuario == idUsuario.Value &&
         (m.TipoMovimiento == "Acumulacion" ||
          m.TipoMovimiento == "Reversion"))
     .SumAsync(m => (int?)m.Puntos) ?? 0;

            DetalleCompraUsuarioViewModel modelo = new()
            {
                NumeroOrden = venta.NumeroOrden,
                Fecha = venta.FechaVenta,
                MetodoPago = venta.MetodoPago,
                EstadoPago = venta.EstadoPago,
                TipoEntrega = venta.TipoEntrega,
                Estado = venta.Estado,

                MetodoEntrega = venta.TipoEntrega == "Domicilio"
                    ? "Entrega a domicilio"
                    : "Retiro",

                DireccionEntrega = venta.TipoEntrega == "Domicilio"
                    ? venta.DireccionEntrega ?? ""
                    : "Punto de retiro por coordinar",

                Subtotal = venta.Subtotal,
                Descuento = venta.Descuento,
                Total = venta.Total,
                PuntosGanados = puntosGanados,

                Productos = venta.VentaDetalles.Select(d =>
     new ProductoCompraViewModel
     {
                        IdProducto = d.IdProducto,
                        Nombre = d.IdProductoNavigation.Nombre,
                        Emprendimiento =
                            d.IdProductoNavigation
                                .IdEmprendimientoNavigation
                                .NombreComercial,

        Imagen = d.IdProductoNavigation
    .ProductoImagene?.UrlImagen ?? "/images/logo.jpg",

        Cantidad = d.Cantidad,
                        Precio = d.PrecioUnitario
                    }).ToList()
            };

            List<int> idsProductosCompra = modelo.Productos
    .Select(p => p.IdProducto)
    .ToList();

            List<ComentariosResena> resenasPrevias =
                await _context.ComentariosResenas
                    .AsNoTracking()
                    .Where(c =>
                        c.IdUsuario == idUsuario.Value &&
                        c.IdProducto != null &&
                        idsProductosCompra.Contains(c.IdProducto.Value) &&
                        c.Estado != "Eliminado")
                    .ToListAsync();

            foreach (ProductoCompraViewModel producto in modelo.Productos)
            {
                ComentariosResena? resenaPrevia =
                    resenasPrevias.FirstOrDefault(r =>
                        r.IdProducto == producto.IdProducto);

                producto.IdResena = resenaPrevia?.IdComentario;
                producto.ValoracionPrevia = resenaPrevia?.Valoracion;
                producto.ComentarioPrevio = resenaPrevia?.Contenido;
            }
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalificarProducto(
    ResenaProductoViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (!ModelState.IsValid)
            {
                return RegresarConErrorResena(
                    modelo,
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .First());
            }

            string[] estadosCalificables =
 {
                "Pagada", "En preparacion", "Enviada", "Entregada"
            };

            bool compraCalificable = await _context.VentaDetalles
                .AnyAsync(d =>
                    d.IdProducto == modelo.IdProducto &&
                    d.IdVentaNavigation.NumeroOrden == modelo.NumeroOrden &&
                    d.IdVentaNavigation.IdUsuario == idUsuario.Value &&
                    estadosCalificables.Contains(d.IdVentaNavigation.Estado));

            if (!compraCalificable)
            {
                return RegresarConErrorResena(
                    modelo,
                    "Solo puedes calificar productos de compras con pago confirmado.");
            }

            string contenido = modelo.Contenido?.Trim() ?? string.Empty;

            ComentariosResena? resena =
                await _context.ComentariosResenas
                    .FirstOrDefaultAsync(c =>
                        c.IdUsuario == idUsuario.Value &&
                        c.IdProducto == modelo.IdProducto &&
                        c.Estado != "Eliminado");

            bool esEdicion = resena is not null;

            if (resena is null)
            {
                resena = new ComentariosResena
                {
                    IdUsuario = idUsuario.Value,
                    IdProducto = modelo.IdProducto,
                    Contenido = contenido,
                    Valoracion = modelo.Valoracion,
                    Estado = "Visible",
                    CantidadReportes = 0,
                    FechaPublicacion = DateTime.Now
                };

                _context.ComentariosResenas.Add(resena);
            }
            else
            {
                resena.Valoracion = modelo.Valoracion;
                resena.Contenido = contenido;
                resena.FechaEdicion = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["MensajeCompra"] = esEdicion
                ? "Tu reseña fue actualizada correctamente."
                : "¡Gracias! Tu calificación se registró correctamente.";

            return RedirectToAction(
                nameof(DetalleCompra),
                new { id = modelo.NumeroOrden });
        }


        private IActionResult RegresarConErrorResena(
            ResenaProductoViewModel modelo,
            string mensaje)
        {
            TempData["ErrorResena"] = mensaje;
            TempData["ResenaIdProducto"] = modelo.IdProducto;
            TempData["ResenaContenido"] = modelo.Contenido ?? string.Empty;

            return RedirectToAction(
                nameof(DetalleCompra),
                new { id = modelo.NumeroOrden });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalificarEvento(
    ResenaEventoViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }


            if (string.IsNullOrWhiteSpace(modelo.Contenido))
            {
                ModelState.AddModelError(
                    nameof(modelo.Contenido),
                    "Debe escribir un comentario.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorResena"] =
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .FirstOrDefault() ?? "Revisá la información de la reseña.";

                return RedirectToAction(
                    "DetalleEvento", "Home",
                    new { id = modelo.IdEvento });
            }

            var evento = await _context.Eventos
                .AsNoTracking()
                .Where(e => e.IdEvento == modelo.IdEvento)
                .Select(e => new
                {
                    e.FechaInicio,
                    e.FechaFin,
                    e.Estado
                })
                .FirstOrDefaultAsync();

            if (evento == null)
            {
                return NotFound();
            }

            if (evento.Estado != "Programado" &&
                evento.Estado != "Activo" &&
                evento.Estado != "Finalizado")
            {
                TempData["ErrorResena"] =
                    "Este evento no está disponible para recibir reseñas.";

                return RedirectToAction(
                    "Eventos", "Home",
                    new { estado = "finalizados" });
            }

            if ((evento.FechaFin ?? evento.FechaInicio) >= DateTime.Now)
            {
                TempData["ErrorResena"] =
                    "Podés calificar este evento después de que finalice.";

                return RedirectToAction(
                    "DetalleEvento", "Home",
                    new { id = modelo.IdEvento });
            }

            bool inscrito = await _context.InscripcionesEventos
                .AnyAsync(i =>
                    i.IdEvento == modelo.IdEvento &&
                    i.IdUsuario == idUsuario.Value &&
                    i.Estado == "Confirmada");

            if (!inscrito)
            {
                TempData["ErrorResena"] =
                    "Solo podés calificar eventos en los que estés inscrito.";

                return RedirectToAction(
                    "DetalleEvento", "Home",
                    new { id = modelo.IdEvento });
            }

            ComentariosResena? resena = await _context.ComentariosResenas
                .FirstOrDefaultAsync(c =>
                    c.IdUsuario == idUsuario.Value &&
                    c.IdEvento == modelo.IdEvento &&
                    c.IdProducto == null &&
                    c.IdEmprendimiento == null &&
                    c.Estado != "Eliminado");

            bool esEdicion = resena != null;

            if (resena == null)
            {
                resena = new ComentariosResena
                {
                    IdUsuario = idUsuario.Value,
                    IdEvento = modelo.IdEvento,
                    Contenido = modelo.Contenido?.Trim() ?? string.Empty,
                    Valoracion = modelo.Valoracion,
                    Estado = "Visible",
                    CantidadReportes = 0,
                    FechaPublicacion = DateTime.Now
                };

                _context.ComentariosResenas.Add(resena);
            }
            else
            {
                resena.Contenido = modelo.Contenido?.Trim() ?? string.Empty;
                resena.Valoracion = modelo.Valoracion;
                resena.FechaEdicion = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["MensajeResena"] = esEdicion
                ? "Tu reseña del evento se actualizó correctamente."
                : "¡Gracias! Tu reseña del evento se publicó correctamente.";

            return RedirectToAction(
                "DetalleEvento", "Home",
                new { id = modelo.IdEvento });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalificarEmprendimiento(
    ResenaEmprendimientoViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }


            if (string.IsNullOrWhiteSpace(modelo.Contenido))
            {
                ModelState.AddModelError(
                    nameof(modelo.Contenido),
                    "Debe escribir un comentario.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorResena"] =
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .FirstOrDefault() ?? "Revisá la información de la reseña.";

                return RedirectToAction(
                    "DetalleEmprendimiento", "Home",
                    new { id = modelo.IdEmprendimiento });
            }

            bool existeEmprendimiento = await _context.Emprendimientos
                .AsNoTracking()
                .AnyAsync(e =>
                    e.IdEmprendimiento == modelo.IdEmprendimiento &&
                    e.Activo &&
                    e.EstadoAprobacion == "Aprobado");

            if (!existeEmprendimiento)
            {
                return NotFound();
            }

            ComentariosResena? resena = await _context.ComentariosResenas
                .FirstOrDefaultAsync(c =>
                    c.IdUsuario == idUsuario.Value &&
                    c.IdEmprendimiento == modelo.IdEmprendimiento &&
                    c.IdProducto == null &&
                    c.IdEvento == null &&
                    c.Estado != "Eliminado");

            bool esEdicion = resena != null;

            if (resena == null)
            {
                resena = new ComentariosResena
                {
                    IdUsuario = idUsuario.Value,
                    IdEmprendimiento = modelo.IdEmprendimiento,
                    Contenido = modelo.Contenido?.Trim() ?? string.Empty,
                    Valoracion = modelo.Valoracion,
                    Estado = "Visible",
                    CantidadReportes = 0,
                    FechaPublicacion = DateTime.Now
                };

                _context.ComentariosResenas.Add(resena);
            }
            else
            {
                resena.Contenido = modelo.Contenido?.Trim() ?? string.Empty;
                resena.Valoracion = modelo.Valoracion;
                resena.FechaEdicion = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["MensajeResena"] = esEdicion
                ? "Tu reseña del emprendimiento se actualizó correctamente."
                : "¡Gracias! Tu reseña del emprendimiento se publicó correctamente.";

            return RedirectToAction(
                "DetalleEmprendimiento", "Home",
                new { id = modelo.IdEmprendimiento });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarResenaEmprendimiento(
    int idEmprendimiento)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            ComentariosResena? resena = await _context.ComentariosResenas
                .FirstOrDefaultAsync(c =>
                    c.IdEmprendimiento == idEmprendimiento &&
                    c.IdUsuario == idUsuario.Value &&
                    c.IdProducto == null &&
                    c.IdEvento == null &&
                    c.Estado == "Visible");

            if (resena == null)
            {
                TempData["ErrorResena"] =
                    "No se encontró una reseña tuya para eliminar.";

                return RedirectToAction(
                    "DetalleEmprendimiento",
                    "Home",
                    new { id = idEmprendimiento });
            }

            // Eliminación lógica: conservamos el registro en la base de datos.
            resena.Estado = "Eliminado";

            await _context.SaveChangesAsync();

            TempData["MensajeResena"] =
                "Tu reseña se eliminó correctamente.";

            return RedirectToAction(
                "DetalleEmprendimiento",
                "Home",
                new { id = idEmprendimiento });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarResena(
    long idComentario,
    string? numeroOrden,
    string? origen)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            ComentariosResena? resena = await _context.ComentariosResenas
                .FirstOrDefaultAsync(c =>
                    c.IdComentario == idComentario &&
                    c.IdUsuario == idUsuario.Value &&
                    c.Estado != "Eliminado");

            if (resena == null)
            {
                return NotFound();
            }

            int? idEvento = resena.IdEvento;
            int? idEmprendimiento = resena.IdEmprendimiento;
            int? idProducto = resena.IdProducto;

            resena.Estado = "Eliminado";
            resena.FechaEdicion = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["MensajeResena"] =
                "Tu reseña se eliminó correctamente.";
            if (origen == "Comentarios")
            {
                return RedirectToAction(nameof(Comentarios));
            }

            if (idEvento.HasValue)
            {
                return RedirectToAction(
                    "DetalleEvento", "Home",
                    new { id = idEvento.Value });
            }

            if (idEmprendimiento.HasValue)
            {
                return RedirectToAction(
                    "DetalleEmprendimiento", "Home",
                    new { id = idEmprendimiento.Value });
            }

            if (idProducto.HasValue)
            {
                if (!string.IsNullOrWhiteSpace(numeroOrden))
                {
                    bool perteneceCompra = await _context.Ventas
                        .AnyAsync(v =>
                            v.NumeroOrden == numeroOrden &&
                            v.IdUsuario == idUsuario.Value &&
                            v.VentaDetalles.Any(d =>
                                d.IdProducto == idProducto.Value));

                    if (perteneceCompra)
                    {
                        TempData["MensajeCompra"] =
                            "Tu reseña se eliminó correctamente.";

                        return RedirectToAction(
                            nameof(DetalleCompra),
                            new { id = numeroOrden });
                    }
                }

                return RedirectToAction(
                    "DetalleProducto", "Home",
                    new { id = idProducto.Value });
            }

            return RedirectToAction("Index", "Home");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarFavoritoProducto(int idProducto)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool productoExiste = await _context.Productos
                .AnyAsync(p =>
                    p.IdProducto == idProducto &&
                    p.TipoPublicacion == "Producto" &&
                    p.Estado == "Publicado");

            if (!productoExiste)
            {
                return NotFound();
            }

            bool yaEsFavorito = await _context.Favoritos
                .AnyAsync(f =>
                    f.IdUsuario == idUsuario.Value &&
                    f.IdProducto == idProducto);

            if (yaEsFavorito)
            {
                TempData["MensajeFavorito"] =
                    "Este producto ya se encuentra en tus favoritos.";

                return RedirectToAction(
                    "DetalleProducto",
                    "Home",
                    new { id = idProducto });
            }

            Favorito favorito = new()
            {
                IdUsuario = idUsuario.Value,
                IdProducto = idProducto,
                FechaRegistro = DateTime.Now
            };

            _context.Favoritos.Add(favorito);
            await _context.SaveChangesAsync();

            TempData["MensajeFavorito"] =
                "Producto agregado a favoritos correctamente.";

            return RedirectToAction(
                "DetalleProducto",
                "Home",
                new { id = idProducto });
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarEmprendimientoFavorito(int idEmprendimiento)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool emprendimientoExiste = await _context.Emprendimientos
                .AnyAsync(e =>
                    e.IdEmprendimiento == idEmprendimiento &&
                    e.EstadoAprobacion == "Aprobado" &&
                    e.Activo);

            if (!emprendimientoExiste)
            {
                return NotFound();
            }

            bool yaEsFavorito = await _context.Favoritos
                .AnyAsync(f =>
                    f.IdUsuario == idUsuario.Value &&
                    f.IdEmprendimiento == idEmprendimiento);

            if (yaEsFavorito)
            {
                TempData["MensajeFavorito"] =
                    "Este emprendimiento ya se encuentra en tus favoritos.";

                return RedirectToAction(
                    "DetalleEmprendimiento",
                    "Home",
                    new { id = idEmprendimiento });
            }

            Favorito favorito = new()
            {
                IdUsuario = idUsuario.Value,
                IdEmprendimiento = idEmprendimiento,
                FechaRegistro = DateTime.Now
            };

            _context.Favoritos.Add(favorito);
            await _context.SaveChangesAsync();

            TempData["MensajeFavorito"] =
                "Emprendimiento agregado a favoritos correctamente.";

            return RedirectToAction(
                "DetalleEmprendimiento",
                "Home",
                new { id = idEmprendimiento });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarEventoFavorito(int idEvento)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool eventoExiste = await _context.Eventos
                .AnyAsync(e => e.IdEvento == idEvento);

            if (!eventoExiste)
            {
                return NotFound();
            }

            bool yaEsFavorito = await _context.Favoritos
                .AnyAsync(f =>
                    f.IdUsuario == idUsuario.Value &&
                    f.IdEvento == idEvento);

            if (yaEsFavorito)
            {
                TempData["MensajeFavorito"] =
                    "Este evento ya se encuentra en tus favoritos.";

                return RedirectToAction(
                    "DetalleEvento",
                    "Home",
                    new { id = idEvento });
            }

            Favorito favorito = new()
            {
                IdUsuario = idUsuario.Value,
                IdEvento = idEvento,
                FechaRegistro = DateTime.Now
            };

            _context.Favoritos.Add(favorito);
            await _context.SaveChangesAsync();

            TempData["MensajeFavorito"] =
                "Evento agregado a favoritos correctamente.";

            return RedirectToAction(
                "DetalleEvento",
                "Home",
                new { id = idEvento });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarTallerFavorito(int idTaller)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool tallerExiste = await _context.Talleres
                .AnyAsync(t => t.IdTaller == idTaller);

            if (!tallerExiste)
            {
                return NotFound();
            }

            bool yaEsFavorito = await _context.Favoritos
                .AnyAsync(f =>
                    f.IdUsuario == idUsuario.Value &&
                    f.IdTaller == idTaller);

            if (yaEsFavorito)
            {
                TempData["MensajeFavorito"] =
                    "Este taller ya se encuentra en tus favoritos.";

                return RedirectToAction(
                    "DetalleTaller",
                    "Home",
                    new { id = idTaller });
            }

            Favorito favorito = new()
            {
                IdUsuario = idUsuario.Value,
                IdTaller = idTaller,
                FechaRegistro = DateTime.Now
            };

            _context.Favoritos.Add(favorito);
            await _context.SaveChangesAsync();

            TempData["MensajeFavorito"] =
                "Taller agregado a favoritos correctamente.";

            return RedirectToAction(
                "DetalleTaller",
                "Home",
                new { id = idTaller });
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarFavorito(string tipo, int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Favorito? favorito = await _context.Favoritos
                .FirstOrDefaultAsync(f =>
                    f.IdUsuario == idUsuario.Value &&
                    (
                        (tipo == "Producto" && f.IdProducto == id) ||
                        (tipo == "Emprendimiento" && f.IdEmprendimiento == id) ||
                        (tipo == "Evento" && f.IdEvento == id) ||
                        (tipo == "Taller" && f.IdTaller == id)
                    ));

            if (favorito == null)
            {
                TempData["ErrorFavoritos"] =
                    "No se encontró el elemento en tus favoritos.";

                return RedirectToAction(nameof(Favoritos));
            }

            _context.Favoritos.Remove(favorito);
            await _context.SaveChangesAsync();

            TempData["MensajeFavoritos"] =
                "El elemento se eliminó de tus favoritos correctamente.";

            return RedirectToAction(nameof(Favoritos));
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarAlCarrito(int idProducto)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var producto = await _context.Productos
    .AsNoTracking()
    .Include(p => p.ProductoImagene)
    .Include(p => p.IdEmprendimientoNavigation)
    .FirstOrDefaultAsync(p => p.IdProducto == idProducto);

            if (producto == null ||
                producto.TipoPublicacion != "Producto" ||
                producto.Estado != "Publicado" ||
                producto.StockActual <= 0)
            {
                TempData["ErrorCarrito"] =
                    "Este producto no está disponible para la compra.";

                return RedirectToAction(
                    "DetalleProducto",
                    "Home",
                    new { id = idProducto });
            }

            var carrito = ObtenerCarrito();

            var productoEnCarrito = carrito
                .FirstOrDefault(p => p.IdProducto == producto.IdProducto);

            int cantidadActual = productoEnCarrito?.Cantidad ?? 0;

            if (cantidadActual >= producto.StockActual)
            {
                TempData["ErrorCarrito"] =
                    "No puedes agregar más unidades de las disponibles.";

                return RedirectToAction(
                    "DetalleProducto",
                    "Home",
                    new { id = idProducto });
            }

            if (productoEnCarrito != null)
            {
                productoEnCarrito.Cantidad++;
            }
            else
            {

                carrito.Add(new ProductoCompraViewModel
                {
                    IdProducto = producto.IdProducto,
                    Nombre = producto.Nombre,
                    Precio = producto.Precio,
                    Cantidad = 1,
                    Imagen = producto.ProductoImagene?.UrlImagen
                        ?? "/images/logo.jpg",
                    Emprendimiento =
                        producto.IdEmprendimientoNavigation?.NombreComercial
                        ?? "Emprendimiento"
                });

            }

            GuardarCarrito(carrito);

            TempData["MensajeCarrito"] =
                "Producto agregado al carrito correctamente.";

            return RedirectToAction(nameof(Carrito));

        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarDelCarrito(int idProducto)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var carrito = ObtenerCarrito();

            carrito.RemoveAll(p => p.IdProducto == idProducto);

            GuardarCarrito(carrito);

            TempData["MensajeCarrito"] =
                "Producto eliminado del carrito correctamente.";

            return RedirectToAction(nameof(Carrito));
        }


        private async Task<decimal> CalcularDescuentoCarritoAsync(IEnumerable<ProductoCompraViewModel> carrito)
        {
            List<ProductoCompraViewModel> items = carrito.ToList();
            List<int> ids = items.Select(p => p.IdProducto).ToList();

            Dictionary<int, decimal> precios = await _context.Productos
                .AsNoTracking()
                .Where(p => ids.Contains(p.IdProducto))
                .ToDictionaryAsync(p => p.IdProducto, p => p.Precio);

            ResultadoDescuento resultado = await _promociones.CalcularAsync(
                items
                    .Where(p => precios.ContainsKey(p.IdProducto))
                    .Select(p => (p.IdProducto, precios[p.IdProducto], p.Cantidad)));

            return resultado.Descuento;
        }

        private List<ProductoCompraViewModel> ObtenerCarrito()
        {
            string? carritoJson =
                HttpContext.Session.GetString("CarritoProductos");

            if (string.IsNullOrEmpty(carritoJson))
            {
                return new List<ProductoCompraViewModel>();
            }

            return JsonSerializer.Deserialize<List<ProductoCompraViewModel>>(
                carritoJson
            ) ?? new List<ProductoCompraViewModel>();
        }

        private void GuardarCarrito(List<ProductoCompraViewModel> productos)
        {
            string carritoJson = JsonSerializer.Serialize(productos);

            HttpContext.Session.SetString(
                "CarritoProductos",
                carritoJson
            );
        }


        private async Task<bool> DescontarInventarioAsync(
            int idProducto,
            int cantidad)
        {
            if (cantidad <= 0)
            {
                return false;
            }

            int filasActualizadas = await _context.Productos
                .Where(p =>
                    p.IdProducto == idProducto &&
                    p.TipoPublicacion == "Producto" &&
                    p.Estado == "Publicado" &&
                    p.StockActual >= cantidad)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        p => p.StockActual,
                        p => p.StockActual - cantidad
                    )
                );

            return filasActualizadas == 1;
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarCantidadCarrito(
            int idProducto, int cambio)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var carrito = ObtenerCarrito();

            var productoCarrito = carrito
                .FirstOrDefault(p => p.IdProducto == idProducto);

            if (productoCarrito == null)
            {
                return RedirectToAction(nameof(Carrito));
            }

            if (cambio != 1 && cambio != -1)
            {
                return BadRequest();
            }

            int nuevaCantidad = productoCarrito.Cantidad + cambio;

            if (nuevaCantidad < 1)
            {
                TempData["ErrorCarrito"] =
                    "La cantidad mínima es una unidad.";

                return RedirectToAction(nameof(Carrito));
            }

            var producto = await _context.Productos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdProducto == idProducto);

            if (producto == null ||
                producto.TipoPublicacion != "Producto" ||
                producto.Estado != "Publicado" ||
                producto.StockActual <= 0)
            {
                TempData["ErrorCarrito"] =
                    "Este producto ya no está disponible.";

                return RedirectToAction(nameof(Carrito));
            }

            if (nuevaCantidad > producto.StockActual)
            {
                TempData["ErrorCarrito"] =
                    "No hay suficientes unidades disponibles.";

                return RedirectToAction(nameof(Carrito));
            }

            productoCarrito.Cantidad = nuevaCantidad;

            GuardarCarrito(carrito);

            return RedirectToAction(nameof(Carrito));
        }


        [HttpGet]
        public async Task<IActionResult> Carrito()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var productos = ObtenerCarrito();

            CarritoUsuarioViewModel modelo = new()
            {
                Productos = productos,
                Descuento = await CalcularDescuentoCarritoAsync(productos)
            };

            return View(modelo);
        }



        [HttpGet]
        public async Task<IActionResult> ProcesoCompra()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] =
                    "Debes agregar al menos un producto antes de continuar.";

                return RedirectToAction(nameof(Carrito));
            }

            foreach (var item in carrito)
            {
                var producto = await _context.Productos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.IdProducto == item.IdProducto);

                if (producto == null ||
                    producto.TipoPublicacion != "Producto" ||
                    producto.Estado != "Publicado" ||
                    producto.StockActual < item.Cantidad ||
                    item.Cantidad <= 0)
                {
                    TempData["ErrorCarrito"] =
                        "Uno o más productos no tienen existencias suficientes. Revisa tu carrito.";

                    return RedirectToAction(nameof(Carrito));
                }
            }

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstAsync(u => u.IdUsuario == idUsuario.Value);

            decimal descuentoCarrito = await CalcularDescuentoCarritoAsync(carrito);

            ProcesoCompraViewModel modelo = new()
            {
                Nombre = usuario.Nombre,
                Correo = usuario.Correo,
                Telefono = usuario.Telefono ?? string.Empty,
                Subtotal = carrito.Sum(p => p.Subtotal),
                Descuento = descuentoCarrito,
                Total = carrito.Sum(p => p.Subtotal) - descuentoCarrito
            };

            return View(modelo);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcesoCompra(
            ProcesoCompraViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] = "El carrito está vacío.";
                return RedirectToAction(nameof(Carrito));
            }

            if (modelo.TipoEntrega == "Domicilio" &&
                string.IsNullOrWhiteSpace(modelo.Direccion))
            {
                ModelState.AddModelError(
                    nameof(modelo.Direccion),
                    "Ingrese la dirección de entrega.");
            }

            if (!ModelState.IsValid)
            {
                modelo.Subtotal = carrito.Sum(p => p.Subtotal);
                modelo.Descuento = await CalcularDescuentoCarritoAsync(carrito);
                modelo.Total = modelo.Subtotal - modelo.Descuento;

                return View(modelo);
            }

            if (modelo.TipoEntrega != "Retiro" &&
                modelo.TipoEntrega != "Domicilio")
            {
                ModelState.AddModelError(
                    nameof(modelo.TipoEntrega),
                    "Seleccione un tipo de entrega válido.");
            }


            if (modelo.MetodoPago != "SINPE Móvil")
            {
                ModelState.AddModelError(
                    nameof(modelo.MetodoPago),
                    "El único método de pago disponible es SINPE Móvil.");
            }


            if (!ModelState.IsValid)
            {
                modelo.Subtotal = carrito.Sum(p => p.Subtotal);
                modelo.Descuento = await CalcularDescuentoCarritoAsync(carrito);
                modelo.Total = modelo.Subtotal - modelo.Descuento;

                return View(modelo);
            }


            HttpContext.Session.SetString(
                "DatosEntregaCompra",
                JsonSerializer.Serialize(modelo));


            return RedirectToAction(nameof(ConfirmacionPedido));

        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarPedido(
            string NumeroReferenciaSinpe)

        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }


            if (string.IsNullOrWhiteSpace(NumeroReferenciaSinpe) ||
                NumeroReferenciaSinpe.Trim().Length > 100)
            {
                TempData["ErrorCompra"] =
                    "Ingrese un número de referencia SINPE Móvil válido.";

                return RedirectToAction(nameof(ConfirmacionPedido));
            }

            NumeroReferenciaSinpe = NumeroReferenciaSinpe.Trim();


            string? datosEntrega = HttpContext.Session
                .GetString("DatosEntregaCompra");

            if (string.IsNullOrWhiteSpace(datosEntrega))
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            ProcesoCompraViewModel? entrega;

            try
            {
                entrega = JsonSerializer.Deserialize<ProcesoCompraViewModel>(
                    datosEntrega);
            }
            catch (JsonException)
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }


            if (entrega == null ||
                entrega.MetodoPago != "SINPE Móvil" ||
                (entrega.TipoEntrega != "Retiro" &&
                 entrega.TipoEntrega != "Domicilio") ||
                (entrega.TipoEntrega == "Domicilio" &&
                 string.IsNullOrWhiteSpace(entrega.Direccion)))
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }


            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] = "El carrito está vacío.";
                return RedirectToAction(nameof(Carrito));
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.ReadCommitted);

            try
            {
                var detalles = new List<VentaDetalle>();
                decimal subtotal = 0;

                foreach (var item in carrito)
                {
                    var producto = await _context.Productos
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.IdProducto == item.IdProducto);

                    if (producto == null ||
                        producto.TipoPublicacion != "Producto" ||
                        producto.Estado != "Publicado" ||
                        item.Cantidad <= 0 ||
                        producto.StockActual < item.Cantidad)
                    {
                        await transaccion.RollbackAsync();

                        TempData["ErrorCarrito"] =
                            "Uno o más productos no están disponibles.";

                        return RedirectToAction(nameof(Carrito));
                    }

                    bool descontado = await DescontarInventarioAsync(
                        item.IdProducto,
                        item.Cantidad);

                    if (!descontado)
                    {
                        await transaccion.RollbackAsync();

                        TempData["ErrorCarrito"] =
                            "Las existencias cambiaron durante la compra.";

                        return RedirectToAction(nameof(Carrito));
                    }

                    decimal precio = producto.Precio;
                    subtotal += precio * item.Cantidad;

                    detalles.Add(new VentaDetalle
                    {
                        IdProducto = producto.IdProducto,
                        Cantidad = item.Cantidad,
                        PrecioUnitario = precio
                    });
                }

                ResultadoDescuento descuentoVenta = await _promociones.CalcularAsync(
                    detalles.Select(d => (d.IdProducto, d.PrecioUnitario, d.Cantidad)));


                var venta = new Venta
                {
                    NumeroOrden = "CC-" +
                        Guid.NewGuid().ToString("N")[..20].ToUpperInvariant(),

                    IdUsuario = idUsuario.Value,
                    FechaVenta = DateTime.Now,
                    Subtotal = subtotal,
                    Descuento = descuentoVenta.Descuento,
                    Total = subtotal - descuentoVenta.Descuento,
                    MetodoPago = entrega.MetodoPago,
                    NumeroReferenciaSinpe = NumeroReferenciaSinpe,
                    TipoEntrega = entrega.TipoEntrega,
                    DireccionEntrega = entrega.TipoEntrega == "Domicilio"
                        ? entrega.Direccion
                        : null,
                    Estado = "Pendiente",
                    VentaDetalles = detalles
                };


                _context.Ventas.Add(venta);
                if (descuentoVenta.IdPromocion.HasValue && descuentoVenta.Descuento > 0)
                {
                    _context.UsosPromocions.Add(new UsosPromocion
                    {
                        IdPromocion = descuentoVenta.IdPromocion.Value,
                        IdUsuario = idUsuario.Value,
                        IdVentaNavigation = venta,
                        MontoDescuento = descuentoVenta.Descuento,
                        FechaUso = DateTime.Now
                    });
                }


                var notificacionComprador = new Notificacione
                {
                    IdUsuario = idUsuario.Value,
                    NumeroOrden = venta.NumeroOrden,
                    Titulo = "Pedido registrado",
                    Mensaje = "Tu pedido " + venta.NumeroOrden +
                              " se registró correctamente. " +
                              "El pago está pendiente mediante " +
                              entrega.MetodoPago + ".",
                    Tipo = "Compra",
                    FechaEnvio = DateTime.Now,
                    Leida = false,
                    FechaLectura = null
                };

                await _notificaciones.AgregarAsync(notificacionComprador);

                var idsProductos = detalles
                    .Select(d => d.IdProducto)
                    .Distinct()
                    .ToList();

                var emprendedores = await _context.Productos
                    .AsNoTracking()
                    .Where(p => idsProductos.Contains(p.IdProducto))
                    .Select(p => p.IdEmprendimientoNavigation.IdUsuarioPropietario)
                    .Distinct()
                    .ToListAsync();

                foreach (var idEmprendedor in emprendedores)
                {
                    var notificacionEmprendedor = new Notificacione
                    {
                        IdUsuario = idEmprendedor,
                        Titulo = "Nuevo pedido recibido",
                        Mensaje = "Se ha registrado un pedido de uno o más " +
                                  "de tus productos. Número de pedido: " +
                                  venta.NumeroOrden + ". " +
                                  "Método de pago: " + entrega.MetodoPago + ".",
                        Tipo = "Compra",
                        FechaEnvio = DateTime.Now,
                        Leida = false,
                        FechaLectura = null
                    };

                    await _notificaciones.AgregarAsync(notificacionEmprendedor);
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();


                HttpContext.Session.Remove("CarritoProductos");
                HttpContext.Session.Remove("DatosEntregaCompra");

                TempData["MensajeCompra"] =
                    "¡Tu pedido se registró correctamente! El pago está pendiente.";

                return RedirectToAction(
                    nameof(DetalleCompra),
                    new { id = venta.NumeroOrden });
            }
            catch (Exception)
            {
                await transaccion.RollbackAsync();

                TempData["ErrorCarrito"] =
                    "No fue posible registrar el pedido. Inténtalo nuevamente.";

                return RedirectToAction(nameof(Carrito));
            }
        }


        [HttpGet]
        public async Task<IActionResult> ConfirmacionPedido()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            string? datosEntrega = HttpContext.Session
                .GetString("DatosEntregaCompra");

            if (string.IsNullOrWhiteSpace(datosEntrega))
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            ProcesoCompraViewModel? entrega;

            try
            {
                entrega = JsonSerializer.Deserialize<ProcesoCompraViewModel>(
                    datosEntrega);
            }
            catch (JsonException)
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            if (entrega == null ||
               entrega.MetodoPago != "SINPE Móvil")
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] = "El carrito está vacío.";
                return RedirectToAction(nameof(Carrito));
            }

            decimal subtotal = 0;

            foreach (var item in carrito)
            {
                var producto = await _context.Productos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.IdProducto == item.IdProducto);

                if (producto == null ||
                    producto.TipoPublicacion != "Producto" ||
                    producto.Estado != "Publicado" ||
                    item.Cantidad <= 0 ||
                    producto.StockActual < item.Cantidad)
                {
                    TempData["ErrorCarrito"] =
                        "Uno o más productos no están disponibles.";

                    return RedirectToAction(nameof(Carrito));
                }

                subtotal += producto.Precio * item.Cantidad;
            }

            ViewBag.MetodoPago = entrega.MetodoPago;
            ViewBag.TipoEntrega = entrega.TipoEntrega;
            ViewBag.Total = subtotal - await CalcularDescuentoCarritoAsync(carrito);

            return View();
        }


        [HttpGet]
        public async Task<IActionResult> PagoCompra()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] =
                    "El carrito está vacío.";

                return RedirectToAction(nameof(Carrito));
            }

            decimal subtotal = 0;

            foreach (var item in carrito)
            {
                var producto = await _context.Productos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.IdProducto == item.IdProducto);

                if (producto == null ||
                    producto.TipoPublicacion != "Producto" ||
                    producto.Estado != "Publicado" ||
                    item.Cantidad <= 0 ||
                    producto.StockActual < item.Cantidad)
                {
                    TempData["ErrorCarrito"] =
                        "Uno o más productos no están disponibles. Revisa tu carrito.";

                    return RedirectToAction(nameof(Carrito));
                }

                subtotal += producto.Precio * item.Cantidad;
            }

            decimal descuentoPago = await CalcularDescuentoCarritoAsync(carrito);

            PagoCompraViewModel modelo = new()
            {
                Subtotal = subtotal,
                Descuento = descuentoPago,
                TotalPagar = subtotal - descuentoPago
            };

            return View(modelo);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PagoCompra(
            PagoCompraViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            string? datosEntrega = HttpContext.Session
                .GetString("DatosEntregaCompra");

            if (string.IsNullOrWhiteSpace(datosEntrega))
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            var carrito = ObtenerCarrito();

            if (!carrito.Any())
            {
                TempData["ErrorCarrito"] = "El carrito está vacío.";
                return RedirectToAction(nameof(Carrito));
            }

            decimal subtotal = 0;

            foreach (var item in carrito)
            {
                var producto = await _context.Productos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.IdProducto == item.IdProducto);

                if (producto == null ||
                    producto.TipoPublicacion != "Producto" ||
                    producto.Estado != "Publicado" ||
                    item.Cantidad <= 0 ||
                    producto.StockActual < item.Cantidad)
                {
                    TempData["ErrorCarrito"] =
                        "Uno o más productos no están disponibles.";

                    return RedirectToAction(nameof(Carrito));
                }

                subtotal += producto.Precio * item.Cantidad;
            }

            modelo.Subtotal = subtotal;
            modelo.Descuento = await CalcularDescuentoCarritoAsync(carrito);
            modelo.TotalPagar = subtotal - modelo.Descuento;

            if (modelo.MesVencimiento.HasValue &&
                modelo.AnioVencimiento.HasValue)
            {
                int mes = modelo.MesVencimiento.Value;
                int anio = modelo.AnioVencimiento.Value;

                if (anio < DateTime.Today.Year ||
                    (anio == DateTime.Today.Year &&
                     mes < DateTime.Today.Month))
                {
                    ModelState.AddModelError(
                        nameof(modelo.AnioVencimiento),
                        "La tarjeta está vencida.");
                }
            }

            if (!ModelState.IsValid)
            {
                modelo.NumeroTarjeta = string.Empty;
                modelo.Cvv = string.Empty;
                return View(modelo);
            }

            ResultadoPago resultadoPago = _pagoService.ProcesarPago(
                modelo.NumeroTarjeta,
                modelo.TotalPagar);

            if (!resultadoPago.Aprobado)
            {
                var notificacionRechazo = new Notificacione
                {
                    IdUsuario = idUsuario.Value,
                    Titulo = "Pago rechazado",
                    Mensaje = "No fue posible completar tu compra porque " +
                              "el pago fue rechazado. " +
                              "Monto del intento: ₡" + modelo.TotalPagar.ToString("N2") + ". " +
                              "Verifica los datos de tu tarjeta e inténtalo nuevamente.",
                    Tipo = "Compra",
                    FechaEnvio = DateTime.Now,
                    Leida = false,
                    FechaLectura = null
                };

                await _notificaciones.AgregarAsync(notificacionRechazo);
                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    string.Empty,
                    resultadoPago.Mensaje);

                modelo.NumeroTarjeta = string.Empty;
                modelo.Cvv = string.Empty;

                return View(modelo);
            }

            ProcesoCompraViewModel? entrega;

            try
            {
                entrega = JsonSerializer.Deserialize<ProcesoCompraViewModel>(
                    datosEntrega);
            }
            catch (JsonException)
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            if (entrega == null ||
                (entrega.TipoEntrega != "Retiro" &&
                 entrega.TipoEntrega != "Domicilio") ||
                (entrega.TipoEntrega == "Domicilio" &&
                 string.IsNullOrWhiteSpace(entrega.Direccion)))
            {
                return RedirectToAction(nameof(ProcesoCompra));
            }

            if (entrega.MetodoPago != "Tarjeta de crédito o débito")
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Para continuar con esta pasarela, seleccione pago con tarjeta.");

                modelo.NumeroTarjeta = string.Empty;
                modelo.Cvv = string.Empty;

                return View(modelo);
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.ReadCommitted);

            try
            {
                var detalles = new List<VentaDetalle>();
                decimal subtotalVenta = 0;

                foreach (var item in carrito)
                {
                    var producto = await _context.Productos
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.IdProducto == item.IdProducto);

                    if (producto == null ||
                        producto.TipoPublicacion != "Producto" ||
                        producto.Estado != "Publicado" ||
                        item.Cantidad <= 0 ||
                        producto.StockActual < item.Cantidad)
                    {
                        await transaccion.RollbackAsync();

                        TempData["ErrorCarrito"] =
                            "Uno o más productos no tienen existencias suficientes.";

                        return RedirectToAction(nameof(Carrito));
                    }

                    bool descontado = await DescontarInventarioAsync(
                        item.IdProducto,
                        item.Cantidad);

                    if (!descontado)
                    {
                        await transaccion.RollbackAsync();

                        TempData["ErrorCarrito"] =
                            "Las existencias cambiaron durante la compra.";

                        return RedirectToAction(nameof(Carrito));
                    }

                    decimal precio = producto.Precio;
                    subtotalVenta += precio * item.Cantidad;

                    detalles.Add(new VentaDetalle
                    {
                        IdProducto = producto.IdProducto,
                        Cantidad = item.Cantidad,
                        PrecioUnitario = precio
                    });
                }

                ResultadoDescuento descuentoVenta = await _promociones.CalcularAsync(
                    detalles.Select(d => (d.IdProducto, d.PrecioUnitario, d.Cantidad)));

                decimal totalVenta = subtotalVenta - descuentoVenta.Descuento;


                if (totalVenta != modelo.TotalPagar)
                {
                    await transaccion.RollbackAsync();

                    TempData["ErrorCarrito"] =
                        "El total de la compra cambió. Revisa los productos e intenta nuevamente.";

                    return RedirectToAction(nameof(Carrito));
                }

                var configuracionPuntos = await _context.ConfiguracionPuntos
    .AsNoTracking()
    .OrderByDescending(c => c.FechaActualizacion)
    .FirstOrDefaultAsync();

                if (configuracionPuntos == null ||
                    configuracionPuntos.ColonesPorPunto <= 0)
                {
                    throw new InvalidOperationException(
                        "No existe una configuración válida para los puntos.");
                }

                int puntosGanados = (int)Math.Floor(
                    totalVenta / configuracionPuntos.ColonesPorPunto);

                var venta = new Venta
                {
                    NumeroOrden = "CC-" +
                        Guid.NewGuid().ToString("N")[..20].ToUpperInvariant(),

                    IdUsuario = idUsuario.Value,
                    FechaVenta = DateTime.Now,
                    Subtotal = subtotalVenta,
                    Descuento = descuentoVenta.Descuento,
                    Total = totalVenta,
                    MetodoPago = entrega.MetodoPago,
                    TipoEntrega = entrega.TipoEntrega,
                    DireccionEntrega = entrega.TipoEntrega == "Domicilio"
                        ? entrega.Direccion
                        : null,
                    Estado = "Pendiente",
                    EstadoPago = "Aprobado",
                    VentaDetalles = detalles
                };

                _context.Ventas.Add(venta);
                if (descuentoVenta.IdPromocion.HasValue && descuentoVenta.Descuento > 0)
                {
                    _context.UsosPromocions.Add(new UsosPromocion
                    {
                        IdPromocion = descuentoVenta.IdPromocion.Value,
                        IdUsuario = idUsuario.Value,
                        IdVentaNavigation = venta,
                        MontoDescuento = descuentoVenta.Descuento,
                        FechaUso = DateTime.Now
                    });
                }


                if (puntosGanados > 0)
                {
                    var movimientoPuntos = new MovimientosPunto
                    {
                        IdUsuario = idUsuario.Value,
                        TipoMovimiento = "Acumulacion",
                        Puntos = puntosGanados,
                        Motivo = "Puntos ganados por la compra " + venta.NumeroOrden,
                        FechaMovimiento = DateTime.Now,
                        IdVentaNavigation = venta
                    };

                    _context.MovimientosPuntos.Add(movimientoPuntos);
                }

                var nombresProductos = carrito
                    .Select(p => $"{p.Nombre} (x{p.Cantidad})");

                var notificacionComprador = new Notificacione
                {
                    IdUsuario = idUsuario.Value,
                    NumeroOrden = venta.NumeroOrden,
                    Titulo = "¡Compra confirmada!",
                    Mensaje = "Tu pago fue aprobado correctamente. " +
                              "Número de orden: " + venta.NumeroOrden + ". " +
                              "Productos: " + string.Join(", ", nombresProductos) + ". " +
                              "Monto total: ₡" + venta.Total.ToString("N2") + ". " +
                              "Fecha: " + venta.FechaVenta.ToString("dd/MM/yyyy HH:mm") + ". " +
                              "Estado del pedido: " + venta.Estado + ".",
                    Tipo = "Compra",
                    FechaEnvio = DateTime.Now,
                    Leida = false,
                    FechaLectura = null
                };

                await _notificaciones.AgregarAsync(notificacionComprador);


                var idsProductos = detalles
                    .Select(d => d.IdProducto)
                    .Distinct()
                    .ToList();

                var emprendedores = await _context.Productos
                    .AsNoTracking()
                    .Where(p => idsProductos.Contains(p.IdProducto))
                    .Select(p => p.IdEmprendimientoNavigation.IdUsuarioPropietario)
                    .Distinct()
                    .ToListAsync();

                foreach (var idEmprendedor in emprendedores)
                {
                    var notificacionEmprendedor = new Notificacione
                    {
                        IdUsuario = idEmprendedor,
                        Titulo = "Nueva venta registrada",
                        Mensaje = "Se ha registrado una compra de uno o más de tus productos. " +
                                  "Número de pedido: " + venta.NumeroOrden + ".",
                        Tipo = "Compra",
                        FechaEnvio = DateTime.Now,
                        Leida = false,
                        FechaLectura = null
                    };

                    await _notificaciones.AgregarAsync(notificacionEmprendedor);
                }


                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();


                HttpContext.Session.Remove("CarritoProductos");
                HttpContext.Session.Remove("DatosEntregaCompra");

                TempData["MensajeCompra"] =
    "¡Pago aprobado! Tu compra se registró correctamente.";

                return RedirectToAction(
                    nameof(DetalleCompra),
                    new { id = venta.NumeroOrden });
            }
            catch (Exception)
            {
                await transaccion.RollbackAsync();

                TempData["ErrorCarrito"] =
                    "No fue posible registrar la compra. Inténtalo nuevamente.";

                return RedirectToAction(nameof(Carrito));
            }

        }


        private static readonly System.Globalization.CultureInfo CulturaCr = new("es-CR");

        private static string FormatoFecha(DateTime fecha) =>
            fecha.ToString("dddd d 'de' MMMM 'de' yyyy", CulturaCr);

        private static string FormatoHorario(DateTime inicio, DateTime? fin) =>
            fin.HasValue && fin.Value > inicio
                ? $"{inicio.ToString("h:mm tt", CulturaCr)} a {fin.Value.ToString("h:mm tt", CulturaCr)}"
                : inicio.ToString("h:mm tt", CulturaCr);

        private async Task<(int? IdUsuario, IActionResult? Redireccion, string? Error)> ValidarSesionRegistroAsync()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return (null, RedirectToAction("IniciarSesion", "Cuenta"), null);
            }

            if (HttpContext.Session.GetString("RolUsuario") == "Administrador")
            {
                return (null, null, "Las cuentas de administración no pueden registrarse en actividades.");
            }

            bool activo = await _context.Usuarios.AnyAsync(u =>
                u.IdUsuario == idUsuario.Value && u.Estado == "Activo");

            if (!activo)
            {
                HttpContext.Session.Clear();

                return (null, RedirectToAction("IniciarSesion", "Cuenta"), null);
            }

            return (idUsuario, null, null);
        }
        // Cancelar la inscripción del usuario a un evento (HU-48, escenario 3).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarRegistroEvento(int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            DateTime ahora = DateTime.Now;

            InscripcionesEvento? inscripcion = await _context.InscripcionesEventos
                .Include(i => i.IdEventoNavigation)
                .FirstOrDefaultAsync(i =>
                    i.IdEvento == id &&
                    i.IdUsuario == idUsuario.Value &&
                    (i.Estado == "Pendiente" ||
                     i.Estado == ReglasTalleres.InscripcionConfirmada));

            if (inscripcion is null ||
                inscripcion.IdEventoNavigation.FechaInicio <= ahora)
            {
                TempData["ErrorInscripcion"] =
                    "Esta inscripción ya no se puede cancelar.";

                return RedirectToAction(nameof(MisInscripciones));
            }

            inscripcion.Estado = ReglasTalleres.InscripcionCancelada;

            await _context.SaveChangesAsync();

            TempData["MensajeInscripcion"] =
                $"Cancelaste tu inscripción en «{inscripcion.IdEventoNavigation.Nombre}». " +
                "El cupo quedó disponible para otras personas.";

            return RedirectToAction(nameof(MisInscripciones));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarseEvento(int id)
        {
            var (idUsuario, redireccion, errorSesion) = await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            // Solo los usuarios pueden inscribirse directamente a eventos.
            string? rolUsuario = HttpContext.Session.GetString("RolUsuario");

            if (rolUsuario != "Usuario")
            {
                TempData["ErrorEvento"] =
                    "La inscripción directa a eventos está disponible únicamente " +
                    "para usuarios. La participación de emprendimientos debe " +
                    "ser coordinada por la administración.";

                return RedirectToAction("DetalleEvento", "Home", new { id });
            }

            await using var transaccion = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            DateTime ahora = DateTime.Now;

            Evento? evento = await _context.Eventos.FirstOrDefaultAsync(e =>
                e.IdEvento == id &&
                (e.Estado == "Programado" || e.Estado == "Activo") &&
                (e.FechaFin ?? e.FechaInicio) >= ahora);

            if (evento is null)
            {
                TempData["ErrorEvento"] = "El evento ya no está disponible.";

                return RedirectToAction("Eventos", "Home");
            }

            InscripcionesEvento? existente = await _context.InscripcionesEventos
                .FirstOrDefaultAsync(i =>
                    i.IdEvento == id && i.IdUsuario == idUsuario!.Value);

            if (existente is not null && ReglasTalleres.InscripcionActiva(existente.Estado))
            {
                TempData["ErrorEvento"] = "Ya estás registrado en este evento.";

                return RedirectToAction("DetalleEvento", "Home", new { id });
            }

            if (evento.CupoMaximo.HasValue)
            {
                int ocupados = await _context.InscripcionesEventos
                    .CountAsync(i => i.IdEvento == id && i.Estado != "Cancelada");

                if (ocupados >= evento.CupoMaximo.Value)
                {
                    TempData["ErrorEvento"] = "Cupo lleno";

                    return RedirectToAction("DetalleEvento", "Home", new { id });
                }
            }

            if (existente is null)
            {
                _context.InscripcionesEventos.Add(new InscripcionesEvento
                {
                    IdEvento = id,
                    IdUsuario = idUsuario!.Value,
                    FechaInscripcion = ahora,
                    Estado = ReglasTalleres.InscripcionConfirmada
                });
            }
            else
            {
                existente.Estado = ReglasTalleres.InscripcionConfirmada;
                existente.FechaInscripcion = ahora;
            }

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return RedirectToAction(nameof(ConfirmacionInscripcion), new { tipo = "Evento", id });
        }

        // HU-37 y HU-41: Validar el código QR del evento.
        [HttpGet]
        public async Task<IActionResult> RegistrarAsistenciaQr(int id, Guid codigo)
        {

            // Validar que el usuario tenga una sesión activa.
            var (idUsuario, redireccion, errorSesion) =
                await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            if (errorSesion is not null)
            {
                TempData["AsistenciaQrMensaje"] = errorSesion;
                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Buscar el evento y comprobar que esté disponible.
            Evento? evento = await _context.Eventos
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.IdEvento == id &&
                    e.Estado != "Eliminado");

            if (evento == null)
            {
                TempData["AsistenciaQrMensaje"] =
                    "El evento no existe o no está disponible.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Comprobar que el QR escaneado sea el vigente.
            if (!evento.CodigoQrEvento.HasValue ||
    evento.CodigoQrEvento.Value != codigo)
            {
                TempData["AsistenciaQrMensaje"] =
                    "El código QR de este evento no es válido o ya fue reemplazado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37: Verificar que el usuario tenga una inscripción confirmada.
            bool inscripcionConfirmada = await _context.InscripcionesEventos
                .AsNoTracking()
                .AnyAsync(i =>
                    i.IdEvento == id &&
                    i.IdUsuario == idUsuario!.Value &&
                    i.Estado == ReglasTalleres.InscripcionConfirmada);

            if (!inscripcionConfirmada)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes registrar asistencia porque no tienes una inscripción confirmada en este evento.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37: Validar que el evento esté en curso.
            DateTime ahora = DateTime.Now;

            if (evento.Estado != "Programado" &&
     evento.Estado != "Activo")
            {
                TempData["AsistenciaQrMensaje"] =
                    "Este evento no está disponible para registrar asistencia.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            if (ahora < evento.FechaInicio)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Todavía no puedes registrar asistencia porque el evento no ha comenzado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            if (evento.FechaFin.HasValue && ahora > evento.FechaFin.Value)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes registrar asistencia porque el evento ya finalizó.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37: Evitar registrar asistencia duplicada.
            bool asistenciaExistente = await _context.RegistrosAsistencia
     .AsNoTracking()
     .AnyAsync(a =>
         a.IdUsuario == idUsuario!.Value &&
         a.IdEvento == id);

            if (asistenciaExistente)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Ya tienes una asistencia registrada para este evento. No puedes recibir los puntos nuevamente.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            ViewBag.IdEvento = evento.IdEvento;
            ViewBag.NombreEvento = evento.Nombre;
            ViewBag.CodigoQr = codigo;

            return View();
        }

        // HU-37 y HU-41: Confirmar asistencia mediante el QR del evento.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarAsistenciaQr(int id, Guid codigo)
        {
            // Validar la sesión del usuario.
            var (idUsuario, redireccion, errorSesion) =
                await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            if (errorSesion is not null)
            {
                TempData["AsistenciaQrMensaje"] = errorSesion;
                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            // HU-37 y HU-41: Comprobar que el QR del evento siga vigente.
            Evento? evento = await _context.Eventos
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.IdEvento == id &&
                    (e.Estado == "Programado" || e.Estado == "Activo"));

            if (evento == null)
            {
                TempData["AsistenciaQrMensaje"] =
                    "El evento no existe o no está disponible.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            if (!evento.CodigoQrEvento.HasValue ||
     evento.CodigoQrEvento.Value != codigo)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Este código QR ya no es válido. Solicita el código actualizado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37: Comprobar que el usuario siga inscrito en el evento.
            bool inscripcionConfirmada = await _context.InscripcionesEventos
                .AsNoTracking()
                .AnyAsync(i =>
                    i.IdUsuario == idUsuario!.Value &&
                    i.IdEvento == id &&
                    i.Estado == ReglasTalleres.InscripcionConfirmada);

            if (!inscripcionConfirmada)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes confirmar tu asistencia porque no tienes una inscripción confirmada en este evento.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            // HU-37: Comprobar que el evento esté dentro de su horario.
            DateTime fechaActual = DateTime.Now;
            if (fechaActual < evento.FechaInicio)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Todavía no puedes confirmar tu asistencia porque el evento no ha comenzado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            if (evento.FechaFin.HasValue &&
     fechaActual > evento.FechaFin.Value)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes confirmar tu asistencia porque el evento ya finalizó.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37: Comprobar que el usuario no tenga una asistencia registrada.
            bool asistenciaExistente = await _context.RegistrosAsistencia
                .AsNoTracking()
                .AnyAsync(a =>
                    a.IdUsuario == idUsuario!.Value &&
                    a.IdEvento == id);

            if (asistenciaExistente)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Ya tienes una asistencia registrada para este evento. No puedes recibir los 10 puntos nuevamente.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // HU-37 y HU-41: Registrar asistencia y asignar 10 puntos.
            await using var transaccion = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                // Revalidar los datos dentro de la transacción.
                DateTime fechaRegistro = DateTime.Now;

                var eventoActual = await _context.Eventos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e =>
                        e.IdEvento == id &&
                        (e.Estado == "Programado" || e.Estado == "Activo"));

                if (eventoActual == null ||
      !eventoActual.CodigoQrEvento.HasValue ||
      eventoActual.CodigoQrEvento.Value != codigo)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "El código QR del evento ya no está disponible o no es válido.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                if (fechaRegistro < eventoActual.FechaInicio ||
    (eventoActual.FechaFin.HasValue &&
     fechaRegistro > eventoActual.FechaFin.Value))
                {
                    TempData["AsistenciaQrMensaje"] =
                        "No puedes confirmar tu asistencia porque el evento está fuera de su fecha u horario.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                bool sigueInscrito = await _context.InscripcionesEventos
                    .AsNoTracking()
                    .AnyAsync(i =>
                        i.IdUsuario == idUsuario!.Value &&
                        i.IdEvento == id &&
                        i.Estado == ReglasTalleres.InscripcionConfirmada);

                if (!sigueInscrito)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "Ya no tienes una inscripción confirmada para este evento.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                bool yaRegistroAsistencia = await _context.RegistrosAsistencia
                    .AsNoTracking()
                    .AnyAsync(a =>
                        a.IdUsuario == idUsuario!.Value &&
                        a.IdEvento == id);

                if (yaRegistroAsistencia)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "Ya tienes una asistencia registrada para este evento. No puedes recibir los 10 puntos nuevamente.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Crear el registro de asistencia.
                var nuevaAsistencia = new RegistrosAsistencium
                {
                    IdUsuario = idUsuario!.Value,
                    IdEvento = id,
                    IdTaller = null,
                    TipoAsistencia = "Evento",
                    FechaHora = fechaRegistro,
                    RegistradoPorQr = true,
                    Observacion = "Asistencia confirmada mediante QR del evento."
                };

                _context.RegistrosAsistencia.Add(nuevaAsistencia);
                await _context.SaveChangesAsync();

                // Asignar los 10 puntos y relacionarlos con la asistencia.
                var nuevoMovimiento = new MovimientosPunto
                {
                    IdUsuario = idUsuario.Value,
                    TipoMovimiento = "Acumulacion",
                    Puntos = 10,
                    Motivo = "Asistencia al evento: " + eventoActual.Nombre,
                    IdVenta = null,
                    FechaMovimiento = fechaRegistro,
                    IdAsistencia = nuevaAsistencia.IdAsistencia
                };

                _context.Set<MovimientosPunto>().Add(nuevoMovimiento);
                await _context.SaveChangesAsync();

                // Confirmar ambas operaciones.
                await transaccion.CommitAsync();

                // Mostrar el resultado exitoso con el diseño del usuario.
                // HU-45: Mostrar confirmación con el nombre del evento.
                TempData["AsistenciaQrMensaje"] =
                    $"¡Asistencia registrada correctamente al evento '{eventoActual.Nombre}'! Has recibido 10 puntos.";

                TempData["AsistenciaQrExitoso"] = true;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();

                TempData["AsistenciaQrMensaje"] =
                    "No se pudo registrar la asistencia. Es posible que ya exista un registro.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            catch (Exception)
            {
                await transaccion.RollbackAsync();

                TempData["AsistenciaQrMensaje"] =
                    "Ocurrió un error al registrar la asistencia y los puntos.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
        }

        // HU-37 y HU-41: Mostrar el resultado de la asistencia QR.
        [HttpGet]
        public IActionResult ResultadoAsistenciaQr()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario == null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            ViewBag.Mensaje = TempData["AsistenciaQrMensaje"] as string
                ?? "No hay un resultado de asistencia disponible.";

            ViewBag.Exitoso = TempData["AsistenciaQrExitoso"] is bool exitoso
                && exitoso;

            return View();
        }

        // HU-43: Validar el código QR de un taller.
        [HttpGet]
        public async Task<IActionResult> RegistrarAsistenciaQrTaller(int id, Guid codigo)
        {
            // Validar que el usuario tenga una sesión activa.
            var (idUsuario, redireccion, errorSesion) =
                await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            if (errorSesion is not null)
            {
                TempData["AsistenciaQrMensaje"] = errorSesion;
                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Buscar el taller y comprobar que esté disponible.
            Tallere? taller = await _context.Talleres
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.IdTaller == id &&
                    t.Estado == ReglasTalleres.Programado);

            if (taller is null)
            {
                TempData["AsistenciaQrMensaje"] =
                    "El taller no existe o no está disponible.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Verificar que el QR sea el vigente.
            if (!taller.CodigoQrTaller.HasValue ||
                taller.CodigoQrTaller.Value != codigo)
            {
                TempData["AsistenciaQrMensaje"] =
                    "El código QR de este taller no es válido o ya fue reemplazado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Comprobar que el usuario esté inscrito en el taller.
            bool inscripcionConfirmada = await _context.InscripcionesTallers
                .AsNoTracking()
                .AnyAsync(i =>
                    i.IdTaller == id &&
                    i.IdUsuario == idUsuario!.Value &&
                    i.Estado == ReglasTalleres.InscripcionConfirmada);

            if (!inscripcionConfirmada)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes registrar asistencia porque no tienes una inscripción confirmada en este taller.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Verificar que el taller esté dentro de su horario.
            DateTime ahora = DateTime.Now;

            if (!taller.FechaInicio.HasValue ||
                ahora < taller.FechaInicio.Value)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Todavía no puedes registrar asistencia porque el taller no ha comenzado.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            if (taller.FechaFin.HasValue &&
                ahora > taller.FechaFin.Value)
            {
                TempData["AsistenciaQrMensaje"] =
                    "No puedes registrar asistencia porque el taller ya finalizó.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Evitar registrar asistencia duplicada.
            bool asistenciaExistente = await _context.RegistrosAsistencia
                .AsNoTracking()
                .AnyAsync(a =>
                    a.IdUsuario == idUsuario!.Value &&
                    a.IdTaller == id);

            if (asistenciaExistente)
            {
                TempData["AsistenciaQrMensaje"] =
                    "Ya tienes una asistencia registrada para este taller. No puedes recibir los puntos nuevamente.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Mostrar la vista de confirmación del taller.
            ViewBag.IdTaller = taller.IdTaller;
            ViewBag.NombreTaller = taller.Nombre;
            ViewBag.CodigoQr = codigo;

            return View();
        }

        // HU-43: Confirmar asistencia mediante el QR del taller.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarAsistenciaQrTaller(int id, Guid codigo)
        {
            // Validar que el usuario tenga una sesión activa.
            var (idUsuario, redireccion, errorSesion) =
                await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            if (errorSesion is not null)
            {
                TempData["AsistenciaQrMensaje"] = errorSesion;
                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }

            // Utilizar una transacción para registrar asistencia y puntos.
            await using var transaccion = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                DateTime ahora = DateTime.Now;

                // Buscar el taller y verificar que esté programado.
                Tallere? taller = await _context.Talleres
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t =>
                        t.IdTaller == id &&
                        t.Estado == ReglasTalleres.Programado);

                if (taller is null)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "El taller no existe o no está disponible.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Comprobar que el código QR siga vigente.
                if (!taller.CodigoQrTaller.HasValue ||
                    taller.CodigoQrTaller.Value != codigo)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "Este código QR ya no es válido. Solicita el código actualizado.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Comprobar que el usuario siga inscrito.
                bool inscripcionConfirmada = await _context.InscripcionesTallers
                    .AsNoTracking()
                    .AnyAsync(i =>
                        i.IdUsuario == idUsuario!.Value &&
                        i.IdTaller == id &&
                        i.Estado == ReglasTalleres.InscripcionConfirmada);

                if (!inscripcionConfirmada)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "No puedes confirmar tu asistencia porque no tienes una inscripción confirmada en este taller.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Verificar la fecha y el horario del taller.
                if (!taller.FechaInicio.HasValue ||
                    ahora < taller.FechaInicio.Value)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "Todavía no puedes confirmar tu asistencia porque el taller no ha comenzado.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                if (taller.FechaFin.HasValue &&
                    ahora > taller.FechaFin.Value)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "No puedes confirmar tu asistencia porque el taller ya finalizó.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Evitar asistencias duplicadas.
                bool asistenciaExistente = await _context.RegistrosAsistencia
                    .AsNoTracking()
                    .AnyAsync(a =>
                        a.IdUsuario == idUsuario!.Value &&
                        a.IdTaller == id);

                if (asistenciaExistente)
                {
                    TempData["AsistenciaQrMensaje"] =
                        "Ya tienes una asistencia registrada para este taller. No puedes recibir los 10 puntos nuevamente.";

                    TempData["AsistenciaQrExitoso"] = false;

                    return RedirectToAction(nameof(ResultadoAsistenciaQr));
                }

                // Registrar la asistencia al taller.
                var nuevaAsistencia = new RegistrosAsistencium
                {
                    IdUsuario = idUsuario!.Value,
                    IdEvento = null,
                    IdTaller = id,
                    TipoAsistencia = "Taller",
                    FechaHora = ahora,
                    RegistradoPorQr = true,
                    Observacion = "Asistencia confirmada mediante QR del taller."
                };

                _context.RegistrosAsistencia.Add(nuevaAsistencia);
                await _context.SaveChangesAsync();

                // Otorgar 10 puntos por asistir al taller.
                var nuevoMovimiento = new MovimientosPunto
                {
                    IdUsuario = idUsuario.Value,
                    TipoMovimiento = "Acumulacion",
                    Puntos = 10,
                    Motivo = "Asistencia al taller: " + taller.Nombre,
                    IdVenta = null,
                    FechaMovimiento = ahora,
                    IdAsistencia = nuevaAsistencia.IdAsistencia
                };

                _context.MovimientosPuntos.Add(nuevoMovimiento);
                await _context.SaveChangesAsync();

                // Confirmar la asistencia y los puntos.
                await transaccion.CommitAsync();

                // HU-45: Mostrar confirmación con el nombre del taller.
                TempData["AsistenciaQrMensaje"] =
                    $"¡Asistencia registrada correctamente al taller '{taller.Nombre}'! Has recibido 10 puntos.";

                TempData["AsistenciaQrExitoso"] = true;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();

                TempData["AsistenciaQrMensaje"] =
                    "No se pudo registrar la asistencia. Es posible que ya exista un registro.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
            catch (Exception)
            {
                await transaccion.RollbackAsync();

                TempData["AsistenciaQrMensaje"] =
                    "Ocurrió un error al registrar la asistencia y los puntos.";

                TempData["AsistenciaQrExitoso"] = false;

                return RedirectToAction(nameof(ResultadoAsistenciaQr));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarseTaller(int id)
        {
            var (idUsuario, redireccion, errorSesion) = await ValidarSesionRegistroAsync();

            if (redireccion is not null)
            {
                return redireccion;
            }

            if (errorSesion is not null)
            {
                TempData["ErrorTaller"] = errorSesion;

                return RedirectToAction("DetalleTaller", "Home", new { id });
            }

            await using var transaccion = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            DateTime ahora = DateTime.Now;

            Tallere? taller = await _context.Talleres.FirstOrDefaultAsync(t =>
                t.IdTaller == id &&
                t.Estado == ReglasTalleres.Programado &&
                t.FechaInicio != null &&
                (t.FechaFin ?? t.FechaInicio) >= ahora);

            if (taller is null)
            {
                TempData["ErrorTaller"] = "El taller ya no está disponible.";

                return RedirectToAction("Talleres", "Home");
            }

            InscripcionesTaller? existente = await _context.InscripcionesTallers
                .FirstOrDefaultAsync(i =>
                    i.IdTaller == id && i.IdUsuario == idUsuario!.Value);

            if (existente is not null && ReglasTalleres.InscripcionActiva(existente.Estado))
            {
                TempData["ErrorTaller"] = "Ya estás registrado en este taller.";

                return RedirectToAction("DetalleTaller", "Home", new { id });
            }

            int ocupados = await _context.InscripcionesTallers
                .CountAsync(i => i.IdTaller == id && i.Estado != "Cancelada");

            if (ocupados >= taller.CupoMaximo)
            {
                TempData["ErrorTaller"] = "Cupo completo";

                return RedirectToAction("DetalleTaller", "Home", new { id });
            }

            if (existente is null)
            {
                _context.InscripcionesTallers.Add(new InscripcionesTaller
                {
                    IdTaller = id,
                    IdUsuario = idUsuario!.Value,
                    FechaInscripcion = ahora,
                    Estado = ReglasTalleres.InscripcionConfirmada
                });
            }
            else
            {
                existente.Estado = ReglasTalleres.InscripcionConfirmada;
                existente.FechaInscripcion = ahora;
            }

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return RedirectToAction(nameof(ConfirmacionInscripcion), new { tipo = "Taller", id });
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmacionInscripcion(string tipo, int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (tipo == "Evento")
            {
                Evento? evento = await _context.Eventos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e =>
                        e.IdEvento == id &&
                        e.InscripcionesEventos.Any(i =>
                            i.IdUsuario == idUsuario.Value && i.Estado != "Cancelada"));

                if (evento is null)
                {
                    return RedirectToAction(nameof(MisInscripciones));
                }

                return View(new ConfirmacionInscripcionViewModel
                {
                    Tipo = "Evento",
                    IdActividad = evento.IdEvento,
                    Nombre = evento.Nombre,
                    Fecha = FormatoFecha(evento.FechaInicio),
                    Horario = FormatoHorario(evento.FechaInicio, evento.FechaFin),
                    Lugar = evento.Ubicacion
                });
            }

            Tallere? taller = await _context.Talleres
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.IdTaller == id &&
                    t.FechaInicio != null &&
                    t.InscripcionesTallers.Any(i =>
                        i.IdUsuario == idUsuario.Value && i.Estado != "Cancelada"));

            if (taller is null)
            {
                return RedirectToAction(nameof(MisTalleres));
            }

            return View(new ConfirmacionInscripcionViewModel
            {
                Tipo = "Taller",
                IdActividad = taller.IdTaller,
                Nombre = taller.Nombre,
                Fecha = FormatoFecha(taller.FechaInicio!.Value),
                Horario = FormatoHorario(taller.FechaInicio.Value, taller.FechaFin),
                Lugar = taller.Ubicacion ?? string.Empty,
                ResponsableNombre = taller.ResponsableNombre,
                ResponsableCorreo = taller.ResponsableCorreo,
                ResponsableTelefono = taller.ResponsableTelefono
            });
        }

        private static string EstadoActividad(string estadoActividad, DateTime inicio, DateTime? fin, DateTime ahora)
        {
            if (estadoActividad == ReglasTalleres.Cancelado)
            {
                return "Cancelado";
            }

            if (estadoActividad == ReglasTalleres.Finalizado || (fin ?? inicio) < ahora)
            {
                return "Finalizado";
            }

            return "Próximo";
        }

        [HttpGet]
        public async Task<IActionResult> MisTalleres(string filtro = "Todos")
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var filas = await _context.InscripcionesTallers
                .AsNoTracking()
                .Where(i =>
                    i.IdUsuario == idUsuario.Value &&
                    i.Estado != "Cancelada" &&
                    i.IdTallerNavigation.FechaInicio != null)
                .Select(i => new
                {
                    i.IdTaller,
                    i.IdTallerNavigation.Nombre,
                    FechaInicio = i.IdTallerNavigation.FechaInicio!.Value,
                    i.IdTallerNavigation.FechaFin,
                    i.IdTallerNavigation.Ubicacion,
                    i.IdTallerNavigation.ImagenUrl,
                    i.IdTallerNavigation.ResponsableNombre,
                    EstadoTaller = i.IdTallerNavigation.Estado
                })
                .ToListAsync();

            DateTime ahora = DateTime.Now;

            List<MiTallerViewModel> todos = filas
                .Select(f => new MiTallerViewModel
                {
                    IdTaller = f.IdTaller,
                    Nombre = f.Nombre,
                    FechaInicio = f.FechaInicio,
                    Fecha = FormatoFecha(f.FechaInicio),
                    Horario = FormatoHorario(f.FechaInicio, f.FechaFin),
                    Ubicacion = f.Ubicacion ?? string.Empty,
                    ImagenUrl = f.ImagenUrl,
                    ResponsableNombre = f.ResponsableNombre,
                    Estado = EstadoActividad(f.EstadoTaller, f.FechaInicio, f.FechaFin, ahora)
                })
                .ToList();

            IEnumerable<MiTallerViewModel> filtrados = filtro switch
            {
                "Proximos" => todos.Where(t => t.Estado == "Próximo").OrderBy(t => t.FechaInicio),
                "Finalizados" => todos.Where(t => t.Estado == "Finalizado").OrderByDescending(t => t.FechaInicio),
                _ => todos.OrderBy(t => t.Estado == "Próximo" ? 0 : 1).ThenBy(t => t.FechaInicio)
            };

            return View(new MisTalleresViewModel
            {
                Filtro = filtro is "Proximos" or "Finalizados" ? filtro : "Todos",
                Total = todos.Count,
                Talleres = filtrados.ToList()
            });
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmarCancelacionTaller(int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Tallere? taller = await ObtenerTallerCancelableAsync(id, idUsuario.Value);

            if (taller is null)
            {
                TempData["ErrorTaller"] = "Este registro ya no se puede cancelar.";

                return RedirectToAction(nameof(MisTalleres));
            }

            DateTime inicio = taller.FechaInicio!.Value;

            return View(new CancelarRegistroTallerViewModel
            {
                IdTaller = taller.IdTaller,
                Nombre = taller.Nombre,
                Fecha = FormatoFecha(inicio),
                Horario = FormatoHorario(inicio, taller.FechaFin),
                Ubicacion = taller.Ubicacion ?? string.Empty,
                MenosDe24Horas = (inicio - DateTime.Now).TotalHours < ReglasTalleres.HorasLimiteCancelacion
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarRegistroTaller(int id, bool confirmar = false)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (!confirmar)
            {
                return RedirectToAction(nameof(ConfirmarCancelacionTaller), new { id });
            }

            Tallere? taller = await ObtenerTallerCancelableAsync(id, idUsuario.Value);

            if (taller is null)
            {
                TempData["ErrorTaller"] = "Este registro ya no se puede cancelar.";

                return RedirectToAction(nameof(MisTalleres));
            }

            InscripcionesTaller inscripcion = await _context.InscripcionesTallers
                .FirstAsync(i =>
                    i.IdTaller == id &&
                    i.IdUsuario == idUsuario.Value &&
                    i.Estado != "Cancelada");

            inscripcion.Estado = ReglasTalleres.InscripcionCancelada;

            await _context.SaveChangesAsync();

            TempData["MensajeTaller"] =
                $"Cancelaste tu registro en «{taller.Nombre}». El cupo quedó disponible para otras personas.";

            return RedirectToAction(nameof(MisTalleres));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarTallerCancelado(int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            InscripcionesTaller? inscripcion = await _context.InscripcionesTallers
                .Include(i => i.IdTallerNavigation)
                .FirstOrDefaultAsync(i =>
                    i.IdTaller == id &&
                    i.IdUsuario == idUsuario.Value &&
                    i.IdTallerNavigation.Estado == ReglasTalleres.Cancelado);

            if (inscripcion is null)
            {
                TempData["ErrorTaller"] = "El taller no está disponible para eliminarlo.";

                return RedirectToAction(nameof(MisTalleres));
            }

            _context.InscripcionesTallers.Remove(inscripcion);
            await _context.SaveChangesAsync();

            TempData["MensajeTaller"] =
                $"El taller cancelado «{inscripcion.IdTallerNavigation.Nombre}» fue eliminado de tus talleres.";

            return RedirectToAction(nameof(MisTalleres));
        }

        private async Task<Tallere?> ObtenerTallerCancelableAsync(int idTaller, int idUsuario)
        {
            DateTime ahora = DateTime.Now;

            return await _context.Talleres
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.IdTaller == idTaller &&
                    t.Estado == ReglasTalleres.Programado &&
                    t.FechaInicio != null &&
                    t.FechaInicio > ahora &&
                    t.InscripcionesTallers.Any(i =>
                        i.IdUsuario == idUsuario && i.Estado != "Cancelada"));
        }

        [HttpGet]
        public async Task<IActionResult> MisInscripciones()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario is null)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            DateTime ahora = DateTime.Now;

            var eventosCalificados = await _context.ComentariosResenas
                .AsNoTracking()
                .Where(c =>
                    c.IdUsuario == idUsuario.Value &&
                    c.IdEvento != null &&
                    c.Estado == "Visible")
                .Select(c => c.IdEvento!.Value)
                .ToListAsync();

            var eventos = await _context.InscripcionesEventos
                .AsNoTracking()
                .Where(i => i.IdUsuario == idUsuario.Value)
                .Select(i => new
                {
                    i.IdEvento,
                    i.IdEventoNavigation.Nombre,
                    i.IdEventoNavigation.FechaInicio,
                    i.IdEventoNavigation.FechaFin,
                    i.IdEventoNavigation.Ubicacion,
                    i.IdEventoNavigation.ImagenUrl,
                    EstadoActividad = i.IdEventoNavigation.Estado,
                    EstadoInscripcion = i.Estado
                })
                .ToListAsync();

            var talleres = await _context.InscripcionesTallers
                .AsNoTracking()
                .Where(i =>
                    i.IdUsuario == idUsuario.Value &&
                    i.IdTallerNavigation.FechaInicio != null)
                .Select(i => new
                {
                    i.IdTaller,
                    i.IdTallerNavigation.Nombre,
                    FechaInicio = i.IdTallerNavigation.FechaInicio!.Value,
                    i.IdTallerNavigation.FechaFin,
                    i.IdTallerNavigation.Ubicacion,
                    i.IdTallerNavigation.ImagenUrl,
                    EstadoActividad = i.IdTallerNavigation.Estado,
                    EstadoInscripcion = i.Estado
                })
                .ToListAsync();

            List<(DateTime Orden, InscripcionUsuarioViewModel Item)> lista = [];

            foreach (var e in eventos)
            {
                lista.Add((e.FechaInicio, new InscripcionUsuarioViewModel
                {
                    Id = e.IdEvento,
                    Tipo = "Evento",
                    TieneResena = eventosCalificados.Contains(e.IdEvento),
                    Nombre = e.Nombre,
                    Fecha = e.FechaInicio.ToString("d 'de' MMMM, h:mm tt", CulturaCr),
                    Ubicacion = e.Ubicacion,
                    Estado = e.EstadoInscripcion == "Cancelada"
                        ? "Cancelado"
                        : EstadoActividad(e.EstadoActividad, e.FechaInicio, e.FechaFin, ahora),
                    Imagen = string.IsNullOrWhiteSpace(e.ImagenUrl) ? "/images/hero-feria.jpg" : e.ImagenUrl
                }));
            }

            foreach (var t in talleres)
            {
                lista.Add((t.FechaInicio, new InscripcionUsuarioViewModel
                {
                    Id = t.IdTaller,
                    Tipo = "Taller",
                    Nombre = t.Nombre,
                    Fecha = t.FechaInicio.ToString("d 'de' MMMM, h:mm tt", CulturaCr),
                    Ubicacion = t.Ubicacion ?? string.Empty,
                    Estado = t.EstadoInscripcion == "Cancelada"
                        ? "Cancelado"
                        : EstadoActividad(t.EstadoActividad, t.FechaInicio, t.FechaFin, ahora),
                    Imagen = string.IsNullOrWhiteSpace(t.ImagenUrl) ? "/images/taller-ceramica.jpg" : t.ImagenUrl
                }));
            }

            return View(lista
                .OrderByDescending(x => x.Orden)
                .Select(x => x.Item)
                .ToList());
        }


        [HttpGet]
        public async Task<IActionResult> PuntosRecompensas()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Usuario? usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (usuario is null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var movimientos = await _context.MovimientosPuntos
                .AsNoTracking()
                .Where(m => m.IdUsuario == idUsuario.Value)
                .OrderByDescending(m => m.FechaMovimiento)
                .ThenByDescending(m => m.IdMovimientoPuntos)
                .Select(m => new MovimientoPuntosViewModel
                {
                    Fecha = m.FechaMovimiento,
                    Descripcion = m.Motivo,
                    Puntos = m.Puntos,
                    Tipo = m.TipoMovimiento
                })
                .ToListAsync();

            int saldoPuntos = movimientos.Sum(m => m.Puntos);


            var recompensas = await _context.Recompensas
                .AsNoTracking()
                .Where(r => r.Activa)
                .OrderBy(r => r.CostoPuntos)
                .Select(r => new RecompensaViewModel
                {
                    Id = r.IdRecompensa,
                    Nombre = r.Nombre,
                    Descripcion = r.Descripcion ?? "",
                    CostoPuntos = r.CostoPuntos,
                    Icono = r.Icono ?? "bi-gift-fill",
                    Disponible = saldoPuntos >= r.CostoPuntos
                })
                .ToListAsync();



            var recompensasCanjeadas = await _context.CanjesRecompensas
    .AsNoTracking()
    .Where(c => c.IdUsuario == idUsuario.Value)
    .OrderByDescending(c => c.FechaCanje)
    .ThenByDescending(c => c.IdCanje)
    .Select(c => new RecompensaCanjeadaViewModel
    {
        Nombre = c.IdRecompensaNavigation.Nombre,
        PuntosUtilizados = c.PuntosUtilizados,
        FechaCanje = c.FechaCanje,
        Estado = c.Estado
    })
    .ToListAsync();

            PuntosRecompensasViewModel modelo = new()
            {
                NombreUsuario = usuario.Nombre,
                SaldoPuntos = saldoPuntos,
                CodigoCliente = $"CC-{usuario.IdUsuario}",

                Movimientos = movimientos,

                Recompensas = recompensas,

                RecompensasCanjeadas = recompensasCanjeadas
            };

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CanjearRecompensa(int idRecompensa)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            await using var transaccion = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                bool usuarioActivo = await _context.Usuarios
                    .AnyAsync(u => u.IdUsuario == idUsuario.Value
                                && u.Estado == "Activo");

                if (!usuarioActivo)
                {
                    await transaccion.RollbackAsync();
                    HttpContext.Session.Clear();
                    return RedirectToAction("IniciarSesion", "Cuenta");
                }

                var recompensa = await _context.Recompensas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.IdRecompensa == idRecompensa
                                           && r.Activa);

                if (recompensa == null)
                {
                    await transaccion.RollbackAsync();

                    TempData["Error"] = "La recompensa no está disponible.";
                    return RedirectToAction(nameof(PuntosRecompensas));
                }

                int saldoPuntos = await _context.MovimientosPuntos
                    .Where(m => m.IdUsuario == idUsuario.Value)
                    .SumAsync(m => (int?)m.Puntos) ?? 0;

                if (saldoPuntos < recompensa.CostoPuntos)
                {
                    await transaccion.RollbackAsync();

                    int puntosFaltantes = recompensa.CostoPuntos - saldoPuntos;

                    TempData["Error"] =
                        $"No tienes puntos suficientes. Te faltan {puntosFaltantes} puntos.";

                    return RedirectToAction(nameof(PuntosRecompensas));
                }

                var canje = new CanjesRecompensa
                {
                    IdUsuario = idUsuario.Value,
                    IdRecompensa = recompensa.IdRecompensa,
                    PuntosUtilizados = recompensa.CostoPuntos,
                    FechaCanje = DateTime.Now,
                    Estado = "Canjeado"
                };

                _context.CanjesRecompensas.Add(canje);

                var movimiento = new MovimientosPunto
                {
                    IdUsuario = idUsuario.Value,
                    TipoMovimiento = "Canje",
                    Puntos = -recompensa.CostoPuntos,
                    Motivo = $"Canje de recompensa: {recompensa.Nombre}",
                    FechaMovimiento = DateTime.Now
                };

                _context.MovimientosPuntos.Add(movimiento);

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                TempData["Exito"] =
                    $"Canjeaste correctamente la recompensa \"{recompensa.Nombre}\" por {recompensa.CostoPuntos} puntos.";
            }
            catch (Exception)
            {
                await transaccion.RollbackAsync();

                TempData["Error"] =
                    "No se pudo completar el canje. Inténtalo nuevamente.";
            }

            return RedirectToAction(nameof(PuntosRecompensas));
        }


        [HttpGet]
        public async Task<IActionResult> Favoritos()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            bool usuarioActivo = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (!usuarioActivo)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            List<Favorito> favoritos = await _context.Favoritos
                .AsNoTracking()
                .Where(f => f.IdUsuario == idUsuario.Value)
                .Include(f => f.IdProductoNavigation)
                    .ThenInclude(p => p!.ProductoImagene)
                .Include(f => f.IdEmprendimientoNavigation)
                .Include(f => f.IdEventoNavigation)
                .Include(f => f.IdTallerNavigation)
                .OrderByDescending(f => f.FechaRegistro)
                .ToListAsync();

            List<FavoritoUsuarioViewModel> modelo = new();

            foreach (Favorito favorito in favoritos)
            {
                if (favorito.IdProductoNavigation is Producto producto)
                {
                    modelo.Add(new FavoritoUsuarioViewModel
                    {
                        Id = producto.IdProducto,
                        Tipo = "Producto",
                        Nombre = producto.Nombre,
                        Descripcion = producto.Descripcion,
                        Imagen = producto.ProductoImagene?.UrlImagen
                            ?? "/images/logo.jpg"
                    });
                }
                else if (favorito.IdEmprendimientoNavigation is Emprendimiento emprendimiento)
                {
                    modelo.Add(new FavoritoUsuarioViewModel
                    {
                        Id = emprendimiento.IdEmprendimiento,
                        Tipo = "Emprendimiento",
                        Nombre = emprendimiento.NombreComercial,
                        Descripcion = emprendimiento.Descripcion,
                        Imagen = emprendimiento.LogoUrl
                            ?? "/images/logo.jpg"
                    });
                }
                else if (favorito.IdEventoNavigation is Evento evento)
                {
                    modelo.Add(new FavoritoUsuarioViewModel
                    {
                        Id = evento.IdEvento,
                        Tipo = "Evento",
                        Nombre = evento.Nombre,
                        Descripcion = evento.Descripcion,
                        Imagen = evento.ImagenUrl
                            ?? "/images/hero-feria.jpg"
                    });
                }
                else if (favorito.IdTallerNavigation is Tallere taller)
                {
                    modelo.Add(new FavoritoUsuarioViewModel
                    {
                        Id = taller.IdTaller,
                        Tipo = "Taller",
                        Nombre = taller.Nombre,
                        Descripcion = taller.Descripcion ?? "",
                        Imagen = taller.ImagenUrl
                            ?? "/images/taller-ceramica.jpg"
                    });
                }
            }

            return View(modelo);
        }


        [HttpGet]
        public async Task<IActionResult> Comentarios()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var resenas = await _context.ComentariosResenas
                .AsNoTracking()
                .Where(c =>
                    c.IdUsuario == idUsuario.Value &&
                    c.Estado != "Eliminado")
                .OrderByDescending(c =>
                    c.FechaEdicion ?? c.FechaPublicacion)
                .Select(c => new
                {
                    c.IdComentario,
                    c.IdProducto,
                    c.IdEmprendimiento,
                    c.IdEvento,
                    c.Contenido,
                    c.Valoracion,
                    c.FechaPublicacion,
                    c.FechaEdicion,

                    NombreProducto = c.IdProductoNavigation != null
                        ? c.IdProductoNavigation.Nombre
                        : null,

                    NombreEmprendimiento = c.IdEmprendimientoNavigation != null
                        ? c.IdEmprendimientoNavigation.NombreComercial
                        : null,

                    NombreEvento = c.IdEventoNavigation != null
                        ? c.IdEventoNavigation.Nombre
                        : null
                })
                .ToListAsync();

            List<ComentarioUsuarioViewModel> modelo = resenas
                .Select(c => new ComentarioUsuarioViewModel
                {
                    Id = c.IdComentario,

                    IdProducto = c.IdProducto,
                    IdEmprendimiento = c.IdEmprendimiento,
                    IdEvento = c.IdEvento,

                    TipoElemento = c.IdProducto.HasValue
                        ? "Producto"
                        : c.IdEmprendimiento.HasValue
                            ? "Emprendimiento"
                            : "Evento",

                    Elemento = c.NombreProducto
                        ?? c.NombreEmprendimiento
                        ?? c.NombreEvento
                        ?? "Elemento no disponible",

                    Comentario = c.Contenido ?? string.Empty,
                    Valoracion = c.Valoracion ?? 0,

                    Fecha = c.FechaEdicion ?? c.FechaPublicacion,
                    Editada = c.FechaEdicion.HasValue
                })
                .ToList();
            var idsProductos = modelo
                .Where(c => c.IdProducto.HasValue)
                .Select(c => c.IdProducto!.Value)
                .Distinct()
                .ToList();

            if (idsProductos.Count > 0)
            {
                var comprasProductos = await _context.VentaDetalles
                    .AsNoTracking()
                    .Where(d =>
                        idsProductos.Contains(d.IdProducto) &&
                        d.IdVentaNavigation.IdUsuario == idUsuario.Value &&
                        (d.IdVentaNavigation.Estado == "Pagada" ||
                         d.IdVentaNavigation.Estado == "En preparacion" ||
                         d.IdVentaNavigation.Estado == "Enviada" ||
                         d.IdVentaNavigation.Estado == "Entregada"))
                    .Select(d => new
                    {
                        d.IdProducto,
                        d.IdVentaNavigation.NumeroOrden,
                        d.IdVentaNavigation.FechaVenta
                    })
                    .OrderByDescending(d => d.FechaVenta)
                    .ToListAsync();

                foreach (var comentario in modelo.Where(c => c.IdProducto.HasValue))
                {
                    comentario.NumeroOrden = comprasProductos
                        .FirstOrDefault(d => d.IdProducto == comentario.IdProducto)
                        ?.NumeroOrden;
                }
            }

            return View(modelo);
        }

        private async Task<(string Elemento, string Tipo)?> ObtenerRelacionEncuestaAsync(int idEncuesta, int idUsuario)
        {
            var encuesta = await _context.Encuestas
                .AsNoTracking()
                .Where(e => e.IdEncuesta == idEncuesta)
                .Select(e => new
                {
                    Eventos = e.IdEventos
                        .Select(x => new { x.IdEvento, x.Nombre, Fin = (DateTime?)(x.FechaFin ?? x.FechaInicio) })
                        .ToList(),
                    Talleres = e.IdTallers
                        .Select(x => new { x.IdTaller, x.Nombre, Fin = x.FechaFin ?? x.FechaInicio })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (encuesta is null)
            {
                return null;
            }

            DateTime ahora = DateTime.Now;

            HashSet<int> eventosAsistidos = (await _context.RegistrosAsistencia
                .AsNoTracking()
                .Where(a => a.IdUsuario == idUsuario && a.IdEvento != null)
                .Select(a => a.IdEvento!.Value)
                .ToListAsync()).ToHashSet();

            HashSet<int> talleresAsistidos = (await _context.RegistrosAsistencia
                .AsNoTracking()
                .Where(a => a.IdUsuario == idUsuario && a.IdTaller != null)
                .Select(a => a.IdTaller!.Value)
                .ToListAsync()).ToHashSet();

            HashSet<int> eventosInscritos = (await _context.InscripcionesEventos
                .AsNoTracking()
                .Where(i => i.IdUsuario == idUsuario && i.Estado == "Confirmada")
                .Select(i => i.IdEvento)
                .ToListAsync()).ToHashSet();

            HashSet<int> talleresInscritos = (await _context.InscripcionesTallers
                .AsNoTracking()
                .Where(i => i.IdUsuario == idUsuario && i.Estado != "Cancelada")
                .Select(i => i.IdTaller)
                .ToListAsync()).ToHashSet();

            foreach (var evento in encuesta.Eventos)
            {
                if (eventosAsistidos.Contains(evento.IdEvento) ||
                    (eventosInscritos.Contains(evento.IdEvento) && evento.Fin.HasValue && evento.Fin.Value < ahora))
                {
                    return (evento.Nombre, "Evento");
                }
            }

            foreach (var taller in encuesta.Talleres)
            {
                if (talleresAsistidos.Contains(taller.IdTaller) ||
                    (talleresInscritos.Contains(taller.IdTaller) && taller.Fin.HasValue && taller.Fin.Value < ahora))
                {
                    return (taller.Nombre, "Taller");
                }
            }

            return null;
        }

        [HttpGet]
        public async Task<IActionResult> Encuestas()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            var encuestas = await _context.Encuestas
                .AsNoTracking()
                .Where(e => e.Estado == ReglasEncuestas.Publicada ||
                            e.RespuestasEncuesta.Any(r => r.IdUsuario == idUsuario.Value))
                .OrderByDescending(e => e.FechaPublicacion ?? e.FechaCreacion)
                .Select(e => new
                {
                    e.IdEncuesta,
                    e.Titulo,
                    e.Estado,
                    Respondida = e.RespuestasEncuesta.Where(r => r.IdUsuario == idUsuario.Value)
                        .Select(r => (DateTime?)r.FechaRespuesta)
                        .FirstOrDefault()
                })
                .ToListAsync();

            List<EncuestaUsuarioViewModel> modelo = [];

            foreach (var encuesta in encuestas)
            {
                var relacion = await ObtenerRelacionEncuestaAsync(encuesta.IdEncuesta, idUsuario.Value);

                if (relacion is null)
                {
                    continue;
                }

                bool respondida = encuesta.Respondida.HasValue;

                if (!respondida && encuesta.Estado != ReglasEncuestas.Publicada)
                {
                    continue;
                }

                modelo.Add(new EncuestaUsuarioViewModel
                {
                    Id = encuesta.IdEncuesta,
                    Nombre = encuesta.Titulo,
                    ElementoRelacionado = relacion.Value.Elemento,
                    TipoElemento = relacion.Value.Tipo,
                    Estado = respondida ? "Respondida" : "Pendiente",
                    FechaLimite = respondida
                        ? "Respondida el " + encuesta.Respondida!.Value.ToString("dd/MM/yyyy")
                        : "Disponible para responder"
                });
            }

            return View(modelo);
        }

        private async Task<ResponderEncuestaViewModel?> CargarEncuestaParaResponderAsync(int idEncuesta, string elemento)
        {
            Encuesta? encuesta = await _context.Encuestas
                .AsNoTracking()
                .Include(e => e.PreguntasEncuesta).ThenInclude(p => p.OpcionesPregunta)
                .FirstOrDefaultAsync(e => e.IdEncuesta == idEncuesta);

            if (encuesta is null)
            {
                return null;
            }

            return new ResponderEncuestaViewModel
            {
                IdEncuesta = encuesta.IdEncuesta,
                NombreEncuesta = encuesta.Titulo,
                Descripcion = encuesta.Descripcion,
                ElementoRelacionado = elemento,
                Preguntas = encuesta.PreguntasEncuesta
                    .OrderBy(p => p.OrdenVisual)
                    .Select(p => new PreguntaRespuestaViewModel
                    {
                        IdPregunta = p.IdPregunta,
                        Texto = p.Texto,
                        Tipo = p.TipoPregunta,
                        Obligatoria = p.Obligatoria,
                        Opciones = p.OpcionesPregunta
                            .OrderBy(o => o.OrdenVisual)
                            .Select(o => new OpcionRespuestaViewModel { IdOpcion = o.IdOpcion, Texto = o.Texto })
                            .ToList()
                    })
                    .ToList()
            };
        }

        [HttpGet]
        public async Task<IActionResult> ResponderEncuesta(int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (await _context.RespuestasEncuesta.AnyAsync(r => r.IdEncuesta == id && r.IdUsuario == idUsuario.Value))
            {
                TempData["ErrorEncuesta"] = "Esta encuesta ya fue respondida. No es posible enviarla de nuevo.";

                return RedirectToAction(nameof(Encuestas));
            }

            Encuesta? encuesta = await _context.Encuestas
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEncuesta == id);

            var relacion = await ObtenerRelacionEncuestaAsync(id, idUsuario.Value);

            if (encuesta is null || encuesta.Estado != ReglasEncuestas.Publicada || relacion is null)
            {
                TempData["ErrorEncuesta"] = "La encuesta no está disponible para tu cuenta.";

                return RedirectToAction(nameof(Encuestas));
            }

            ResponderEncuestaViewModel? modelo = await CargarEncuestaParaResponderAsync(id, relacion.Value.Elemento);

            return modelo is null ? RedirectToAction(nameof(Encuestas)) : View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResponderEncuesta(ResponderEncuestaViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (await _context.RespuestasEncuesta.AnyAsync(r => r.IdEncuesta == modelo.IdEncuesta && r.IdUsuario == idUsuario.Value))
            {
                TempData["ErrorEncuesta"] = "Esta encuesta ya fue respondida. No es posible enviarla de nuevo.";

                return RedirectToAction(nameof(Encuestas));
            }

            Encuesta? encuesta = await _context.Encuestas
                .AsNoTracking()
                .Include(e => e.PreguntasEncuesta).ThenInclude(p => p.OpcionesPregunta)
                .FirstOrDefaultAsync(e => e.IdEncuesta == modelo.IdEncuesta);

            var relacion = await ObtenerRelacionEncuestaAsync(modelo.IdEncuesta, idUsuario.Value);

            if (encuesta is null || encuesta.Estado != ReglasEncuestas.Publicada || relacion is null)
            {
                TempData["ErrorEncuesta"] = "La encuesta no está disponible para tu cuenta.";

                return RedirectToAction(nameof(Encuestas));
            }

            ModelState.Clear();

            Dictionary<int, PreguntaRespuestaViewModel> enviadas = (modelo.Preguntas ?? [])
                .GroupBy(p => p.IdPregunta)
                .ToDictionary(g => g.Key, g => g.First());

            List<RespuestaDetalle> detalles = [];
            int pendientes = 0;

            foreach (PreguntasEncuestum pregunta in encuesta.PreguntasEncuesta.OrderBy(p => p.OrdenVisual))
            {
                enviadas.TryGetValue(pregunta.IdPregunta, out PreguntaRespuestaViewModel? respuesta);

                if (pregunta.TipoPregunta == ReglasEncuestas.TipoOpcion)
                {
                    bool valida = respuesta?.IdOpcion is int idOpcion &&
                                  pregunta.OpcionesPregunta.Any(o => o.IdOpcion == idOpcion);

                    if (valida)
                    {
                        detalles.Add(new RespuestaDetalle
                        {
                            IdPregunta = pregunta.IdPregunta,
                            IdOpcion = respuesta!.IdOpcion
                        });
                    }
                    else if (pregunta.Obligatoria)
                    {
                        pendientes++;
                    }
                }
                else if (pregunta.TipoPregunta == ReglasEncuestas.TipoEscala)
                {
                    bool valida = respuesta?.Valor is int valor &&
                                  valor >= ReglasEncuestas.EscalaMinima &&
                                  valor <= ReglasEncuestas.EscalaMaxima;

                    if (valida)
                    {
                        detalles.Add(new RespuestaDetalle
                        {
                            IdPregunta = pregunta.IdPregunta,
                            ValorNumerico = respuesta!.Valor
                        });
                    }
                    else if (pregunta.Obligatoria)
                    {
                        pendientes++;
                    }
                }
                else
                {
                    string texto = (respuesta?.RespuestaTexto ?? string.Empty).Trim();

                    if (texto.Length > 0)
                    {
                        detalles.Add(new RespuestaDetalle
                        {
                            IdPregunta = pregunta.IdPregunta,
                            RespuestaTexto = texto.Length > 1000 ? texto[..1000] : texto
                        });
                    }
                    else if (pregunta.Obligatoria)
                    {
                        pendientes++;
                    }
                }
            }

            if (pendientes > 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Responde las preguntas obligatorias pendientes antes de enviar ({pendientes}).");

                ResponderEncuestaViewModel? recarga =
                    await CargarEncuestaParaResponderAsync(modelo.IdEncuesta, relacion.Value.Elemento);

                if (recarga is null)
                {
                    return RedirectToAction(nameof(Encuestas));
                }

                foreach (PreguntaRespuestaViewModel pregunta in recarga.Preguntas)
                {
                    if (enviadas.TryGetValue(pregunta.IdPregunta, out PreguntaRespuestaViewModel? previa))
                    {
                        pregunta.IdOpcion = previa.IdOpcion;
                        pregunta.Valor = previa.Valor;
                        pregunta.RespuestaTexto = previa.RespuestaTexto;
                    }
                }

                return View(recarga);
            }

            RespuestasEncuestum registro = new()
            {
                IdEncuesta = encuesta.IdEncuesta,
                IdUsuario = idUsuario.Value,
                FechaRespuesta = DateTime.Now
            };

            foreach (RespuestaDetalle detalle in detalles)
            {
                registro.RespuestaDetalles.Add(detalle);
            }

            _context.RespuestasEncuesta.Add(registro);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorEncuesta"] = "Esta encuesta ya fue respondida. No es posible enviarla de nuevo.";

                return RedirectToAction(nameof(Encuestas));
            }

            TempData["MensajeEncuesta"] = "Gracias por tu opinión. Tus respuestas se registraron correctamente.";

            return RedirectToAction(nameof(Encuestas));
        }

        [HttpGet]
        public async Task<IActionResult> Notificaciones(string? filtro = null)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            string filtroActual = NotificacionService.NormalizarFiltro(filtro);

            var notificaciones = await _notificaciones
                .Consultar(idUsuario.Value, filtroActual)
                .OrderByDescending(n => n.FechaEnvio)
                .ThenByDescending(n => n.IdNotificacion)
                .Select(n => new NotificacionListadoViewModel
                {
                    Id = (int)n.IdNotificacion,
                    Tipo = n.Tipo,
                    NumeroOrden = n.NumeroOrden,

                    // HU-70: Referencia al detalle del favorito.
                    TipoReferencia = n.TipoReferencia,
                    IdReferencia = n.IdReferencia,

                    Titulo = n.Titulo,
                    Mensaje = n.Mensaje,
                    Fecha = n.FechaEnvio.ToString("dd/MM/yyyy HH:mm"),
                    Icono = n.Tipo == "Compra"
                        ? "bi-bag-check-fill"
                        : n.Tipo == "Evento"
                            ? "bi-calendar-check-fill"
                            : n.Tipo == "Puntos"
                                ? "bi-star-fill"
                                : n.Tipo == "Promoción"
                                    ? "bi-megaphone-fill"
                                    : "bi-bell-fill",
                    Leida = n.Leida
                })
                .ToListAsync();

            ViewBag.Filtro = filtroActual;
            ViewBag.NoLeidas = await _notificaciones.ContarNoLeidasAsync(idUsuario.Value);

            return View(notificaciones);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarNotificacion(int id, bool leida, string? filtro)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            await _notificaciones.CambiarLecturaAsync(idUsuario.Value, id, leida);

            return RedirectToAction(nameof(Notificaciones), new { filtro });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarTodasNotificaciones(string? filtro)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            await _notificaciones.MarcarTodasLeidasAsync(idUsuario.Value);

            return RedirectToAction(nameof(Notificaciones), new { filtro });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarNotificacion(int id, string? filtro)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            await _notificaciones.EliminarAsync(idUsuario.Value, id);

            return RedirectToAction(nameof(Notificaciones), new { filtro });
        }

        // HU-49: Consultar las preferencias de notificación.
        [HttpGet]
        public async Task<IActionResult> Preferencias()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            PreferenciasNotificacion? preferencias = await _context.PreferenciasNotificacions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdUsuario == idUsuario.Value);

            PreferenciasNotificacionViewModel modelo = preferencias is null
                ? ObtenerPreferenciasPredeterminadas()
                : new PreferenciasNotificacionViewModel
                {
                    Compras = preferencias.Compras,
                    Eventos = preferencias.Eventos,
                    Talleres = preferencias.Talleres,
                    Promociones = preferencias.Promociones,
                    Recordatorios = preferencias.Recordatorios,
                    CanalCorreo = preferencias.CanalCorreo,
                    CanalPlataforma = preferencias.CanalPlataforma,
                    FrecuenciaCorreo = preferencias.FrecuenciaCorreo
                };

            return View(modelo);
        }

        // HU-49: Guardar las preferencias de notificación.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Preferencias(
            PreferenciasNotificacionViewModel modelo
        )
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            if (!modelo.CanalCorreo && !modelo.CanalPlataforma)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Seleccione al menos un canal de notificación."
                );
            }

            string[] frecuenciasValidas =
    { "Inmediata", "Diaria", "Semanal", "Nunca" };

            if (!string.IsNullOrWhiteSpace(modelo.FrecuenciaCorreo) &&
                !frecuenciasValidas.Contains(modelo.FrecuenciaCorreo))
            {
                ModelState.AddModelError(
                    nameof(modelo.FrecuenciaCorreo),
                    "Seleccione una frecuencia válida."
                );
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            PreferenciasNotificacion? preferencias = await _context.PreferenciasNotificacions
                .FirstOrDefaultAsync(p => p.IdUsuario == idUsuario.Value);

            if (preferencias is null)
            {
                preferencias = new PreferenciasNotificacion
                {
                    IdUsuario = idUsuario.Value
                };

                _context.PreferenciasNotificacions.Add(preferencias);
            }

            AplicarPreferencias(preferencias, modelo);

            await _context.SaveChangesAsync();

            TempData["MensajePreferencias"] =
                "Tus preferencias se guardaron correctamente.";

            return RedirectToAction(nameof(Preferencias));
        }

        // HU-49: Restaurar los valores predeterminados.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestaurarPreferencias()
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            PreferenciasNotificacion? preferencias = await _context.PreferenciasNotificacions
                .FirstOrDefaultAsync(p => p.IdUsuario == idUsuario.Value);

            if (preferencias is not null)
            {
                AplicarPreferencias(
                    preferencias,
                    ObtenerPreferenciasPredeterminadas()
                );

                await _context.SaveChangesAsync();
            }

            TempData["MensajePreferencias"] =
                "Se restablecieron los valores predeterminados.";

            return RedirectToAction(nameof(Preferencias));
        }

        private static PreferenciasNotificacionViewModel ObtenerPreferenciasPredeterminadas()
        {
            return new PreferenciasNotificacionViewModel
            {
                Compras = true,
                Eventos = true,
                Talleres = true,
                Promociones = true,
                Recordatorios = true,
                CanalCorreo = true,
                CanalPlataforma = true,
                FrecuenciaCorreo = "Inmediata"
            };
        }

        private static void AplicarPreferencias(
            PreferenciasNotificacion destino,
            PreferenciasNotificacionViewModel origen)
        {
            destino.Compras = origen.Compras;
            destino.Eventos = origen.Eventos;
            destino.Talleres = origen.Talleres;
            destino.Promociones = origen.Promociones;
            destino.Recordatorios = origen.Recordatorios;
            destino.CanalCorreo = origen.CanalCorreo;
            destino.CanalPlataforma = origen.CanalPlataforma;
            destino.FrecuenciaCorreo = origen.FrecuenciaCorreo;
        }

        [HttpGet]
        public IActionResult MiQr()
        {
            return View();
        }

        private async Task CargarProvinciasPerfilAsync(
    PerfilUsuarioViewModel modelo)
        {
            modelo.Provincias = await _context.Provincias
                .OrderBy(p => p.Nombre)
                .Select(p =>
                    new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value = p.IdProvincia.ToString(),
                        Text = p.Nombre
                    })
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> SolicitarEmprendimiento(int? idCategoria)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Usuario? usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (usuario is null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Emprendimiento? emprendimiento = await _context.Emprendimientos
                .AsNoTracking()
                .Include(e => e.MotivosRechazos)
                .FirstOrDefaultAsync(e =>
                    e.IdUsuarioPropietario == usuario.IdUsuario);

            if (emprendimiento is not null &&
                emprendimiento.EstadoAprobacion != "Rechazado")
            {
                TempData["MensajePanel"] =
                    "Ya existe una solicitud de emprendimiento asociada a tu cuenta.";

                return RedirectToAction(nameof(Panel));
            }

            // Permitir corregir una solicitud previamente rechazada.
            ViewBag.EsReintento = emprendimiento is not null;

            ViewBag.MotivoRechazo = emprendimiento?.MotivosRechazos
                .OrderByDescending(m => m.FechaRechazo)
                .FirstOrDefault()?.Motivo;

            SolicitudEmprendimientoViewModel modelo = new()
            {
                NombreComercial = emprendimiento?.NombreComercial
                    ?? string.Empty,

                Descripcion = emprendimiento?.Descripcion
                    ?? string.Empty,

                IdCategoria = emprendimiento?.IdCategoria
                    ?? idCategoria,

                Cedula = emprendimiento?.CedulaJuridica
                    ?? string.Empty,

                Telefono = emprendimiento?.Telefono
                    ?? usuario.Telefono
                    ?? string.Empty,

                Correo = emprendimiento?.Correo
                    ?? usuario.Correo,

                SitioWeb = emprendimiento?.SitioWeb,
                Instagram = emprendimiento?.Instagram,
                Facebook = emprendimiento?.Facebook,

                ParticipaClubCreativo = true,
                ParticipaHechoEnCr = false,
                InformacionParticipacion = string.Empty,
                ConfirmaInformacion = false
            };

            modelo.Categorias = await CargarCategoriasEmprendimientoAsync();

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SolicitarEmprendimiento(
    SolicitudEmprendimientoViewModel modelo)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!idUsuario.HasValue)
            {
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            Usuario? usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario.Value &&
                    u.Estado == "Activo");

            if (usuario is null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("IniciarSesion", "Cuenta");
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            Emprendimiento? emprendimiento = await _context.Emprendimientos
                .Include(e => e.EmprendimientoRevisione)
                .Include(e => e.MotivosRechazos)
                .FirstOrDefaultAsync(e =>
                    e.IdUsuarioPropietario == usuario.IdUsuario);

            if (emprendimiento is not null &&
                emprendimiento.EstadoAprobacion != "Rechazado")
            {
                TempData["MensajePanel"] =
                    "Ya existe una solicitud de emprendimiento asociada a tu cuenta.";

                return RedirectToAction(nameof(Panel));
            }

            bool esReintento = emprendimiento is not null;

            ViewBag.EsReintento = esReintento;

            ViewBag.MotivoRechazo = emprendimiento?.MotivosRechazos
                .OrderByDescending(m => m.FechaRechazo)
                .FirstOrDefault()?.Motivo;

            bool nombreEnUso = await _context.Emprendimientos
                .AnyAsync(e =>
                    e.NombreComercial == modelo.NombreComercial.Trim() &&
                    (emprendimiento == null ||
                     e.IdEmprendimiento != emprendimiento.IdEmprendimiento));

            if (nombreEnUso)
            {
                ModelState.AddModelError(
                    nameof(modelo.NombreComercial),
                    "Ya existe un emprendimiento con ese nombre comercial.");
            }

            if (!modelo.ConfirmaInformacion)
            {
                ModelState.AddModelError(
                    nameof(modelo.ConfirmaInformacion),
                    "Debe confirmar que la información suministrada es correcta."
                );
            }

            if (modelo.IdCategoria.HasValue)
            {
                bool categoriaExiste =
                    await _context.Categorias.AnyAsync(c =>
                        c.IdCategoria == modelo.IdCategoria.Value &&
                        c.Modulo == "Emprendimientos" &&
                        c.Activa);

                if (!categoriaExiste)
                {
                    ModelState.AddModelError(
                        nameof(modelo.IdCategoria),
                        "La categoría seleccionada no es válida."
                    );
                }
            }

            if (!ModelState.IsValid)
            {
                modelo.Categorias = await CargarCategoriasEmprendimientoAsync();
                return View(modelo);
            }

            try
            {
                if (emprendimiento is null)
                {
                    emprendimiento = new Emprendimiento
                    {
                        IdUsuarioPropietario = usuario.IdUsuario,
                        LogoUrl = null,
                        Activo = true
                    };

                    await _context.Emprendimientos.AddAsync(emprendimiento);
                }

                // Actualizar los datos de la solicitud.
                emprendimiento.IdCategoria = modelo.IdCategoria;
                emprendimiento.NombreComercial = modelo.NombreComercial.Trim();
                emprendimiento.Descripcion = modelo.Descripcion.Trim();
                emprendimiento.CedulaJuridica = modelo.Cedula.Trim();
                emprendimiento.Telefono = modelo.Telefono.Trim();
                emprendimiento.Correo = modelo.Correo.Trim().ToLowerInvariant();

                emprendimiento.SitioWeb =
                    string.IsNullOrWhiteSpace(modelo.SitioWeb)
                        ? null
                        : modelo.SitioWeb.Trim();

                emprendimiento.Instagram =
                    string.IsNullOrWhiteSpace(modelo.Instagram)
                        ? null
                        : modelo.Instagram.Trim();

                emprendimiento.Facebook =
                    string.IsNullOrWhiteSpace(modelo.Facebook)
                        ? null
                        : modelo.Facebook.Trim();

                emprendimiento.ParticipaClubCreativo = true;
                emprendimiento.ParticipaHechoEnCr = false;

                emprendimiento.EstadoAprobacion = "Pendiente";

                await _context.SaveChangesAsync();

                // Reutilizar la revisión existente cuando sea un reintento.
                if (emprendimiento.EmprendimientoRevisione is not null)
                {
                    emprendimiento.EmprendimientoRevisione.FechaSolicitud =
                        DateTime.Now;

                    emprendimiento.EmprendimientoRevisione.FechaResolucion =
                        null;
                }
                else
                {
                    EmprendimientoRevisione revision = new()
                    {
                        IdEmprendimiento = emprendimiento.IdEmprendimiento,
                        FechaSolicitud = DateTime.Now,
                        FechaResolucion = null
                    };

                    await _context.EmprendimientoRevisiones.AddAsync(revision);
                }

                await _context.SaveChangesAsync();

                await transaccion.CommitAsync();

                TempData["MensajePanel"] = esReintento
                    ? "Tu solicitud corregida fue enviada nuevamente y se encuentra pendiente de revisión."
                    : "Tu solicitud para formar parte de Club Creativo fue enviada correctamente y se encuentra pendiente de revisión.";

                return RedirectToAction(nameof(Panel));
            }
            catch (Exception ex)
            {
                await transaccion.RollbackAsync();

                _logger.LogError(
                    ex,
                    "Error al enviar la solicitud de emprendimiento del usuario {IdUsuario}.",
                    usuario.IdUsuario);

                ModelState.AddModelError(
                    string.Empty,
                    "Ocurrió un error al enviar la solicitud. Intente nuevamente."
                );

                modelo.Categorias = await CargarCategoriasEmprendimientoAsync();

                return View(modelo);
            }
        }

        private async Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>>
            CargarCategoriasEmprendimientoAsync()
        {
            return await _context.Categorias
                .Where(c =>
                    c.Modulo == "Emprendimientos" &&
                    c.Activa
                )
                .OrderBy(c => c.Nombre)
                .Select(c =>
                    new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value = c.IdCategoria.ToString(),
                        Text = c.Nombre
                    })
                .ToListAsync();
        }

    }
}
