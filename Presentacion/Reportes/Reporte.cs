using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Buman.Datos;
using Microsoft.Reporting.WinForms;
using QRCoder;

namespace Buman.Presentacion.Reportes
{
    // Carga los datos en los reportes .rdlc de esta carpeta.
    // Los tickets devuelven un LocalReport para imprimirlo con Dimpresoras; los reportes A4 se muestran en un ReportViewer.
    public static class Reporte
    {
        private const string Carpeta = "Buman.Presentacion.Reportes.";
        private const int TarjetasPorFila = 4;

        public static LocalReport Pedido(DataTable datos, bool notaGeneral)
        {
            return Ticket(notaGeneral ? "Rpedidos" : "RpedidonotaInd", datos);
        }

        public static LocalReport Precuenta(DataTable datos)
        {
            return Ticket("Rprecuenta", datos);
        }

        public static LocalReport ComprobanteVenta(DataTable datos)
        {
            DataTable copia = datos.Copy();
            copia.Columns.Add("Qr", typeof(byte[]));
            if (copia.Rows.Count > 0)
            {
                DataRow fila = copia.Rows[0];
                fila["Qr"] = CodigoQr("" + fila["Usuario"] + fila["Numero_de_doc"] + fila["Empresa"] + fila["Identificador_fiscal"]);
            }
            return Ticket("RcomprobVenta", copia);
        }

        public static LocalReport CierreCaja(DataTable datos)
        {
            return Ticket("Rcierrecaja", datos);
        }

        public static LocalReport PruebaImpresora(string impresora)
        {
            LocalReport reporte = Ticket("Pruebaimpresora", null);
            reporte.SetParameters(new ReportParameter("Impresora", impresora));
            return reporte;
        }

        public static void ResumenVentas(ReportViewer visor, DataTable datos, string periodo, string empleado)
        {
            Mostrar(visor, "Rresumenventas", "Resumen de ventas", datos, false,
                new ReportParameter("Periodo", periodo), new ReportParameter("Empleado", empleado));
        }

        public static void ProductosMasVendidos(ReportViewer visor, DataTable datos)
        {
            Mostrar(visor, "Rproductosmasv", "Productos mas vendidos", datos, false);
        }

        public static void CodigosQr(ReportViewer visor, DataTable mesas)
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Fila", typeof(int));
            datos.Columns.Add("Columna", typeof(int));
            datos.Columns.Add("Mesa", typeof(string));
            datos.Columns.Add("Qr", typeof(byte[]));
            foreach (DataRow mesa in mesas.Rows)
            {
                int numero = datos.Rows.Count;
                datos.Rows.Add(numero / TarjetasPorFila, numero % TarjetasPorFila, mesa["Mesa"], CodigoQr(mesa["IdmesaIp"].ToString()));
            }
            Mostrar(visor, "Rcodigosqr", "Codigos QR", datos, true);
        }

        private static void Mostrar(ReportViewer visor, string nombre, string titulo, DataTable datos, bool centrarLogo, params ReportParameter[] parametros)
        {
            visor.Reset();
            Configurar(visor.LocalReport, nombre, datos, centrarLogo);
            visor.LocalReport.DisplayName = titulo;
            if (parametros.Length > 0)
            {
                visor.LocalReport.SetParameters(parametros);
            }
            visor.SetDisplayMode(DisplayMode.PrintLayout);
            visor.ZoomMode = ZoomMode.PageWidth;
            visor.RefreshReport();
        }

        private static LocalReport Ticket(string nombre, DataTable datos)
        {
            LocalReport reporte = new LocalReport();
            Configurar(reporte, nombre, datos, true);
            return reporte;
        }

        private static void Configurar(LocalReport reporte, string nombre, DataTable datos, bool centrarLogo)
        {
            reporte.ReportEmbeddedResource = Carpeta + nombre + ".rdlc";
            reporte.DataSources.Clear();
            if (datos != null)
            {
                reporte.DataSources.Add(new ReportDataSource("Datos", datos));
            }
            reporte.DataSources.Add(new ReportDataSource("Empresa", DatosEmpresa(centrarLogo)));
        }

        private static DataTable DatosEmpresa(bool centrarLogo)
        {
            DataTable origen = new DataTable();
            new Dempresa().mostrarempresa(ref origen);
            DataRow fila = origen.Rows.Count > 0 ? origen.Rows[0] : null;

            DataTable empresa = new DataTable();
            empresa.Columns.Add("Nombre", typeof(string));
            empresa.Columns.Add("Moneda", typeof(string));
            empresa.Columns.Add("Logo", typeof(byte[]));
            empresa.Rows.Add(
                fila == null ? "" : fila["Nombre_Empresa"].ToString(),
                fila == null ? "" : fila["Moneda"].ToString(),
                PrepararLogo(fila == null ? null : fila["Logo"] as byte[], centrarLogo));
            return empresa;
        }

        // Usa el logo configurado en la empresa o, si no hay uno válido, el de Buman.
        private static byte[] PrepararLogo(byte[] logoEmpresa, bool centrar)
        {
            if (logoEmpresa != null && logoEmpresa.Length > 0)
            {
                try
                {
                    using (MemoryStream ms = new MemoryStream(logoEmpresa))
                    using (Image logo = Image.FromStream(ms))
                    {
                        return AjustarLogo(logo, centrar);
                    }
                }
                catch (ArgumentException)
                {
                    // El contenido guardado no es una imagen
                }
            }
            using (Image logo = Properties.Resources.Buman)
            {
                return AjustarLogo(logo, centrar);
            }
        }

        // Reduce el logo y le pone fondo blanco, porque algunas impresoras imprimen negro lo transparente.
        // RDLC no centra las imágenes: en los tickets y tarjetas se centra aquí, en la proporción 5 x 1.5 de su recuadro.
        private static byte[] AjustarLogo(Image logo, bool centrar)
        {
            const int anchoMaximo = 600, altoMaximo = 180;
            double escala = Math.Min(1.0, Math.Min((double)anchoMaximo / logo.Width, (double)altoMaximo / logo.Height));
            int ancho = Math.Max(1, (int)(logo.Width * escala));
            int alto = Math.Max(1, (int)(logo.Height * escala));
            int lienzoAlto = alto;
            int lienzoAncho = centrar ? Math.Max(ancho, alto * anchoMaximo / altoMaximo) : ancho;
            using (Bitmap lienzo = new Bitmap(lienzoAncho, lienzoAlto))
            using (Graphics g = Graphics.FromImage(lienzo))
            using (MemoryStream ms = new MemoryStream())
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, (lienzoAncho - ancho) / 2, 0, ancho, alto);
                lienzo.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static byte[] CodigoQr(string texto)
        {
            using (QRCodeGenerator generador = new QRCodeGenerator())
            using (QRCodeData datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M))
            using (PngByteQRCode qr = new PngByteQRCode(datos))
            {
                return qr.GetGraphic(10);
            }
        }
    }
}
