using System;
using System.Threading;
using System.Threading.Tasks;

namespace SmartEventAI.Integraciones.OpenAI
{
    /// <summary>Contrato lógico de la respuesta estructurada (JSON Schema) pedida en la Responses API.</summary>
    public record ResultadoAnalisisIA(
        string NivelRiesgo,          // BAJO | MEDIO | ALTO
        string Resumen,              // máx. 300 caracteres
        string[] Alertas,            // 0 a 5
        string[] Recomendaciones,    // 1 a 5
        string CorreoSugerido        // borrador; nunca se envía automáticamente
    );

    public interface IAnalisisReservaServicio
    {
        Task<ResultadoAnalisisIA> AnalizarAsync(int idReserva, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Encapsula la llamada a la Responses API de OpenAI. La IA solo recomienda:
    /// nunca confirma, cancela, modifica totales ni ejecuta SQL directamente.
    /// La clave se lee de OPENAI_API_KEY (variable de entorno / User Secrets),
    /// nunca hardcodeada ni logueada.
    /// </summary>
    public class AnalisisReservaServicio : IAnalisisReservaServicio
    {
        private readonly string _apiKey;
        private readonly string _modelo;

        public AnalisisReservaServicio(string apiKey, string modelo = "gpt-4.1-mini")
        {
            _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
            _modelo = modelo;
        }

        public async Task<ResultadoAnalisisIA> AnalizarAsync(int idReserva, CancellationToken cancellationToken)
        {
            // TODO:
            // 1) Obtener solo los datos necesarios de la reserva (sin PII innecesaria).
            // 2) Construir el prompt + JSON Schema de salida (ver docs oficiales enlazadas en el README).
            // 3) Invocar la Responses API con HttpClient/SDK oficial, con timeout + cancellationToken.
            // 4) Deserializar y VALIDAR contra el esquema antes de devolver el resultado.
            // 5) Registrar el intento en evt.AnalisisIA (éxito, error, modelo, tokens si están disponibles).
            //    Nunca persistir la API key.
            // 6) Ante rechazo, respuesta vacía, JSON inválido, error HTTP o falta de conexión:
            //    devolver un resultado controlado o lanzar una excepción de dominio que la UI
            //    traduzca a un mensaje seguro (sin stack trace) y permita continuar operando.
            throw new NotImplementedException(
                "Implementar la llamada real a la Responses API siguiendo la documentación enlazada en el README.");
        }
    }
}
