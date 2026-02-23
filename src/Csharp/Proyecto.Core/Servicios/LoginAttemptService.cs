namespace Proyecto.Core.Servicios;

public class LoginAttemptService
{
    private Dictionary<string, (int Intentos, DateTime UltimoIntento)> _intentos = new();
    private const int MAX_INTENTOS = 5;
    private const int MINUTOS_BLOQUEO = 15;

    public bool PuedeLentar(string email)
    {
        if (!_intentos.ContainsKey(email))
            return true;

        var (intentos, ultimoIntento) = _intentos[email];
        var tiempoTranscurrido = DateTime.UtcNow.Subtract(ultimoIntento).TotalMinutes;

        if (tiempoTranscurrido > MINUTOS_BLOQUEO)
        {
            _intentos.Remove(email);
            return true;
        }

        return intentos < MAX_INTENTOS;
    }

    public void RegistrarIntentoFallido(string email)
    {
        if (!_intentos.ContainsKey(email))
            _intentos[email] = (1, DateTime.UtcNow);
        else
        {
            var (intentos, _) = _intentos[email];
            _intentos[email] = (intentos + 1, DateTime.UtcNow);
        }
    }

    public void LimpiarIntentos(string email)
    {
        if (_intentos.ContainsKey(email))
            _intentos.Remove(email);
    }

    public int ObtenerIntentosRestantes(string email)
    {
        if (!_intentos.ContainsKey(email))
            return MAX_INTENTOS;

        var (intentos, _) = _intentos[email];
        return MAX_INTENTOS - intentos;
    }
}
