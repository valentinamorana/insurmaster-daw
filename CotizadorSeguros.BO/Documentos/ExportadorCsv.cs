using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CotizadorSeguros.BO.Documentos
{
    // CSV para abrir con Excel (RF-08). Sin bibliotecas: un CSV alcanza para que el
    // usuario lo abra y lo trabaje en Excel, y no suma dependencias al proyecto.
    //  - Separador punto y coma: Excel en espanol usa la coma como separador decimal
    //    y con ";" abre las columnas bien con doble clic.
    //  - UTF-8 con BOM: sin el BOM, Excel lo lee como ANSI y rompe los acentos.
    //  - Celdas que empiezan con = + - @ (formulas) se anteponen con ' para que
    //    Excel no las ejecute (inyeccion de formulas), salvo los numeros negativos.
    public static class ExportadorCsv
    {
        public const char Separador = ';';

        public static byte[] Generar(IEnumerable<IList<string>> filas)
        {
            var sb = new StringBuilder();
            foreach (var fila in filas ?? Enumerable.Empty<IList<string>>())
                sb.Append(string.Join(Separador.ToString(), fila.Select(Celda))).Append("\r\n");
            var utf8 = new UTF8Encoding(true);
            return utf8.GetPreamble().Concat(utf8.GetBytes(sb.ToString())).ToArray();
        }

        internal static string Celda(string valor)
        {
            var v = valor ?? "";
            if (v.Length > 0 && EsFormula(v)) v = "'" + v;
            if (v.IndexOfAny(new[] { Separador, '"', '\r', '\n' }) >= 0)
                v = "\"" + v.Replace("\"", "\"\"") + "\"";
            return v;
        }

        private static bool EsFormula(string v)
        {
            var c = v[0];
            if (c == '=' || c == '+' || c == '@' || c == '\t' || c == '\r') return true;
            // "-12,50" es un numero; "-cmd" o "-1+1" no.
            if (c == '-') return !(v.Length > 1 && v.Skip(1).All(x => char.IsDigit(x) || x == ',' || x == '.'));
            return false;
        }
    }
}
