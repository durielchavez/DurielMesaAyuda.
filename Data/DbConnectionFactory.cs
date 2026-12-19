using MySqlConnector;

namespace DurielMesaAyuda.Data;

// Crea conexiones a MySQL usando la cadena "MySql" de la configuración.
// La contraseña real NO va en appsettings.json: se coloca en appsettings.Local.json
// (ignorado por Git) o en la variable de entorno ConnectionStrings__MySql.
public class DbConnectionFactory
{
    private readonly string _cadena;

    public DbConnectionFactory(IConfiguration configuracion)
    {
        _cadena = configuracion.GetConnectionString("MySql")
                  ?? throw new InvalidOperationException("Falta la cadena de conexión 'MySql' en appsettings.");
    }

    public MySqlConnection Crear() => new MySqlConnection(_cadena);
}
