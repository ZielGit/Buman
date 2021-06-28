using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace Buman.Presentacion.AsistenteInstalacion
{
    public partial class InstalarServidor : Form
    {
        private enum Resultado
        {
            Listo,
            SinServidor,
            Detenido // Hubo un error (ya mostrado) o el usuario canceló
        }

        private const string Instalador = "SQLEXPR_x86_ENU.exe";
        private const int IntentosConexion = 20;
        private const int EsperaEntreIntentosMs = 10000;

        private readonly Logica.AES aes = new Logica.AES();
        private readonly Stopwatch reloj = new Stopwatch();
        private string nombre_del_equipo_usuario;
        private string ultimoErrorConexion = "";
        private bool ocupado;
        private bool cerrado;

        public InstalarServidor()
        {
            InitializeComponent();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            cerrado = true;
            base.OnFormClosed(e);
        }

        private async void InstalarServidor_Load(object sender, EventArgs e)
        {
            centrarPaneles();
            await EjecutarSinRepetir(BuscarServidores);
        }

        private void centrarPaneles()
        {
            nombre_del_equipo_usuario = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            Panel2.Location = new Point((Width - Panel2.Width) / 2, (Height - Panel2.Height) / 2);
            PanelDios.Size = new Size(1, 1);
            Panel4.Visible = false;
            Panel4.Dock = DockStyle.None;
        }

        // Evita que dos clicks lancen dos procesos a la vez
        private async Task EjecutarSinRepetir(Func<Task> accion)
        {
            if (ocupado)
            {
                return;
            }
            ocupado = true;
            try
            {
                await accion();
            }
            catch (Exception ex)
            {
                MostrarError("No se pudo completar la instalación:" + Environment.NewLine + Environment.NewLine + ex.Message);
                if (!cerrado)
                {
                    MostrarInicio("La instalación falló. De click a Instalar Servidor para volver a intentarlo.");
                }
            }
            finally
            {
                ocupado = false;
            }
        }

        // Busca primero la instancia con nombre (SQLEXPRESS) y después la instancia predeterminada.
        private async Task<Resultado> BuscarServidores()
        {
            btnInstalarServidor.Visible = false;
            lblbuscador_de_servidores.Text = "Buscando servidores instalados...";
            Cursor = Cursors.WaitCursor;

            Resultado resultado = Resultado.SinServidor;
            string errorInstancia = null;
            if (lblnombredeservicio.Text.Trim() != "")
            {
                resultado = await PrepararBase(ServidorConNombre());
                errorInstancia = ultimoErrorConexion;
            }
            if (resultado == Resultado.SinServidor && !cerrado)
            {
                resultado = await PrepararBase(".");
                ultimoErrorConexion = errorInstancia ?? ultimoErrorConexion;
            }
            if (cerrado)
            {
                return Resultado.Detenido;
            }
            if (resultado != Resultado.Listo)
            {
                MostrarInicio(resultado == Resultado.SinServidor
                    ? "No se encontró SQL Server. De click a Instalar Servidor, luego de click a SI cuando se le pida, luego presione ACEPTAR y espere por favor"
                    : "No se completó la preparación de la base de datos. De click a Instalar Servidor para volver a intentarlo.");
            }
            return resultado;
        }

        private string ServidorConNombre()
        {
            return @".\" + lblnombredeservicio.Text.Trim();
        }

        private void MostrarInicio(string mensaje)
        {
            reloj.Stop();
            timer2.Stop();
            Cursor = Cursors.Default;
            Panel4.Visible = false;
            Panel4.Dock = DockStyle.None;
            btnInstalarServidor.Visible = true;
            lblbuscador_de_servidores.Text = mensaje;
        }

        private void MostrarProgreso(string mensaje, bool mostrarTiempo)
        {
            Label1.Text = mensaje + Environment.NewLine + Environment.NewLine +
                "No Cierre esta Ventana, se cerrara Automaticamente cuando este todo Listo";
            Panel6.Visible = mostrarTiempo;
            Panel4.Visible = true;
            Panel4.Dock = DockStyle.Fill;
        }

        private void MostrarError(string mensaje)
        {
            if (!cerrado)
            {
                MessageBox.Show(this, mensaje, "Instalación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Deja la base de datos lista en el servidor indicado. Nunca borra una base existente sin preguntar.
        private async Task<Resultado> PrepararBase(string servidor)
        {
            txtservidor.Text = servidor;
            string baseDatos = TXTbasededatos.Text.Trim();
            string usuario = txtusuario.Text.Trim();
            if (!Regex.IsMatch(baseDatos, "^[A-Za-z0-9_]+$") || !Regex.IsMatch(usuario, "^[A-Za-z0-9_]+$"))
            {
                MostrarError("El nombre de la base de datos y el usuario solo pueden tener letras, números y _.");
                return Resultado.Detenido;
            }
            string cadenaMaster = "Data Source=" + servidor + ";Initial Catalog=master;Integrated Security=True;Connect Timeout=5;Pooling=False";
            string cadenaFinal = "Data Source=" + servidor + ";Initial Catalog=" + baseDatos + ";Integrated Security=True";

            try
            {
                bool existe;
                try
                {
                    existe = await Task.Run(() => ExisteBase(cadenaMaster, baseDatos));
                }
                catch (SqlException ex) when (ex.Class >= 20 || ex.Number == -2)
                {
                    // No se pudo llegar al servidor (no instalado, detenido o sin respuesta)
                    ultimoErrorConexion = ex.Message;
                    return Resultado.SinServidor;
                }
                if (cerrado)
                {
                    return Resultado.Detenido;
                }

                if (existe)
                {
                    DialogResult respuesta = MessageBox.Show(this,
                        "Ya existe la base de datos " + baseDatos + " en el servidor " + servidor + "." + Environment.NewLine + Environment.NewLine +
                        "¿Desea BORRARLA y crearla de nuevo? Se perderán todos sus datos." + Environment.NewLine + Environment.NewLine +
                        "Sí: borrar y crear una base vacía." + Environment.NewLine +
                        "No: conservar los datos y usar la base existente." + Environment.NewLine +
                        "Cancelar: no hacer nada.",
                        "Base de datos existente", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

                    if (respuesta == DialogResult.No)
                    {
                        if (!await Task.Run(() => BaseCompleta(cadenaMaster, baseDatos)))
                        {
                            MostrarError("La base de datos " + baseDatos + " existe, pero le faltan tablas o procedimientos del sistema. No se modificó nada.");
                            return Resultado.Detenido;
                        }
                        Finalizar(cadenaFinal);
                        return Resultado.Listo;
                    }
                    if (respuesta != DialogResult.Yes)
                    {
                        return Resultado.Detenido;
                    }
                }

                MostrarProgreso("Servidor encontrado. Creando la base de datos...", false);
                // Los textos se reemplazan aquí, y no al abrir, para respetar lo que se cambie en modo programador
                string eliminar = txtEliminarBase.Text.Replace("BASEADA", "[" + baseDatos + "]");
                string crearUsuario = txtCrearUsuarioDb.Text
                    .Replace("ada369", usuario)
                    .Replace("BASEADA", "[" + baseDatos + "]")
                    .Replace("softwarereal", lblcontraseña.Text.Replace("'", "''"));
                string crearTablas = txtCrear_procedimientos.Text.Replace("BASEBRIRESTCSHARP", baseDatos);
                // El usuario va primero porque el script de tablas ya lo utiliza
                string script = crearUsuario + Environment.NewLine + "GO" + Environment.NewLine + crearTablas;
                List<string> errores = await Task.Run(() =>
                {
                    if (existe)
                    {
                        Ejecutar(cadenaMaster, eliminar);
                    }
                    Ejecutar(cadenaMaster, "CREATE DATABASE [" + baseDatos + "]");
                    return EjecutarScript(cadenaMaster, script);
                });
                bool completa = await Task.Run(() => BaseCompleta(cadenaMaster, baseDatos));

                if (errores.Count > 0)
                {
                    MostrarError((completa
                            ? "La base de datos se creó, pero hubo errores en el script:"
                            : "No se pudo crear la base de datos completa:") +
                        Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, errores.Take(8)));
                }
                else if (!completa)
                {
                    MostrarError("El script terminó, pero faltan tablas o procedimientos en la base de datos.");
                }
                if (!completa)
                {
                    return Resultado.Detenido;
                }
                Finalizar(cadenaFinal);
                return Resultado.Listo;
            }
            catch (Exception ex)
            {
                MostrarError("Error al preparar la base de datos en " + servidor + ":" + Environment.NewLine + Environment.NewLine + ex.Message);
                return Resultado.Detenido;
            }
        }

        private void Finalizar(string cadenaConexion)
        {
            SavetoXML(aes.Encrypt(cadenaConexion, Logica.Desencryptacion.appPwdUnique, 256));
            if (cerrado)
            {
                return;
            }
            reloj.Stop();
            timer2.Stop();
            MessageBox.Show(this, "La base de datos está lista. El sistema se reiniciará.", "Instalación", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Application.Restart();
            // Program.Main vuelve a llamar a Application.Run y dejaría este proceso abierto
            Environment.Exit(0);
        }

        public void SavetoXML(object dbcnString)
        {
            XmlDocument doc = new XmlDocument();
            if (File.Exists("ConnectionString.xml"))
            {
                doc.Load("ConnectionString.xml");
            }
            else
            {
                doc.LoadXml("<database DBcnString=\"\"></database>");
            }
            doc.DocumentElement.Attributes[0].Value = Convert.ToString(dbcnString);
            using (XmlTextWriter writer = new XmlTextWriter("ConnectionString.xml", null))
            {
                writer.Formatting = Formatting.Indented;
                doc.Save(writer);
            }
        }

        private static bool ExisteBase(string cadena, string baseDatos)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @nombre", cnn))
            {
                cmd.Parameters.AddWithValue("@nombre", baseDatos);
                cnn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // vistaTicketVenta y validarUsuario están entre los últimos objetos que crea el script
        private static bool BaseCompleta(string cadena, string baseDatos)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(@tabla) IS NOT NULL AND OBJECT_ID(@vista) IS NOT NULL AND OBJECT_ID(@proc) IS NOT NULL THEN 1 ELSE 0 END", cnn))
            {
                cmd.Parameters.AddWithValue("@tabla", "[" + baseDatos + "].dbo.Usuarios");
                cmd.Parameters.AddWithValue("@vista", "[" + baseDatos + "].dbo.vistaTicketVenta");
                cmd.Parameters.AddWithValue("@proc", "[" + baseDatos + "].dbo.validarUsuario");
                cnn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private static void Ejecutar(string cadena, string sql)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand(sql, cnn))
            {
                cmd.CommandTimeout = 120;
                cnn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Ejecuta el script lote por lote (separados por GO) y devuelve los errores encontrados.
        private static List<string> EjecutarScript(string cadena, string script)
        {
            List<string> errores = new List<string>();
            using (SqlConnection cnn = new SqlConnection(cadena))
            {
                cnn.Open();
                foreach (string lote in Regex.Split(script, @"^[ \t]*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(lote))
                    {
                        continue;
                    }
                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(lote, cnn))
                        {
                            cmd.CommandTimeout = 120;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    catch (SqlException ex) when (ex.Class < 20)
                    {
                        // 15023 y 15025: el usuario o el login ya existen
                        if (ex.Number != 15023 && ex.Number != 15025)
                        {
                            errores.Add("(" + ex.Number + ") " + ex.Message);
                        }
                    }
                }
            }
            return errores;
        }

        private async Task BuscarOInstalar()
        {
            OcultarModoProgramador();
            // Puede que el servidor se haya instalado o iniciado desde la última búsqueda
            if (await BuscarServidores() != Resultado.SinServidor)
            {
                return;
            }
            if (lblnombredeservicio.Text.Trim() == "")
            {
                MostrarError("Escriba en modo programador el nombre de la instancia que se va a instalar (por ejemplo SQLEXPRESS).");
                return;
            }

            string rutaInstalador = Path.Combine(Application.StartupPath, Instalador);
            if (!File.Exists(rutaInstalador))
            {
                MessageBox.Show(this,
                    "Falta el instalador de SQL Server:" + Environment.NewLine + rutaInstalador + Environment.NewLine + Environment.NewLine +
                    "Copie el instalador en esa carpeta, o instale SQL Server Express manualmente con el nombre de instancia " + lblnombredeservicio.Text +
                    ", y vuelva a dar click a Instalar Servidor. Si ya está instalado, compruebe que su servicio esté iniciado." +
                    Environment.NewLine + Environment.NewLine + "Detalle de la conexión: " + ultimoErrorConexion,
                    "Falta el instalador", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            await InstalarSqlServer(rutaInstalador);
        }

        private async Task InstalarSqlServer(string rutaInstalador)
        {
            string rutaIni = Path.Combine(Application.StartupPath, "ConfigurationFile.ini");
            File.WriteAllText(rutaIni, txtArgumentosini.Text.Replace("PRUEBAFINAL22", lblnombredeservicio.Text.Trim()), Encoding.Unicode);

            btnInstalarServidor.Visible = false;
            MostrarProgreso("Instalando Servidor...", true);
            reloj.Restart();
            timer2.Start();

            int codigo;
            using (Process proceso = Process.Start(new ProcessStartInfo
            {
                FileName = rutaInstalador,
                WorkingDirectory = Application.StartupPath,
                Arguments = "/ConfigurationFile=\"" + rutaIni + "\" /ACTION=Install /IACCEPTSQLSERVERLICENSETERMS /SECURITYMODE=SQL /SAPWD=\"" +
                    lblcontraseña.Text + "\" /SQLSYSADMINACCOUNTS=\"" + nombre_del_equipo_usuario + "\""
            }))
            {
                await Task.Run(() => proceso.WaitForExit());
                codigo = proceso.ExitCode;
            }
            // 3010: instalado, pero Windows necesita reiniciarse
            if (codigo != 0 && codigo != 3010)
            {
                throw new InvalidOperationException("El instalador de SQL Server terminó con el código " + codigo + " (0x" + codigo.ToString("X8") + ")." + Environment.NewLine +
                    @"Revise Summary.txt en C:\Program Files\Microsoft SQL Server\<versión>\Setup Bootstrap\Log.");
            }

            // El servicio puede tardar en aceptar conexiones
            for (int intento = 1; intento <= IntentosConexion && !cerrado; intento++)
            {
                MostrarProgreso("Conectando con el servidor (intento " + intento + " de " + IntentosConexion + ")...", true);
                Resultado resultado = await PrepararBase(ServidorConNombre());
                if (cerrado || resultado == Resultado.Listo)
                {
                    return;
                }
                if (resultado == Resultado.Detenido)
                {
                    MostrarInicio("No se completó la preparación de la base de datos. De click a Instalar Servidor para volver a intentarlo.");
                    return;
                }
                await Task.Delay(EsperaEntreIntentosMs);
            }
            throw new InvalidOperationException("El instalador terminó, pero no se pudo conectar con el servidor." +
                (codigo == 3010 ? " Reinicie Windows y vuelva a intentarlo." : "") + Environment.NewLine + Environment.NewLine + ultimoErrorConexion);
        }

        private void timer2_Tick(object sender, EventArgs e)
        {
            min.Text = ((int)reloj.Elapsed.TotalMinutes).ToString("00");
            seg.Text = reloj.Elapsed.Seconds.ToString("00");
        }

        private void OcultarModoProgramador()
        {
            PanelDios.Dock = DockStyle.None;
            PanelDios.Size = new Size(1, 1);
        }

        private void btnModoProgramador_Click(object sender, EventArgs e)
        {
            PanelDios.Dock = DockStyle.Fill;
        }

        private void btnvolver_Click(object sender, EventArgs e)
        {
            OcultarModoProgramador();
        }

        private async void btnTransmision_Click(object sender, EventArgs e)
        {
            OcultarModoProgramador();
            await EjecutarSinRepetir(BuscarServidores);
        }

        private async void btnInstalarServidor_Click(object sender, EventArgs e)
        {
            await EjecutarSinRepetir(BuscarOInstalar);
        }

        private async void btnInstalarServi_Click(object sender, EventArgs e)
        {
            await EjecutarSinRepetir(BuscarOInstalar);
        }
    }
}
