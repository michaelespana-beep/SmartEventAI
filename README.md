# SmartEvent AI

Sistema de escritorio (WinForms, .NET 8, C#) para la gestión de reservas de
salones y recursos de eventos corporativos — Examen práctico EX-002-2-A-2026.

Este repositorio arranca con la **base arquitectónica y el punto de partida
visual** del proyecto. Está pensado para que completes el resto sobre esta
misma estructura, sin desviarte de las reglas del examen (capas separadas,
SQL solo en Infraestructura, async/await, sin secretos en Git).

## 1. Identidad visual — tema "Aracnido"

Todo el diseño gira en torno a una telaraña dibujada con GDI+ (sin imágenes
externas, sin licencias de terceros):

- Paleta: obsidiana `#0D0D10` de fondo, hilos gris-plata `#3C3C46`, acento
  rojo viuda negra `#C41E3A`.
- `Tema/TemaAracnido.cs` centraliza colores, fuentes y dos métodos de dibujo:
  `DibujarTelarana` (hilos + aros concéntricos desde una esquina) y
  `DibujarArana` (glifo vectorial de araña con patas en curva Bézier).
- `Formularios/FrmLogin.cs` es la pieza insignia: ventana sin marco nativo,
  telaraña en las esquinas, tarjeta de acceso "colgada" de un hilo con una
  araña dibujada en la esquina superior.
- Reutiliza `TemaAracnido.AplicarFormularioBase`, `EstilizarBotonPrimario` y
  `EstilizarCampoTexto` en el resto de formularios (`FrmPrincipal`,
  `FrmCatalogos`, `FrmReservaEdicion`, `FrmReservasConsulta`,
  `FrmAuditoriaIntegraciones`) para que todo el sistema comparta la misma
  identidad sin repetir código de estilo.
- Sugerencia para `FrmPrincipal`: usar el glifo de araña como ícono de menú
  (cada opción = una "pata" desplegándose) y la telaraña como fondo del
  panel de bienvenida.

## 2. Arquitectura de carpetas

```
src/
  SmartEventAI.Dominio/          Modelos y reglas de negocio puras (sin SQL, sin UI)
  SmartEventAI.Aplicacion/       Servicios de orquestación (interfaces + casos de uso)
  SmartEventAI.Infraestructura/  Acceso a datos (Microsoft.Data.SqlClient, TVP, IDisposable/await using)
  SmartEventAI.Integraciones/    Correo (MailKit) y OpenAI (Responses API)
  SmartEventAI.Presentacion/     Formularios WinForms + Tema (sin SQL, sin llamadas directas a SMTP/OpenAI)
database/
  00_SmartEventAI.sql            Script completo: esquemas, tablas, TVP, datos semilla, SPs
docs/
  (agregar: modelo-datos.png, USO_IA.md, evidencias/)
```

Cada proyecto de `src/` debe convertirse en un `.csproj` (Class Library para
todos menos Presentación, que es `WinExe`) referenciado desde una
`SmartEventAI.sln`. Aún no se generaron los `.csproj`/`.sln` — créalos con
`dotnet new` para no atarte a una versión de Visual Studio:

```bash
dotnet new sln -n SmartEventAI
dotnet new classlib -n SmartEventAI.Dominio -o src/SmartEventAI.Dominio
dotnet new classlib -n SmartEventAI.Aplicacion -o src/SmartEventAI.Aplicacion
dotnet new classlib -n SmartEventAI.Infraestructura -o src/SmartEventAI.Infraestructura
dotnet new classlib -n SmartEventAI.Integraciones -o src/SmartEventAI.Integraciones
dotnet new winforms -n SmartEventAI.Presentacion -o src/SmartEventAI.Presentacion
dotnet sln add src/**/*.csproj
```

Luego copia los `.cs` ya escritos dentro de cada proyecto (respetando
namespaces) y agrega las referencias entre proyectos según la dirección de
dependencia: `Presentacion → Aplicacion → Dominio`, y
`Infraestructura/Integraciones → Aplicacion` (nunca al revés).

## 3. Base de datos

```bash
sqlcmd -S <servidor> -i database/00_SmartEventAI.sql
```

El script crea `SmartEventAI` desde cero (esquemas `seg`/`evt`/`com`, tablas
con PK/FK/auditoría, el tipo tabla `evt.ReservaDetalleTVP` y los 6
procedimientos obligatorios). Los `PasswordHash` semilla ya están generados
con el mismo algoritmo que usa la app (`PasswordHasher.cs`, PBKDF2-HMACSHA256,
100000 iteraciones) — son solo para desarrollo/demo:

| Usuario | Contraseña | Rol |
|---|---|---|
| admin | `Admin#2026` | ADMINISTRADOR |
| coordinador1 | `Coord#2026` | COORDINADOR |

Documenta en `docs/USO_IA.md` que estos hashes fueron generados con IA para
fines de desarrollo, y regenera credenciales antes de cualquier uso real.

### Variable de entorno necesaria para ejecutar la app

`FrmLogin` ya está conectado a `AutenticacionServicio` → `UsuarioRepositorio`
→ SQL Server real. Antes de presionar F5 define la cadena de conexión:

```powershell
setx SQLCONNECTIONSTRING "Server=localhost;Database=SmartEventAI;Trusted_Connection=True;TrustServerCertificate=True;"
```

(cierra y vuelve a abrir Visual Studio para que tome la variable nueva). Si
no está definida, la app muestra un mensaje claro en vez de fallar en
silencio o exponer la cadena real.

Pendiente por implementar en SQL/servicios (no cubierto aún):
- Bloqueo temporal de usuario tras intentos fallidos (columnas ya existen:
  `IntentosFallidos`, `BloqueadoHasta`).
- Procedimiento o lógica de aplicación para reenvío idempotente de correo
  (CA-07): usa `com.CorreoEnviado` para detectar si ya hubo un `ENVIADO`
  antes de reintentar.

## 4. Configuración sin secretos

Crea `appsettings.example.json` (solo valores ficticios) y `.gitignore`
**antes** del primer commit con configuración real:

```
bin/
obj/
.vs/
appsettings.json
*.user
```

Variables necesarias (léelas por entorno o User Secrets, nunca hardcodeadas):
`SQLCONNECTIONSTRING`, `SMTP_HOST`, `SMTP_PORT` (opcional, default 587),
`SMTP_USER`, `SMTP_PASSWORD`, `SMTP_REMITENTE` (opcional, default = SMTP_USER),
`OPENAI_API_KEY`.

Ejemplo con Gmail (requiere una "contraseña de aplicación", no la contraseña normal):

```powershell
setx SMTP_HOST "smtp.gmail.com"
setx SMTP_PORT "587"
setx SMTP_USER "tucuenta@gmail.com"
setx SMTP_PASSWORD "tu-contraseña-de-aplicacion"
```

Si no defines estas variables, `CorreoServicio` no falla la app: registra el
error en `com.CorreoEnviado` y `FrmReservaEdicion` muestra un mensaje breve
sin bloquear la confirmación/cancelación (el estado de la reserva ya quedó
guardado correctamente en SQL de todas formas).

## 5. Integración con OpenAI

`Integraciones/OpenAI/AnalisisReservaServicio.cs` ya define el contrato
(`ResultadoAnalisisIA`) y deja marcado con `TODO` dónde va la llamada real a
la Responses API. Documentación oficial:
- Responses API y cliente .NET: https://developers.openai.com/api/docs/quickstart
- Salidas estructuradas (JSON Schema): https://developers.openai.com/api/docs/guides/structured-outputs

## 6. Lo que falta por construir sobre esta base

Ya resuelto: `.csproj`/`.sln` reales y compilando, `ConexionFactory` +
`UsuarioRepositorio` (SqlClient parametrizado, `await using`),
`PasswordHasher` (PBKDF2 nativo), `AutenticacionServicio` con control de
intentos fallidos y bloqueo temporal, `FrmLogin` conectado de punta a punta
contra SQL Server real, `FrmPrincipal` (MDI, menú por permisos según
`Usuario.Rol`, cierre de sesión con bucle en `Program.cs`),
`FrmReservaEdicion` completo (cabecera, grilla editable con recálculo en
tiempo real, Guardar/Confirmar/Cancelar contra `ReservaRepositorio`),
`CorreoServicio` real con MailKit (envío HTML, idempotente vía
`com.CorreoEnviado`), `FrmReservasConsulta` (filtros combinados +
`CancellationToken` cancelando búsquedas obsoletas), `FrmCatalogos`
(alta/edición/inactivación de clientes, salones y recursos en tres
pestañas), y `FrmAuditoriaIntegraciones` (historial de correos enviados y
análisis IA, solo visible para ADMINISTRADOR).

Pendiente:

1. Implementación real de `AnalisisReservaServicio` (Responses API) y
   conectar el botón "Analizar con IA". Requiere tu propia `OPENAI_API_KEY`
   — sin ella, la pestaña "Análisis IA" de auditoría queda vacía (es
   esperado, no es un error).
2. Validación de disponibilidad *antes* de guardar en la UI de
   `FrmReservaEdicion` (hoy solo la valida SQL al ejecutar
   `sp_Reserva_Guardar`, que es la fuente de verdad, pero conviene llamar
   `sp_Disponibilidad_Validar` al cambiar fecha/hora/salón para avisar
   antes de intentar guardar).
3. `docs/USO_IA.md`, `docs/modelo-datos.png`, `docs/evidencias/` con CA-01 a CA-10.
4. Historial de commits progresivo (≥10, en ≥3 momentos) y tag `v1.0.0`.

## 7. Usuario semilla

| Usuario | Rol | Nota |
|---|---|---|
| admin | ADMINISTRADOR | Rehashear password antes de usar |
| coordinador1 | COORDINADOR | Rehashear password antes de usar |

## 8. Casos de prueba (CA-01 a CA-10)

Ver la tabla del enunciado del examen. Documentar cada uno con capturas en
`docs/evidencias/`.

## 9. Commit de entrega

`git tag v1.0.0 <hash-corto>` — reemplazar `<hash-corto>` aquí una vez
generado.
