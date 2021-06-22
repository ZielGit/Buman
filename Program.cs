using Buman.Presentacion.AsistenteInstalacion;
using Buman.Presentacion.Login;
using Buman.Presentacion.PRODUCTOS;
using Buman.Presentacion.Caja;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Buman.Presentacion.PUNTO_DE_VENTA;
using Buman.Presentacion.Impresoras;
using Buman.Presentacion.Cocina;
using Buman.Presentacion.Reportes;
using Buman.Presentacion.Conexionremota;

namespace Buman
{
    static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var frm = new LoginForm();
            frm.FormClosed += frm_closed;
            frm.ShowDialog();
            Application.Run();
        }
        private static void frm_closed(object sender, FormClosedEventArgs e)
        {
            Application.ExitThread();
            Application.Exit();
        }
    }
}
