using Buman.Presentacion.Diseñocomp;
using Buman.Presentacion.Impresoras;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Buman.Presentacion.Serializacion;
using Buman.Presentacion.Reportes;
using Buman.Presentacion.Empresaconfig;
using Buman.Datos;
using Buman.Presentacion.Licencia;

namespace Buman.Presentacion.Configuraciones
{
    public partial class Menu_de_configuraciones : Form
    {
        public Menu_de_configuraciones()
        {
            InitializeComponent();
        }

        string tipocaja;

        private void Menu_de_configuraciones_Load(object sender, EventArgs e)
        {
            centrar_panel_contenedor();
            Mostrartipocaja();
        }

        private void Mostrartipocaja()
        {
            var funcion = new Dcaja();
            var dt = new DataTable();
            funcion.mostrarCajaSerialTable(ref dt);
            tipocaja = dt.Rows[0][1].ToString();
            if (tipocaja!="PRINCIPAL")
            {
                btnReportes.Visible = false;
                btncopia.Visible = false;
                btnrestaurar.Visible = false;
            }
        }

        private void centrar_panel_contenedor()
        {
            PanelContenedor.Location = new Point((panel1.Width - PanelContenedor.Width) / 2, (panel1.Height - PanelContenedor.Height) / 2);
        }

        private void Menu_de_configuraciones_FormClosed(object sender, FormClosedEventArgs e)
        {
            Dispose();
            var frm = new PUNTO_DE_VENTA.Visor_de_mesas();
            frm.ShowDialog();
        }

        private void btnmesas_Click(object sender, EventArgs e)
        {
            Presentacion.Mesas_salones.Configurar_mesas_ok frm = new Presentacion.Mesas_salones.Configurar_mesas_ok();
            frm.ShowDialog();
        }

        private void btnproductos_Click(object sender, EventArgs e)
        {
            Presentacion.PRODUCTOS.Productos_rest frm = new Presentacion.PRODUCTOS.Productos_rest();
            frm.ShowDialog();
        }

        private void btnusuarios_Click(object sender, EventArgs e)
        {
            Usuarios.UsuariosOk frm = new Usuarios.UsuariosOk();
            frm.ShowDialog();
        }

        private void btnImpresoras_Click(object sender, EventArgs e)
        {
            var frm = new ImpresorasConf();
            frm.ShowDialog();
        }

        private void btnformatoticket_Click(object sender, EventArgs e)
        {
            var frm = new Diseño();
            frm.ShowDialog();
        }

        private void btnSerie_Click(object sender, EventArgs e)
        {
            var frm = new SerialziacionComp();
            frm.ShowDialog();
        }

        private void btnReportes_Click(object sender, EventArgs e)
        {
            var frm = new Menureportes();
            frm.ShowDialog();
        }

        private void btnempresa_Click(object sender, EventArgs e)
        {
            var frm = new Eempresa();
            frm.ShowDialog();
        }

        private async void btncopia_Click(object sender, EventArgs e)
        {
            string carpeta = CarpetaDeCopias();
            string archivo = null;
            if (await EjecutarEnEspera(() => archivo = new DcopiasBd().GenerarCopia(carpeta), "No se generó la copia de seguridad."))
            {
                MessageBox.Show("Copia de seguridad generada en: " + archivo, "Copia de seguridad", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private string CarpetaDeCopias()
        {
            var dt = new DataTable();
            new Dempresa().mostrarempresa(ref dt);
            return dt.Rows.Count > 0 ? dt.Rows[0]["Carpeta_para_copias_de_seguridad"].ToString() : "";
        }

        private async void btnrestaurar_Click(object sender, EventArgs e)
        {
            dlg.FileName = "";
            dlg.Filter = "Copia de seguridad|*.bak";
            dlg.Title = "Elegir copia de seguridad";
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                return;
            }
            string ruta = dlg.FileName;
            DialogResult pregunta = MessageBox.Show("Se reemplazarán los datos actuales por los de esta copia:" + Environment.NewLine + ruta + Environment.NewLine + Environment.NewLine +
                "Lo registrado después de esa copia dejará de verse. Antes se guardará una copia de los datos actuales. ¿Desea continuar?",
                "Restauración de base de datos", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (pregunta != DialogResult.Yes)
            {
                return;
            }

            string copiaPrevia = null;
            bool cajaActualizada = false;
            if (!await EjecutarEnEspera(() =>
                {
                    copiaPrevia = new DcopiasBd().RestaurarBd(ruta);
                    cajaActualizada = new Dcaja().ReemplazarSerialPc();
                }, "No se restauró la base de datos."))
            {
                return;
            }
            string aviso = cajaActualizada ? "" : Environment.NewLine + Environment.NewLine +
                "No se pudo asociar la caja principal a esta computadora. Si la copia es de otra computadora, es posible que no pueda iniciar sesión.";
            MessageBox.Show("La base de datos se restauró correctamente. El sistema se reiniciará." + Environment.NewLine + Environment.NewLine +
                "Los datos anteriores quedaron en:" + Environment.NewLine + copiaPrevia + aviso,
                "Restauración de base de datos", MessageBoxButtons.OK, cajaActualizada ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            // Al cerrarse, esta ventana abre la de mesas y eso impediría el reinicio
            FormClosed -= Menu_de_configuraciones_FormClosed;
            Application.Restart();
            // Program.Main vuelve a llamar a Application.Run y dejaría este proceso abierto
            Environment.Exit(0);
        }

        // Ejecuta una tarea larga con la ventana bloqueada y muestra el error si falla
        private async Task<bool> EjecutarEnEspera(Action accion, string mensajeError)
        {
            string titulo = Text;
            Text = "Trabajando... Puede tardar varios minutos. No cierre esta ventana";
            Enabled = false;
            UseWaitCursor = true;
            try
            {
                await Task.Run(accion);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(mensajeError + Environment.NewLine + Environment.NewLine + ex.Message, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                Text = titulo;
                UseWaitCursor = false;
                Enabled = true;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            var ctl = new Licencias();
            ctl.Dock = DockStyle.Fill;
            ctl.btnCerrar.Visible = true;
            panel1.Controls.Add(ctl);
            ctl.BringToFront();
        }
    }
}
