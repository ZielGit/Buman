using Buman.Datos;
using Buman.Logica;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Buman.Presentacion.Copiasbd
{
    public partial class GenerarAut : UserControl
    {
        public GenerarAut()
        {
            InitializeComponent();
        }

        int contador = 10;
        private bool esPrincipal;

        private void BtnCerrar_turno_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void GenerarAut_Load(object sender, EventArgs e)
        {
            mostrarempresa();
            try
            {
                esPrincipal = new DcopiasBd().EsComputadoraPrincipal();
            }
            catch (Exception)
            {
                // Sin conexión: el motivo se muestra al intentar la copia
                esPrincipal = true;
            }
            if (!esPrincipal)
            {
                Label4.Text = "LA COPIA SE GENERA EN LA COMPUTADORA PRINCIPAL." + Environment.NewLine + "CERRANDO EN:";
                txtRuta.Text = "";
            }
            timerContador.Start();
        }

        private async void timerContador_Tick(object sender, EventArgs e)
        {
            contador -= 1;
            lbltiempo.Text = contador.ToString();
            if (contador == 0)
            {
                timerContador.Stop();
                if (esPrincipal)
                {
                    await GenerarCopia();
                }
                Application.Exit();
            }
        }

        private async Task GenerarCopia()
        {
            string carpeta = txtRuta.Text;
            btncerrar.Enabled = false;
            Label4.Text = "GENERANDO COPIA DE SEGURIDAD...";
            try
            {
                string archivo = await Task.Run(() => new DcopiasBd().GenerarCopia(carpeta));
                // Si falla, editarRespaldos muestra el error; la copia ya está hecha
                new Dempresa().editarRespaldos();
                MessageBox.Show("Copia de seguridad generada en: " + archivo, "Copia de seguridad", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("La caja se cerró, pero no se generó la copia de seguridad." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Copia de seguridad", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void mostrarempresa()
        {
            var dt = new DataTable();
            new Dempresa().mostrarempresa(ref dt);
            txtRuta.Text = dt.Rows.Count > 0 ? dt.Rows[0]["Carpeta_para_copias_de_seguridad"].ToString() : "";
        }

        private void Panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
