using PortalInmobiliario.Models;


namespace PortalInmobiliario.ViewModels
{
    public class InmuebleFiltroViewModel
    {
        public string? Ciudad { get; set; }
        public string? Tipo { get; set; }
        public decimal? PrecioMin { get; set; }
        public decimal? PrecioMax { get; set; }
        public int? Dormitorios { get; set; }

        // Para mostrar resultados
        public List<Inmueble> Resultados { get; set; } = new List<Inmueble>();

        // Paginación
        public int PaginaActual { get; set; } = 1;
        public int TotalPaginas { get; set; }
    }
}
