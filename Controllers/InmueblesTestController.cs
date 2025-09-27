using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using PortalInmobiliario.Data;
using PortalInmobiliario.Models;
using PortalInmobiliario.ViewModels;
using System.Security.Claims;
using System.Text.Json;

namespace PortalInmobiliario.Controllers
{
    public class InmueblesTestController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDistributedCache _cache;

        public InmueblesTestController(ApplicationDbContext context, IDistributedCache cache)
        {
            _context = context;
            _cache = cache;
        }

        // --------------------------
        // Catálogo con filtros + sesión + cache
        // --------------------------
        public async Task<IActionResult> Index(string? ciudad, string? tipo, decimal? precioMin, decimal? precioMax, int? dormitorios, int pagina = 1)
        {
            // Validaciones server-side
            if (precioMin < 0 || precioMax < 0 || dormitorios < 0)
                ModelState.AddModelError(string.Empty, "Los valores numéricos no pueden ser negativos.");

            if (precioMin.HasValue && precioMax.HasValue && precioMin > precioMax)
                ModelState.AddModelError(string.Empty, "El precio mínimo no puede ser mayor al máximo.");

            if (!ModelState.IsValid)
            {
                var vmError = new InmuebleFiltroViewModel
                {
                    Ciudad = ciudad,
                    Tipo = tipo,
                    PrecioMin = precioMin,
                    PrecioMax = precioMax,
                    Dormitorios = dormitorios,
                    Resultados = new List<Inmueble>()
                };
                return View(vmError);
            }

            // Guardar filtros en sesión
            HttpContext.Session.SetString("UltimaCiudad", ciudad ?? "");
            HttpContext.Session.SetString("UltimoTipo", tipo ?? "");
            HttpContext.Session.SetString("UltimoPrecioMin", precioMin?.ToString() ?? "");
            HttpContext.Session.SetString("UltimoPrecioMax", precioMax?.ToString() ?? "");
            HttpContext.Session.SetString("UltimosDormitorios", dormitorios?.ToString() ?? "");

            // Cache key
            string cacheKey = $"Inmuebles_{ciudad}_{tipo}_{precioMin}_{precioMax}_{dormitorios}";
            string cachedData = await _cache.GetStringAsync(cacheKey);
            List<Inmueble> resultados;

            if (!string.IsNullOrEmpty(cachedData))
            {
                resultados = JsonSerializer.Deserialize<List<Inmueble>>(cachedData)!;
            }
            else
            {
                var query = _context.Inmuebles.Where(i => i.Activo);

                if (!string.IsNullOrEmpty(ciudad))
                    query = query.Where(i => i.Ciudad.Contains(ciudad));

                if (!string.IsNullOrEmpty(tipo))
                    query = query.Where(i => i.Tipo.Contains(tipo));

                if (precioMin.HasValue)
                    query = query.Where(i => i.Precio >= precioMin);

                if (precioMax.HasValue)
                    query = query.Where(i => i.Precio <= precioMax);

                if (dormitorios.HasValue)
                    query = query.Where(i => i.Dormitorios >= dormitorios);

                // Paginación simple
                int pageSize = 5;
                var total = query.Count();
                var totalPaginas = (int)Math.Ceiling(total / (double)pageSize);

                resultados = query
                    .OrderBy(i => i.Id)
                    .Skip((pagina - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var opciones = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                };
                var json = JsonSerializer.Serialize(resultados);
                await _cache.SetStringAsync(cacheKey, json, opciones);
            }

            // Paginación
            int pageSizeFinal = 5;
            var totalResultados = resultados.Count();
            var totalPaginasFinal = (int)Math.Ceiling(totalResultados / (double)pageSizeFinal);

            var vm = new InmuebleFiltroViewModel
            {
                Ciudad = ciudad,
                Tipo = tipo,
                PrecioMin = precioMin,
                PrecioMax = precioMax,
                Dormitorios = dormitorios,
                Resultados = resultados,
                PaginaActual = pagina,
                TotalPaginas = totalPaginasFinal
            };

            return View(vm);
        }

        // --------------------------
        // Detalle + guardar último inmueble en sesión
        // --------------------------
        public IActionResult Details(int id)
        {
            var inmueble = _context.Inmuebles.Find(id);
            if (inmueble == null) return NotFound();

            HttpContext.Session.SetInt32("UltimoInmuebleId", id);
            HttpContext.Session.SetString("UltimoInmuebleTitulo", inmueble.Titulo);

            return View(inmueble);
        }

        // --------------------------
        // Agendar visita
        // --------------------------
        [Authorize]
        public IActionResult AgendarVisita(int id)
        {
            var inmueble = _context.Inmuebles.Find(id);
            if (inmueble == null || !inmueble.Activo) return NotFound();

            var vm = new VisitaViewModel { InmuebleId = id };
            return View(vm);
        }

        [HttpPost]
        [Authorize]
        public IActionResult AgendarVisita(VisitaViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            if (vm.FechaInicio >= vm.FechaFin)
                ModelState.AddModelError(string.Empty, "La fecha de inicio debe ser menor que la fecha de fin.");

            if (vm.FechaInicio.Hour < 8 || vm.FechaFin.Hour > 19)
                ModelState.AddModelError(string.Empty, "Las visitas solo pueden agendarse entre 08:00 y 19:00.");

            var solapadas = _context.Visitas
                .Where(v => v.InmuebleId == vm.InmuebleId && v.Estado != "Cancelada")
                .Any(v => vm.FechaInicio < v.FechaFin && vm.FechaFin > v.FechaInicio);

            if (solapadas)
                ModelState.AddModelError(string.Empty, "Ya existe una visita en ese horario.");

            if (!ModelState.IsValid) return View(vm);

            var visita = new Visita
            {
                InmuebleId = vm.InmuebleId,
                UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                FechaInicio = vm.FechaInicio,
                FechaFin = vm.FechaFin,
                Estado = "Solicitada",
                Notas = vm.Notas
            };

            _context.Visitas.Add(visita);
            _context.SaveChanges();

            TempData["Exito"] = "Visita agendada correctamente.";
            return RedirectToAction("Details", new { id = vm.InmuebleId });
        }

        // --------------------------
        // Reservar inmueble
        // --------------------------
        [HttpPost]
        [Authorize]
        public IActionResult Reservar(int inmuebleId)
        {
            var existe = _context.Reservas
                .Any(r => r.InmuebleId == inmuebleId && r.FechaExpiracion > DateTime.Now);

            if (existe)
            {
                TempData["Error"] = "Este inmueble ya tiene una reserva activa.";
                return RedirectToAction("Details", new { id = inmuebleId });
            }

            var reserva = new Reserva
            {
                InmuebleId = inmuebleId,
                UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                FechaCreacion = DateTime.Now,
                FechaExpiracion = DateTime.Now.AddHours(48)
            };

            _context.Reservas.Add(reserva);
            _context.SaveChanges();

            TempData["Exito"] = "Reserva realizada por 48 horas.";
            return RedirectToAction("Details", new { id = inmuebleId });
        }
    }
}
