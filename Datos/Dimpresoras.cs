using Buman.Logica;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Reporting.WinForms;

namespace Buman.Datos
{
    public class Dimpresoras
    {
        int idcaja;
        private void Mostraridcaja()
        {
            var funcion =new Dcaja();
            funcion.mostrarCajaSerial(ref idcaja);
        }
        public void mostrarImpresorasArea(ref DataTable dt, Limpresoras parametros)
        {
            try
            {
                Mostraridcaja();
                CONEXIONMAESTRA.abrir();
                SqlDataAdapter da = new SqlDataAdapter("mostrarImpresorasArea", CONEXIONMAESTRA.conectar);
                da.SelectCommand.CommandType = CommandType.StoredProcedure;
                da.SelectCommand.Parameters.AddWithValue("@idarea", parametros.Id_Areas_de_Impresion);
                da.SelectCommand.Parameters.AddWithValue("@Idcaja", idcaja);
                da.Fill(dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.StackTrace);
            }
            finally
            {
                CONEXIONMAESTRA.cerrar();
            }
        }
        public bool InsertarImpresorasArea(Limpresoras parametros)
        {
            try
            {
                Mostraridcaja();
                CONEXIONMAESTRA.abrir();
                SqlCommand cmd = new SqlCommand("InsertarImpresorasArea", CONEXIONMAESTRA.conectar);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Id_areas_de_impresion", parametros.Id_Areas_de_Impresion);
                cmd.Parameters.AddWithValue("@Impresora", parametros.Impresora);
                cmd.Parameters.AddWithValue("@Idcaja", idcaja);

                cmd.ExecuteNonQuery();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
            finally
            {
                CONEXIONMAESTRA.cerrar();
            }
        }
        public bool eliminarImporesorasArea(Limpresoras parametros)
        {
            try
            {
                Mostraridcaja();
                CONEXIONMAESTRA.abrir();
                SqlCommand cmd = new SqlCommand("eliminarImpresorasXarea", CONEXIONMAESTRA.conectar);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Idarea", parametros.Id_Areas_de_Impresion);
                cmd.Parameters.AddWithValue("@Impresora", parametros.Impresora);
                cmd.Parameters.AddWithValue("@Idcaja", idcaja);
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return false;
            }
            finally
            {
                CONEXIONMAESTRA.cerrar();
            }
        }
        public void mostrarImpresorasAreaCod(ref DataTable dt, Lareasimpresion parametros)
        {
            try
            {
                Mostraridcaja();
                CONEXIONMAESTRA.abrir();
                SqlDataAdapter da = new SqlDataAdapter("mostrarImpresorasAreaCod", CONEXIONMAESTRA.conectar);
                da.SelectCommand.CommandType = CommandType.StoredProcedure;
                da.SelectCommand.Parameters.AddWithValue("@CodigoArea", parametros.Codigo);
                da.SelectCommand.Parameters.AddWithValue ("@Idcaja",idcaja);

                da.Fill(dt);


            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.StackTrace);
            }
            finally
            {
                CONEXIONMAESTRA.cerrar();
            }
        }
        public void ProbarImpresoras(LocalReport reporte, string Impresora)
        {
            Imprimir(reporte, new[] { Impresora });
        }
        // Imprime en todas las impresoras del área y libera el reporte
        public void ImprimirVarios(LocalReport reporte, string Codigo)
        {
            var dt = new DataTable();
            var parametros = new Lareasimpresion();
            parametros.Codigo = Codigo;
            mostrarImpresorasAreaCod(ref dt, parametros);
            Imprimir(reporte, dt.AsEnumerable().Select(fila => fila["Impresora"].ToString()));
        }
        private void Imprimir(LocalReport reporte, IEnumerable<string> nombres)
        {
            using (reporte)
            {
                var impresoras = nombres.Select(nombre => new PrinterSettings { PrinterName = nombre }).Where(i => i.IsValid).ToList();
                if (impresoras.Count == 0)
                {
                    return;
                }
                try
                {
                    using (var ticket = new ImpresionTicket(reporte))
                    {
                        foreach (var impresora in impresoras)
                        {
                            try
                            {
                                ticket.Imprimir(impresora);
                            }
                            catch (Exception ex)
                            {
                                MostrarErrorImpresion("No se pudo imprimir en " + impresora.PrinterName, ex);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MostrarErrorImpresion("No se pudo preparar la impresión", ex);
                }
            }
        }
        private void MostrarErrorImpresion(string mensaje, Exception ex)
        {
            // El detalle del error de un reporte viene en las excepciones internas
            MessageBox.Show(mensaje + ":" + Environment.NewLine + Environment.NewLine + ex.GetBaseException().Message, "Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
