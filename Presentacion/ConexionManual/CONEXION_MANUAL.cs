using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Data.SqlClient;
namespace Buman.Presentacion
{
    public partial class CONEXION_MANUAL : Form
    {
        int idtabla;

        public CONEXION_MANUAL()
        {
            InitializeComponent();
        }

        public void ReadfromXML()
        {
            try
            {
                txtCnString.Text = Convert.ToString(Logica.Desencryptacion.checkServer());
            }
            catch (System.Security.Cryptography.CryptographicException ex)
            {

            }
        }

        private void CONEXION_MANUAL_Load(object sender, EventArgs e)
        {
            ReadfromXML();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            comprobar_conexion();
        }

        private void comprobar_conexion()
        {
            SqlConnection con = new SqlConnection();
            try
            {
                con.ConnectionString = txtCnString.Text;
                SqlCommand com = new SqlCommand("select * from SALON", con);
                con.Open();
                idtabla =Convert.ToInt32(com.ExecuteScalar());
                con.Close();
                Logica.Desencryptacion.GuardarConexion(txtCnString.Text);
                MessageBox.Show("Coneccion realizada correctamente", "Conexion", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Application.Exit();

            }
            catch (Exception ex)
            {
                con.Close();
                MessageBox.Show("Sin conexion", "Conexion fallida", MessageBoxButtons.OK, MessageBoxIcon.Error);
   
            }
        }
    }
}
