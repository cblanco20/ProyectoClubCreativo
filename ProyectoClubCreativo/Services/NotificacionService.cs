using Microsoft.EntityFrameworkCore;
using ProyectoClubCreativo.Data;
using ProyectoClubCreativo.Models.Entities;

namespace ProyectoClubCreativo.Services
{
    // HU-49: Aplica las preferencias de notificación del usuario.
    public class NotificacionService
    {
        private readonly ClubCreativoDbContext _context;
        private readonly CorreoService _correoService;
        private readonly ILogger<NotificacionService> _logger;

        public NotificacionService(
            ClubCreativoDbContext context,
            CorreoService correoService,
            ILogger<NotificacionService> logger)
        {
            _context = context;
            _correoService = correoService;
            _logger = logger;
        }

        // Agrega la notificación al contexto según las preferencias.
        // El llamador sigue haciendo SaveChangesAsync.
        public async Task AgregarAsync(
            Notificacione notificacion,
            bool esRecordatorio = false)
        {
            PreferenciasNotificacion? preferencias = await _context.PreferenciasNotificacions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdUsuario == notificacion.IdUsuario);

            if (preferencias is null)
            {
                _context.Notificaciones.Add(notificacion);
                return;
            }

            if (!CategoriaActiva(preferencias, notificacion, esRecordatorio))
            {
                return;
            }

            if (preferencias.CanalPlataforma)
            {
                _context.Notificaciones.Add(notificacion);
            }

            if (preferencias.CanalCorreo &&
                preferencias.FrecuenciaCorreo == "Inmediata")
            {
                await EnviarCorreoAsync(notificacion);
            }
        }

        // Notificación de resultado de un proceso. Guarda la notificación interna
        // (si guardarEnPlataforma es true) y envía el correo. Nunca lanza excepciones.
        // Nota: llama a SaveChangesAsync, úsalo después de confirmar la operación principal.
        public async Task NotificarAsync(
            int idUsuario,
            string titulo,
            string mensaje,
            string tipo,
            string? tipoReferencia = null,
            int? idReferencia = null,
            string? asuntoCorreo = null,
            string? cuerpoCorreoHtml = null,
            string? textoBoton = null,
            string? urlBoton = null,
            string? urlBase = null,
            bool guardarEnPlataforma = true)
        {
            titulo = Cortar(titulo, 150);
            mensaje = Cortar(mensaje, 1000);
            tipo = Cortar(tipo, 50);

            if (guardarEnPlataforma)
            {
                try
                {
                    DateTime ahora = DateTime.Now;
                    DateTime desde = ahora.AddMinutes(-2);

                    bool duplicada = await _context.Notificaciones
                        .AsNoTracking()
                        .AnyAsync(n =>
                            n.IdUsuario == idUsuario &&
                            n.Titulo == titulo &&
                            n.Mensaje == mensaje &&
                            n.TipoReferencia == tipoReferencia &&
                            n.IdReferencia == idReferencia &&
                            n.FechaEnvio >= desde);

                    if (duplicada)
                    {
                        return;
                    }

                    _context.Notificaciones.Add(new Notificacione
                    {
                        IdUsuario = idUsuario,
                        Titulo = titulo,
                        Mensaje = mensaje,
                        Tipo = tipo,
                        TipoReferencia = tipoReferencia,
                        IdReferencia = idReferencia,
                        FechaEnvio = ahora,
                        Leida = false,
                        FechaLectura = null
                    });

                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "No fue posible guardar la notificación del usuario {IdUsuario}.",
                        idUsuario);
                }
            }

            try
            {
                var usuario = await _context.Usuarios
                    .AsNoTracking()
                    .Where(u => u.IdUsuario == idUsuario)
                    .Select(u => new { u.Correo, u.Nombre })
                    .FirstOrDefaultAsync();

                if (usuario is null || string.IsNullOrWhiteSpace(usuario.Correo))
                {
                    return;
                }

                string cuerpo = cuerpoCorreoHtml ??
                    $"<p>Hola <strong>{PlantillaCorreo.E(usuario.Nombre)}</strong>,</p>" +
                    $"<p>{PlantillaCorreo.E(mensaje)}</p>";

                string contenido = PlantillaCorreo.Construir(
                    titulo: titulo,
                    cuerpoHtml: cuerpo,
                    textoBoton: textoBoton,
                    urlBoton: urlBoton,
                    urlBase: urlBase);

                await _correoService.EnviarCorreoAsync(
                    usuario.Correo,
                    asuntoCorreo ?? titulo,
                    contenido);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "No fue posible enviar el correo al usuario {IdUsuario}: {Titulo}.",
                    idUsuario,
                    titulo);
            }
        }
        // Aviso de evento nuevo y visible. Notificación interna para los usuarios
        // que lo permitan y correo solo a quienes tienen frecuencia inmediata.
        public async Task NotificarNuevoEventoAsync(Evento evento, string urlBase)
        {
            try
            {
                bool visible = evento.Estado == "Programado" || evento.Estado == "Activo";

                if (!visible || evento.FechaInicio <= DateTime.Now)
                {
                    return;
                }

                const string titulo = "Nuevo evento disponible";

                var destinatarios = await _context.Usuarios
                    .AsNoTracking()
                    .Where(u =>
                        u.Estado == "Activo" &&
                        u.UsuarioRoles.Any(ur =>
                            ur.IdRolNavigation.Activo &&
                            (ur.IdRolNavigation.Nombre == "Usuario" ||
                             ur.IdRolNavigation.Nombre == "Emprendedor")))
                    .Select(u => new { u.IdUsuario, u.Correo, u.Nombre })
                    .ToListAsync();

                if (destinatarios.Count == 0)
                {
                    return;
                }

                Dictionary<int, PreferenciasNotificacion> preferencias =
                    await _context.PreferenciasNotificacions
                        .AsNoTracking()
                        .ToDictionaryAsync(p => p.IdUsuario);

                HashSet<int> yaNotificados = (await _context.Notificaciones
                    .AsNoTracking()
                    .Where(n =>
                        n.Titulo == titulo &&
                        n.TipoReferencia == "Evento" &&
                        n.IdReferencia == evento.IdEvento)
                    .Select(n => n.IdUsuario)
                    .ToListAsync())
                    .ToHashSet();

                string mensaje = Cortar(
                    $"«{evento.Nombre}» se realizará el {evento.FechaInicio:dd/MM/yyyy} " +
                    $"a las {evento.FechaInicio:hh:mm tt}. Ubicación: {evento.Ubicacion}.",
                    1000);

                DateTime ahora = DateTime.Now;
                var paraCorreo = new List<(string Correo, string Nombre)>();

                foreach (var usuario in destinatarios)
                {
                    if (yaNotificados.Contains(usuario.IdUsuario))
                    {
                        continue;
                    }

                    bool guardarInterna = true;
                    bool enviarCorreo = false;

                    if (preferencias.TryGetValue(usuario.IdUsuario, out PreferenciasNotificacion? p))
                    {
                        if (!p.Eventos)
                        {
                            continue;
                        }

                        guardarInterna = p.CanalPlataforma;
                        enviarCorreo = p.CanalCorreo && p.FrecuenciaCorreo == "Inmediata";
                    }

                    if (guardarInterna)
                    {
                        _context.Notificaciones.Add(new Notificacione
                        {
                            IdUsuario = usuario.IdUsuario,
                            Titulo = titulo,
                            Mensaje = mensaje,
                            Tipo = "Evento",
                            TipoReferencia = "Evento",
                            IdReferencia = evento.IdEvento,
                            FechaEnvio = ahora,
                            Leida = false,
                            FechaLectura = null
                        });
                    }

                    if (enviarCorreo && !string.IsNullOrWhiteSpace(usuario.Correo))
                    {
                        paraCorreo.Add((usuario.Correo, usuario.Nombre));
                    }
                }

                await _context.SaveChangesAsync();

                const int maximoCorreos = 30;
                const int maximoFallosSeguidos = 3;
                int fallosSeguidos = 0;

                if (paraCorreo.Count > maximoCorreos)
                {
                    _logger.LogWarning(
                        "Evento {IdEvento}: {Total} destinatarios con correo; se enviarán solo {Max}.",
                        evento.IdEvento, paraCorreo.Count, maximoCorreos);
                }

                foreach (var (correo, nombre) in paraCorreo.Take(maximoCorreos))
                {
                    try
                    {
                        string contenido = PlantillaCorreo.Construir(
                            titulo: titulo,
                            cuerpoHtml:
                                $"<p>Hola <strong>{PlantillaCorreo.E(nombre)}</strong>,</p>" +
                                $"<p>{PlantillaCorreo.E(mensaje)}</p>",
                            textoBoton: "Ver evento",
                            urlBoton: $"{urlBase}/Home/DetalleEvento/{evento.IdEvento}",
                            urlBase: urlBase);

                        await _correoService.EnviarCorreoAsync(
                            correo,
                            $"Nuevo evento: {evento.Nombre} - Club Creativo",
                            contenido);

                        fallosSeguidos = 0;
                    }
                    catch (Exception ex)
                    {
                        fallosSeguidos++;

                        _logger.LogError(
                            ex,
                            "No fue posible enviar el correo del evento {IdEvento}.",
                            evento.IdEvento);

                        if (fallosSeguidos >= maximoFallosSeguidos)
                        {
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "No fue posible notificar el nuevo evento {IdEvento}.",
                    evento.IdEvento);
            }
        }

        public static readonly string[] FiltrosValidos =
               { "todas", "no-leidas", "leidas", "compras", "eventos", "promociones", "emprendimientos" };

        public static string NormalizarFiltro(string? filtro)
        {
            string f = (filtro ?? "todas").Trim().ToLowerInvariant();
            return FiltrosValidos.Contains(f) ? f : "todas";
        }

        // Solo devuelve notificaciones del usuario indicado.
        public IQueryable<Notificacione> Consultar(int idUsuario, string? filtro)
        {
            IQueryable<Notificacione> consulta = _context.Notificaciones
                .AsNoTracking()
                .Where(n => n.IdUsuario == idUsuario);

            return NormalizarFiltro(filtro) switch
            {
                "todas" => consulta,
                "no-leidas" => consulta.Where(n => !n.Leida),
                "leidas" => consulta.Where(n => n.Leida),
                "compras" => consulta.Where(n => n.Tipo == "Compra"),
                "eventos" => consulta.Where(n => n.Tipo == "Evento"),
                "promociones" => consulta.Where(n => n.Tipo == "Promoción"),
                "emprendimientos" => consulta.Where(n => n.Tipo == "Emprendimiento"),
            };
        }

        public Task<int> ContarNoLeidasAsync(int idUsuario) =>
            _context.Notificaciones
                .CountAsync(n => n.IdUsuario == idUsuario && !n.Leida);

        public async Task<bool> CambiarLecturaAsync(
            int idUsuario, long idNotificacion, bool leida)
        {
            DateTime? fecha = leida ? DateTime.Now : null;

            int filas = await _context.Notificaciones
                .Where(n =>
                    n.IdNotificacion == idNotificacion &&
                    n.IdUsuario == idUsuario)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.Leida, leida)
                    .SetProperty(n => n.FechaLectura, fecha));

            return filas > 0;
        }

        public async Task<int> MarcarTodasLeidasAsync(int idUsuario)
        {
            DateTime? ahora = DateTime.Now;

            return await _context.Notificaciones
                .Where(n => n.IdUsuario == idUsuario && !n.Leida)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.Leida, true)
                    .SetProperty(n => n.FechaLectura, ahora));
        }

        public async Task<bool> EliminarAsync(int idUsuario, long idNotificacion)
        {
            int filas = await _context.Notificaciones
                .Where(n =>
                    n.IdNotificacion == idNotificacion &&
                    n.IdUsuario == idUsuario)
                .ExecuteDeleteAsync();

            return filas > 0;
        }

        private static string Cortar(string texto, int maximo) =>
           texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

        private static bool CategoriaActiva(
    PreferenciasNotificacion preferencias,
    Notificacione notificacion,
    bool esRecordatorio)
        {
            if (esRecordatorio)
            {
                return preferencias.Recordatorios;
            }

            // Novedades de productos favoritos: dependen de las
            // preferencias de compras y de promociones.
            if (notificacion.TipoReferencia == "Producto")
            {
                return preferencias.Compras && preferencias.Promociones;
            }

            return notificacion.Tipo switch
            {
                "Compra" => preferencias.Compras,
                "Evento" => preferencias.Eventos,
                "Taller" => preferencias.Talleres,
                "Promoción" => preferencias.Promociones,
                _ => true
            };
        }

        private async Task EnviarCorreoAsync(Notificacione notificacion)
        {
            try
            {
                var usuario = await _context.Usuarios
                    .AsNoTracking()
                    .Where(u => u.IdUsuario == notificacion.IdUsuario)
                    .Select(u => new { u.Correo, u.Nombre })
                    .FirstOrDefaultAsync();

                if (usuario is null)
                {
                    return;
                }

                string contenido = PlantillaCorreo.Construir(
                    titulo: notificacion.Titulo,
                    cuerpoHtml:
                        $"<p>Hola <strong>{PlantillaCorreo.E(usuario.Nombre)}</strong>,</p>" +
                        $"<p>{PlantillaCorreo.E(notificacion.Mensaje)}</p>");

                await _correoService.EnviarCorreoAsync(
                    usuario.Correo,
                    notificacion.Titulo,
                    contenido);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "No fue posible enviar el correo de la notificación.");
            }
        }
    }
}
