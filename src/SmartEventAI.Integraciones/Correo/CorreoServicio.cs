using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SmartEventAI.Aplicacion.Servicios;

namespace SmartEventAI.Integraciones.Correo
{
    /// <summary>
    /// Envío real de correo HTML con MailKit. Credenciales SIEMPRE por
    /// variable de entorno (SMTP_HOST, SMTP_PORT, SMTP_USER, SMTP_PASSWORD,
    /// SMTP_REMITENTE) — nunca hardcodeadas ni logueadas. Cada intento
    /// (éxito o error) se registra en com.CorreoEnviado vía
    /// ICorreoEnviadoRepositorio; si ya hay un ENVIADO previo para la misma
    /// reserva, no reintenta (reenvío idempotente, CA-07).
    /// </summary>
    public class CorreoServicio : ICorreoServicio
    {
        private readonly ICorreoEnviadoRepositorio _correoEnviadoRepositorio;

        public CorreoServicio(ICorreoEnviadoRepositorio correoEnviadoRepositorio)
        {
            _correoEnviadoRepositorio = correoEnviadoRepositorio;
        }

        public async Task<EnvioCorreoResultado> EnviarNotificacionReservaAsync(
            int idReserva, string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken)
        {
            if (await _correoEnviadoRepositorio.YaFueEnviadoAsync(idReserva, cancellationToken))
                return new EnvioCorreoResultado(true, "El correo ya había sido enviado previamente (no se reenvía).");

            string? host = Environment.GetEnvironmentVariable("SMTP_HOST");
            string? usuario = Environment.GetEnvironmentVariable("SMTP_USER");
            string? password = Environment.GetEnvironmentVariable("SMTP_PASSWORD");
            string? remitente = Environment.GetEnvironmentVariable("SMTP_REMITENTE") ?? usuario;
            int puerto = int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out var p) ? p : 587;

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            {
                const string msg = "Configuración SMTP incompleta (SMTP_HOST/SMTP_USER/SMTP_PASSWORD). Ver README, sección 4.";
                await _correoEnviadoRepositorio.RegistrarAsync(idReserva, destinatario, asunto, false, msg, cancellationToken);
                return new EnvioCorreoResultado(false, msg);
            }

            var mensaje = new MimeMessage();
            mensaje.From.Add(MailboxAddress.Parse(remitente));
            mensaje.To.Add(MailboxAddress.Parse(destinatario));
            mensaje.Subject = asunto;
            mensaje.Body = new BodyBuilder { HtmlBody = cuerpoHtml }.ToMessageBody();

            try
            {
                using var cliente = new SmtpClient();
                await cliente.ConnectAsync(host, puerto, SecureSocketOptions.StartTls, cancellationToken);
                await cliente.AuthenticateAsync(usuario, password, cancellationToken);
                await cliente.SendAsync(mensaje, cancellationToken);
                await cliente.DisconnectAsync(true, cancellationToken);

                await _correoEnviadoRepositorio.RegistrarAsync(idReserva, destinatario, asunto, true, null, cancellationToken);
                return new EnvioCorreoResultado(true, "Correo enviado correctamente.");
            }
            catch (Exception ex)
            {
                // Se registra el mensaje técnico en la BD (para auditoría interna),
                // pero nunca se muestra tal cual al usuario final.
                await _correoEnviadoRepositorio.RegistrarAsync(idReserva, destinatario, asunto, false, ex.Message, cancellationToken);
                return new EnvioCorreoResultado(false, "No se pudo enviar el correo. Se registró el intento para auditoría.");
            }
        }

        /// <summary>Plantilla HTML simple para confirmación/cancelación — ajustar estilo según docs/USO_IA.md.</summary>
        public static string ConstruirCuerpoHtml(string tituloEvento, string cuerpo) => $"""
            <html><body style="font-family:Segoe UI,Arial,sans-serif;color:#141826;">
              <h2 style="color:#D6142D;">{tituloEvento}</h2>
              <p>{cuerpo}</p>
              <hr style="border:none;border-top:1px solid #BECDEB;" />
              <p style="font-size:11px;color:#5A647D;">SmartEvent AI — notificación automática, no responder a este correo.</p>
            </body></html>
            """;
    }
}
