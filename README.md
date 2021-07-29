# Buman

Aplicación de escritorio para Windows que gestiona la atención de un restaurante: mesas, pedidos, cocina, cobros, caja y reportes. Está hecha en C# con Windows Forms y SQL Server.

![Resumen de ventas con datos de ejemplo](docs/resumen-ventas.png)

<details>
<summary>Ver un comprobante de venta</summary>

<img src="docs/comprobante.png" alt="Comprobante de venta con datos de ejemplo" width="320">

</details>

## Funcionalidades

- **Salones y mesas:** varios salones, cambio de mesa, consulta de cuentas abiertas y pedidos para llevar.
- **Pedidos:** se toman por mesa, con cantidad de personas y notas para cocina (una por pedido o una por producto).
- **Cocina:** pantalla con los pedidos pendientes, para marcarlos como preparados y despachados.
- **Cobro:** efectivo y tarjeta, con cálculo de vuelto e impuesto configurable (por ejemplo, IGV 18 %).
- **Caja:** apertura con efectivo inicial, ingresos y salidas de dinero, y cierre con la diferencia entre lo calculado y lo contado.
- **Impresión:** pedidos, precuentas, comprobantes y cierre de caja en tickets de 8 cm, con impresoras asignadas por área.
- **Reportes:** resumen de ventas por fechas y por empleado, y productos más vendidos. Se pueden imprimir y exportar a PDF, Excel y Word.
- **Códigos QR:** hoja imprimible con una tarjeta por mesa.
- **Usuarios y permisos:** roles de Mozo, Cajero y Administrador, con acceso por módulo.
- **Varias computadoras:** una principal con la base de datos y las demás conectadas por red.
- **Asistente de instalación:** crea la base de datos la primera vez que se abre la aplicación.

## Tecnologías

| Área | Tecnología |
|---|---|
| Lenguaje y plataforma | C# y .NET Framework 4.8 |
| Interfaz | Windows Forms |
| Base de datos | SQL Server Express |
| Acceso a datos | ADO.NET y procedimientos almacenados |
| Reportes | RDLC con Microsoft ReportViewer 150.1652.0 |
| Códigos QR | QRCoder 1.6.0 |

## Requisitos

- Windows 8.1 u 10 y permisos de administrador (la aplicación los pide al abrirse).
- Visual Studio 2019 o posterior, con la carga de trabajo **Desarrollo de escritorio de .NET**.
- SQL Server Express con la instancia `SQLEXPRESS`.
- Internet la primera vez que se compila, para descargar los paquetes NuGet.
- Opcional: una impresora térmica de 8 cm para los tickets.
- Opcional: la extensión [Microsoft RDLC Report Designer](https://marketplace.visualstudio.com/items?itemName=ProBITools.MicrosoftRdlcReportDesignerforVisualStudio2022), para editar los reportes de forma visual.

## Instalación

### 1. Instalar SQL Server Express

Descárgalo de la [página de Microsoft](https://www.microsoft.com/es-es/sql-server/sql-server-downloads) y elige la instalación **Básica**. Comprueba que la instancia se llame `SQLEXPRESS` e instálalo con el mismo usuario de Windows que usará la aplicación.

### 2. Descargar y compilar

```bash
git clone https://github.com/ZielGit/Buman.git
```

Abre `Buman.sln` en Visual Studio y usa **Compilar > Recompilar solución**. El ejecutable se llama `Bumam.exe`.

### 3. Primer inicio

1. Ejecuta la aplicación y elige **Principal**.
2. Espera el mensaje "La base de datos está lista". La aplicación se reinicia sola.
3. Registra la empresa: nombre, logo, país, moneda, impuesto, tipo de notas y carpeta para las copias de seguridad. El logo y la moneda aparecen en los tickets y reportes.
4. Crea el usuario principal. Su nombre es `admin` y la contraseña debe ser **solo de números** (máximo 6), porque el inicio de sesión usa un teclado numérico.

La conexión se guarda cifrada en `ConnectionString.xml`, junto a `Bumam.exe`. El archivo se crea solo y no se incluye en el repositorio. Para volver a elegir la conexión, cierra la aplicación, bórralo y ábrela de nuevo.

> **Atención:** si la base `BASEBRIRESTCSHARP` ya existe, el asistente pregunta qué hacer. **Sí** borra todos sus datos; **No** los conserva.

### Licencia de uso

La aplicación se instala con una licencia de prueba de 30 días. Al vencer, la computadora principal pide un archivo de licencia para iniciar sesión.

## Conectar otras computadoras

La computadora **Principal** tiene la base de datos y debe estar encendida. En las demás, elige **Secundaria** e indica la IP de la principal, que aparece en el título de su ventana de inicio de sesión. Haz esto después de terminar el primer inicio en la principal.

La instalación Básica de SQL Server no permite estas conexiones. En la computadora principal hay que:

1. Activar el modo de autenticación mixto (SQL Server y Windows).
2. Habilitar TCP/IP y fijar un puerto, por ejemplo el 1433.
3. Permitir ese puerto en el Firewall de Windows y reiniciar el servicio de SQL Server.

Si usas un puerto fijo, escribe la IP y el puerto separados por una coma: `192.168.1.10,1433`.

La opción **Conectar a Bd existente** sirve para indicar a mano el servidor y la base de datos, con usuario de Windows o de SQL Server.

## Uso

1. Inicia sesión e indica el efectivo inicial de la caja.
2. En **Herramientas > Administrar**, configura las mesas, productos, usuarios, impresoras y comprobantes.
3. Elige una mesa, agrega los productos y pulsa **Enviar** para mandar el pedido a cocina.
4. Usa **PRE Cuenta** para imprimir la cuenta y **Cobrar** para registrar el pago.
5. Al terminar el turno, usa **Herramientas > Cerrar caja**. Después del cierre, la computadora principal genera una copia de seguridad y la aplicación se cierra.

### Copias de seguridad

En **Administrar** están **Generar copia de seguridad** y **Restaurar base de datos**, solo en la computadora principal.

- **Generar:** guarda un `.bak` en la carpeta elegida en **Administrar > Empresa**, dentro de `Copias_de_Seguridad_de_buman`, y comprueba que se pueda leer. El servicio de SQL Server necesita permiso de escritura en esa carpeta.
- **Restaurar:** reemplaza la base actual por la copia. Antes valida el archivo y guarda una copia de los datos actuales (`BASEBRIRESTCSHARP_antes_de_restaurar_...bak`) en la carpeta de respaldos de SQL Server. Si algo falla, recupera esos datos. Esas copias no se borran solas.

## Estructura del proyecto

```text
Buman/
├── Datos/                        Acceso a SQL Server
├── Logica/                       Entidades, cifrado, conexión e impresión de tickets
├── Presentacion/                 Formularios y controles
│   ├── AsistenteInstalacion/     Instalación, empresa y usuario principal
│   ├── Conexionremota/           Conexión de computadoras secundarias
│   ├── PUNTO DE VENTA/           Mesas, pedidos y cobros
│   └── Reportes/                 Reportes RDLC y carga de sus datos
├── Resources/                    Imágenes e íconos
├── docs/                         Imágenes de la documentación
└── script.sql                    Script de la base de datos (referencia)
```

El asistente usa su propia copia del script, incluida en `InstalarServidor.resx`. Si cambias una tabla o un procedimiento, actualiza ambos.

## Problemas frecuentes

| Problema | Solución |
|---|---|
| "No se encontró SQL Server" | Comprueba que el servicio `SQL Server (SQLEXPRESS)` esté iniciado. |
| "Falta el instalador de SQL Server" | Instala SQL Server Express a mano y pulsa otra vez **Instalar Servidor**. |
| Una computadora secundaria muestra "Sin conexion" | Revisa la IP, el puerto, el firewall y que la principal tenga activado el modo de autenticación mixto. |
| "SQL Server no puede escribir en la carpeta" al generar una copia | Elige otra carpeta en **Administrar > Empresa**, por ejemplo `C:\Respaldos`, y da permiso de escritura al servicio de SQL Server. |
| "SQL Server no puede leer el archivo" al restaurar | Copia el `.bak` a una carpeta a la que el servicio de SQL Server tenga acceso, por ejemplo `C:\Respaldos`. |
| No se imprime nada | Asigna una impresora a cada área en **Administrar > Impresoras**. Si el área no tiene una impresora válida, no se muestra ningún aviso. |
| La aplicación vuelve a mostrar el asistente | No pudo conectarse a la base de datos. Comprueba el servicio de SQL Server antes de elegir una opción. |

## Seguridad

Es un proyecto educativo. Antes de usarlo con datos reales, cambia las credenciales predeterminadas de la base de datos y guarda las contraseñas de los usuarios con un hash.

## Licencia

Este proyecto está bajo la Licencia MIT. Ver el archivo [LICENSE](LICENSE.md) para más detalles.

## Autor

**Frans J. Vilcahuamán Rojas**
- GitHub: [@ZielGit](https://github.com/ZielGit)
- LinkedIn: [in/frans-vilcahuaman](https://www.linkedin.com/in/frans-vilcahuaman/)
