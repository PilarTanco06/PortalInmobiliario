using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalInmobiliario.Data;
using PortalInmobiliario.Models;
using PortalInmobiliario.ViewModels;

namespace PortalInmobiliario.Controllers
{
    public class InmueblesTestController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InmueblesTestController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Acción Index: catálogo filtrable con paginación
        public async Task<IActionResult> Index(string? ciudad, string? tipo, decimal? precioMin, decimal? precioMax, int? dormitorios, int pagina = 1)
        {
            int pageSize = 5;

            // Validaciones server-side
            if ((precioMin.HasValue && precioMin < 0) ||
                (precioMax.HasValue && precioMax < 0) ||
                (dormitorios.HasValue && dormitorios < 0))
            {
                ModelState.AddModelError(string.Empty, "Los valores numéricos no pueden ser negativos.");
            }

            if (precioMin.HasValue && precioMax.HasValue && precioMin > precioMax)
            {
                ModelState.AddModelError(string.Empty, "El precio mínimo no puede ser mayor al máximo.");
            }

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

            // Query de inmuebles activos
            var query = _context.Inmuebles.Where(i => i.Activo);

            if (!string.IsNullOrEmpty(ciudad))
                query = query.Where(i => i.Ciudad.Contains(ciudad));

            if (!string.IsNullOrEmpty(tipo))
                query = query.Where(i => i.Tipo == tipo);

            if (precioMin.HasValue)
                query = query.Where(i => i.Precio >= precioMin.Value);

            if (precioMax.HasValue)
                query = query.Where(i => i.Precio <= precioMax.Value);

            if (dormitorios.HasValue)
                query = query.Where(i => i.Dormitorios >= dormitorios.Value);

            // Paginación
            int totalRegistros = await query.CountAsync();
            var resultados = await query
                .Skip((pagina - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var vm = new InmuebleFiltroViewModel
            {
                Ciudad = ciudad,
                Tipo = tipo,
                PrecioMin = precioMin,
                PrecioMax = precioMax,
                Dormitorios = dormitorios,
                PaginaActual = pagina,
                TotalPaginas = (int)Math.Ceiling(totalRegistros / (double)pageSize),
                Resultados = resultados
            };

            return View(vm);
        }

        // Acción Details: detalle del inmueble
        public async Task<IActionResult> Details(int id)
        {
            var inmueble = await _context.Inmuebles.FindAsync(id);
            if (inmueble == null) return NotFound();

            return View(inmueble);
        }
    }
}
