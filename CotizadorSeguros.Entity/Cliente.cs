using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public class Cliente : IAuditable
    {
        public int Id { get; set; }
        public string Dni { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public DateTime FechaNacimiento { get; set; }
        public string Email { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
        public string CodigoPostal { get; set; }

        public bool AntecedentesNegativos { get; set; }
        // Calculada (BO_Siniestro.Completar): aprobados o pagados de los ultimos anios. No se
        // guarda en Cliente ni entra en su DVH; la DAL la deja en 0.
        public int CantidadSiniestros { get; set; }
        public bool Validado { get; set; } = true;
        public bool RequiereAprobacionEspecial { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // DVH (Digito Verificador Horizontal) calculado sobre los campos
        // criticos de esta fila. Lo asigna BO_Cliente antes de persistir.
        public string DVH { get; set; }

        public List<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
        public List<Cotizacion> Cotizaciones { get; set; } = new List<Cotizacion>();

        public int Edad
        {
            get
            {
                var hoy = DateTime.Today;
                var edad = hoy.Year - FechaNacimiento.Year;
                if (FechaNacimiento.Date > hoy.AddYears(-edad)) edad--;
                return edad;
            }
        }

        public string NombreCompleto => $"{Apellido}, {Nombre}";
    }
}
