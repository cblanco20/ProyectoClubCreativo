using Microsoft.EntityFrameworkCore;
using ProyectoClubCreativo.Data;

namespace ProyectoClubCreativo.Services
{
    public class EstadosAutomaticosService : BackgroundService
    {
        private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EstadosAutomaticosService> _logger;

        public EstadosAutomaticosService(
            IServiceScopeFactory scopeFactory,
            ILogger<EstadosAutomaticosService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using IServiceScope scope = _scopeFactory.CreateScope();

                    ClubCreativoDbContext contexto =
                        scope.ServiceProvider.GetRequiredService<ClubCreativoDbContext>();

                    await FinalizarVencidosAsync(contexto, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo actualizar el estado de eventos y talleres.");
                }

                try
                {
                    await Task.Delay(Intervalo, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private static async Task FinalizarVencidosAsync(
            ClubCreativoDbContext contexto,
            CancellationToken token)
        {
            DateTime ahora = DateTime.Now;

            await contexto.Eventos
                .Where(e =>
                    (e.Estado == "Programado" || e.Estado == "Activo") &&
                    (e.FechaFin ?? e.FechaInicio) < ahora)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(e => e.Estado, "Finalizado"),
                    token);

            await contexto.Talleres
                .Where(t =>
                    t.Estado == "Programado" &&
                    t.FechaInicio != null &&
                    (t.FechaFin ?? t.FechaInicio) < ahora)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(t => t.Estado, "Finalizado"),
                    token);
        }
    }
}
