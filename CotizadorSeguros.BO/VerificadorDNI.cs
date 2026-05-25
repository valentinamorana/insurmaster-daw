using System;
using System.Linq;

namespace CotizadorSeguros.BO
{
    // El ultimo caracter del DNI es el DV. El resto es la base.
    public static class VerificadorDNI
    {
        private static readonly int[] Pesos = { 2, 3, 4, 5, 6, 7 };

        public static bool Validar(string dni)
        {
            if (string.IsNullOrWhiteSpace(dni)) return false;

            var soloDigitos = new string(dni.Where(c => char.IsDigit(c) || c == 'X' || c == 'x').ToArray());
            if (soloDigitos.Length < 2) return false;

            var baseSinDV = soloDigitos.Substring(0, soloDigitos.Length - 1);
            var dvIngresado = soloDigitos.Substring(soloDigitos.Length - 1, 1).ToUpperInvariant();

            if (!baseSinDV.All(char.IsDigit)) return false;

            var dvEsperado = Calcular(baseSinDV);
            return string.Equals(dvIngresado, dvEsperado, StringComparison.OrdinalIgnoreCase);
        }

        public static string Calcular(string baseSinDV)
        {
            if (string.IsNullOrWhiteSpace(baseSinDV) || !baseSinDV.All(char.IsDigit))
                throw new ArgumentException("Se requiere una cadena de digitos para calcular el DV", nameof(baseSinDV));

            int suma = 0;
            int idxPeso = 0;
            for (int i = baseSinDV.Length - 1; i >= 0; i--)
            {
                suma += (baseSinDV[i] - '0') * Pesos[idxPeso];
                idxPeso = (idxPeso + 1) % Pesos.Length;
            }

            int resto = suma % 11;
            int dv = 11 - resto;
            if (dv == 11) return "0";
            if (dv == 10) return "X";
            return dv.ToString();
        }
    }
}
