using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Reporting.WinForms;

namespace Buman.Logica
{
    // Imprime un ticket RDLC de 8 cm en papel continuo: el largo del papel se ajusta al contenido.
    public sealed class ImpresionTicket : IDisposable
    {
        private const double AnchoCm = 8;
        private const double AltoPaginaCm = 100; // Página de trabajo; lo que sobra se recorta
        private const double MargenCm = 0.4;
        private const int PuntosPorPulgada = 100; // Unidad de PrintDocument: centésimas de pulgada
        private const int LargoMaximo = 1280;     // Windows no admite papeles de más de 3.27 m

        private readonly List<Metafile> paginas = new List<Metafile>();
        private readonly List<int> altos = new List<int>();
        private readonly int ancho = Centesimas(AnchoCm);
        private readonly int altoPagina = Centesimas(AltoPaginaCm);

        public ImpresionTicket(LocalReport reporte)
        {
            string margen = Cm(MargenCm);
            string dispositivo = "<DeviceInfo><OutputFormat>EMF</OutputFormat>" +
                "<PageWidth>" + Cm(AnchoCm) + "</PageWidth><PageHeight>" + Cm(AltoPaginaCm) + "</PageHeight>" +
                "<MarginTop>" + margen + "</MarginTop><MarginLeft>" + margen + "</MarginLeft>" +
                "<MarginRight>" + margen + "</MarginRight><MarginBottom>" + margen + "</MarginBottom></DeviceInfo>";
            List<MemoryStream> flujos = new List<MemoryStream>();
            Warning[] avisos;
            reporte.Render("Image", dispositivo, (nombre, extension, codificacion, tipo, buscar) =>
            {
                MemoryStream flujo = new MemoryStream();
                flujos.Add(flujo);
                return flujo;
            }, out avisos);
            foreach (MemoryStream flujo in flujos)
            {
                flujo.Position = 0;
                Metafile pagina = new Metafile(flujo);
                paginas.Add(pagina);
                altos.Add(MedirContenido(pagina));
            }
        }

        public int AltoTotal
        {
            get
            {
                int total = 0;
                altos.ForEach(a => total += a);
                return total;
            }
        }

        public void Imprimir(PrinterSettings impresora)
        {
            using (PrintDocument documento = new PrintDocument())
            {
                documento.PrinterSettings = impresora;
                documento.PrintController = new StandardPrintController();
                documento.DocumentName = "Buman";
                documento.DefaultPageSettings.Landscape = false;
                documento.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                documento.DefaultPageSettings.PaperSize = new PaperSize("Ticket", ancho, Math.Min(AltoTotal, LargoMaximo));

                int avance = 0;
                documento.PrintPage += (sender, e) =>
                {
                    Dibujar(e.Graphics, -e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY - avance);
                    // Si la impresora no respeta el largo pedido, el resto sale en otra hoja
                    avance += e.PageBounds.Height;
                    e.HasMorePages = avance < AltoTotal - 5;
                };
                documento.Print();
            }
        }

        public void Dibujar(Graphics g, float x, float y)
        {
            for (int i = 0; i < paginas.Count; i++)
            {
                g.DrawImage(paginas[i], new RectangleF(x, y, ancho, altoPagina));
                y += altos[i];
            }
        }

        // Busca la última línea con contenido y le suma el margen inferior.
        private int MedirContenido(Metafile pagina)
        {
            using (Bitmap imagen = new Bitmap(ancho, altoPagina, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(imagen))
                {
                    g.Clear(Color.White);
                    g.DrawImage(pagina, new Rectangle(0, 0, ancho, altoPagina));
                }
                BitmapData datos = imagen.LockBits(new Rectangle(0, 0, ancho, altoPagina), ImageLockMode.ReadOnly, imagen.PixelFormat);
                try
                {
                    int[] fila = new int[ancho];
                    for (int y = altoPagina - 1; y >= 0; y--)
                    {
                        Marshal.Copy(datos.Scan0 + y * datos.Stride, fila, 0, ancho);
                        if (Array.Exists(fila, p => (p & 0xFFFFFF) != 0xFFFFFF))
                        {
                            return Math.Min(altoPagina, y + 1 + Centesimas(MargenCm));
                        }
                    }
                }
                finally
                {
                    imagen.UnlockBits(datos);
                }
            }
            return Centesimas(2 * MargenCm);
        }

        private static int Centesimas(double cm)
        {
            return (int)Math.Round(cm / 2.54 * PuntosPorPulgada);
        }

        private static string Cm(double valor)
        {
            return valor.ToString(System.Globalization.CultureInfo.InvariantCulture) + "cm";
        }

        public void Dispose()
        {
            paginas.ForEach(p => p.Dispose());
        }
    }
}
