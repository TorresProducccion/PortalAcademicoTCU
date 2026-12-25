# Portal Académico El Niño y la Bola

Plataforma web privada para publicar y consultar material académico. La desarrolló Alexander Torres Hernández como Trabajo Comunal Universitario (TCU) de la Universidad Fidélitas para El Niño y la Bola, en Calle Blancos, Guadalupe, Costa Rica.

La institución tenía el material repartido en varios medios, sin control de acceso ni revisión antes de publicarlo. El portal lo reúne en un solo lugar, con roles, un flujo de aprobación y un registro de quién hizo cada cambio.

![Página de inicio del portal](docs/capturas/inicio.png)

![Panel de administración](docs/capturas/panel.png)

![Formulario de nueva publicación](docs/capturas/nueva-publicacion.png)

## Funcionalidades

- Usuarios por invitación con enlace de activación, y registro de lectores que un administrador aprueba.
- Cuatro roles: Administrador, Coordinador, Tutor y Lector.
- Compañías: cada coordinador y tutor trabaja solo con el contenido de las suyas.
- Publicaciones con portada, PDF, categoría y nivel, que pasan por revisión antes de publicarse.
- Recursos en PDF con registro de descargas.
- Papelera para publicaciones y recursos.
- Búsqueda, comentarios y moderación.
- Auditoría de acciones e inicios de sesión.
- Logo y colores configurables, modo claro y oscuro.
- Correos de invitación y aprobación con la API de Gmail.

## Tecnologías

| Parte | Tecnología |
|---|---|
| Plataforma | .NET 10, C# |
| Web | ASP.NET Core MVC, Bootstrap 5.3, DataTables, SweetAlert2 |
| API | ASP.NET Core Web API, JWT Bearer 10.0.9, OpenAPI |
| Datos | SQL Server o Azure SQL, Entity Framework Core 10.0.9 |
| Usuarios | ASP.NET Core Identity |
| Correo | Google.Apis.Gmail.v1 1.74.0 |
| Registros | Serilog |

## Arquitectura

```
ProyectoTCU.slnx
├── ProyectoTCU.Backend/      Entidades, Entity Framework Core, migraciones, servicios e Identity
├── ProyectoTCU.Contracts/    Clases compartidas entre la web y la API
├── ProyectoTCU.API/          API REST que valida JWT
└── ProyectoTCU.Frontend/     Aplicación MVC
BD/                           Script SQL del esquema
docs/                         Análisis, arquitectura y diseño de la base de datos
Documentacion_Final/          Documentos finales en PDF
```

El navegador solo habla con la aplicación MVC. Esta mantiene la sesión con una cookie, emite un JWT para el usuario y llama a la API. El panel de administración necesita que la API esté encendida.

## Requisitos

- SDK de .NET 10
- SQL Server o Azure SQL
- `dotnet-ef`, solo si va a manejar las migraciones a mano

## Configuración

El repositorio no trae credenciales. Los valores que empiezan con `PONER_` están en `ProyectoTCU.API/appsettings.json` y en `ProyectoTCU.Frontend/appsettings.json`, y deben quedar iguales en los dos.

### Base de datos (`ConnectionStrings:DefaultConnection`)

| Marcador | Qué va ahí | Dónde se consigue |
|---|---|---|
| `PONER_SERVIDOR` | Dirección del servidor | En Azure Portal, en la página de la base de datos: `nombre.database.windows.net` |
| `PONER_BASE_DE_DATOS` | Nombre de la base | El que se eligió al crearla |
| `PONER_USUARIO_BD` | Usuario de SQL | El administrador del servidor o un usuario creado para la aplicación |
| `PONER_CONTRASENA_BD` | Contraseña de ese usuario | Se define al crear el servidor y se puede restablecer en Azure Portal |

Para trabajar con un SQL Server local, reemplace la cadena completa:

```
Server=localhost;Database=ProyectoTCU;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True
```

### Correo (sección `Gmail`)

| Marcador | Qué va ahí | Dónde se consigue |
|---|---|---|
| `PONER_CORREO_GMAIL` | Cuenta que envía los correos | La cuenta de Gmail del sistema |
| `PONER_CLIENT_ID` y `PONER_CLIENT_SECRET` | Credenciales OAuth | En Google Cloud Console: active la API de Gmail y cree un ID de cliente de OAuth |
| `PONER_REFRESH_TOKEN` | Token de actualización | Se obtiene al autorizar esa cuenta con el cliente OAuth y el permiso para enviar correos |

Si no va a enviar correos, deje esos cuatro valores vacíos (`""`). Así el sistema usa el modo de desarrollo y escribe cada correo en el registro, con el enlace de activación incluido. Si deja los marcadores, intentará usar Gmail y el envío va a fallar.

### Claves que no están en `appsettings.json`

| Clave | Uso |
|---|---|
| `Jwt:Key` | Firma los tokens. Debe ser larga, aleatoria e igual en la web y la API |
| `Seed:AdminPassword` | Contraseña del primer administrador |

Las dos son obligatorias fuera de `Development`. En `Development` hay valores de respaldo en el código, que sirven solo para pruebas locales. La web y la API comparten el mismo `UserSecretsId`, así que basta con guardarlas una vez:

```
dotnet user-secrets set "Jwt:Key" "su-clave" --project ProyectoTCU.Frontend
dotnet user-secrets set "Seed:AdminPassword" "su-contraseña" --project ProyectoTCU.Frontend
```

En un servidor se usan variables de entorno, por ejemplo `Jwt__Key` y `Gmail__ClientSecret`. No suba valores reales al repositorio.

`Api:BaseUrl` indica dónde está la API. En `Development` es `http://localhost:5100`.

## Base de datos

Al iniciar, la web aplica las migraciones y crea los roles y el administrador. Revise la cadena de conexión antes de ejecutar, porque los cambios se hacen en la base a la que apunta.

## Ejecución

En dos terminales:

```
dotnet run --project ProyectoTCU.API --launch-profile http
dotnet run --project ProyectoTCU.Frontend --launch-profile http
```

La web queda en `http://localhost:5002`. El usuario inicial es `admin@elninoylabola.cr`.

## Estado y limitaciones

- No hay un proyecto de pruebas automatizadas. El plan y los casos de prueba están en `Documentacion_Final`.
- Al preparar este repositorio el sistema no se compiló ni se ejecutó.
- No se incluyen los archivos subidos por usuarios (`App_Data`), la copia de la base con datos, los registros ni el manual de usuario, cuyas capturas muestran datos de personas.
- El único cambio en la configuración son las credenciales, reemplazadas por marcadores.
