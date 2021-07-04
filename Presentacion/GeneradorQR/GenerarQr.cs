using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Buman.Logica;
using Buman.Datos;
using Buman.Presentacion.Reportes;
namespace Buman.Presentacion.GeneradorQR
{
    public partial class GenerarQr : Form
    {
        public GenerarQr()
        {
            InitializeComponent();
        }
        string Ip;
        private void GenerarQr_Load(object sender, EventArgs e)
        {
            ObtenerIp();
        }
        private void MostrarCodigosQR()
        {
            var dt = new DataTable();
            var funcion = new Dmesas();
            funcion.RptcodigosQR(ref dt,txtIp.Text);
            reportViewer1.Visible = true;
            Reporte.CodigosQr(reportViewer1, dt);
        }
        private void ObtenerIp()
        {
            Bases.ObtenerIp(ref Ip);
            txtIp.Text = Ip;
        }

        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            MostrarCodigosQR();
        }
    }
}
