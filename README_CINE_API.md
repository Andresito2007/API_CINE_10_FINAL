# CINE API — Sistema de Venta de Entradas de Cine

API REST desarrollada en **C# y ASP.NET Core 10** para gestionar tickets de cine. El proyecto utiliza **SQLite y Entity Framework Core** para la persistencia de datos, una arquitectura por capas y autenticación/autorización mediante **ASP.NET Core Identity, JWT y refresh tokens**.

# Integrantes

- Ochupe Ayma Estefano Alessandro
- Choqque Mejia Andres David
- Tomayquispe Amasifuen Rodrigo Isaias

# Objetivo general

Desarrollar una API RESTful para gestionar la venta de entradas de cine, aplicando buenas prácticas de programación en C#, separación de responsabilidades, validación de datos, persistencia relacional, manejo centralizado de excepciones y control de acceso mediante roles.

# Tecnologías utilizadas

| C# | Lenguaje de programación |
| .NET 10 / ASP.NET Core 10 | Framework de la API |
| Entity Framework Core 10 | ORM y acceso a datos |
| SQLite | Base de datos relacional |
| ASP.NET Core Identity | Gestión de usuarios, contraseñas y roles |
| JWT (JSON Web Token) | Autenticación basada en tokens |
| Refresh tokens | Renovación del JWT sin volver a iniciar sesión |
| Postman | Pruebas de endpoints |
| Git y GitHub | Control de versiones |

# Mejoras implementadas (retroalimentación del docente)

A partir de la retroalimentación recibida se incorporaron las siguientes mejoras:

| Mejora | Qué se hizo |
| ------ | ----------- |
| Respuestas 401/403 personalizadas | `JwtBearerEvents` (`OnChallenge` y `OnForbidden`) devuelven el mismo formato `ErrorResponse` que el resto de errores, mediante `RespuestasSeguridad`. Se distingue token ausente, token inválido y token expirado. |
| Consultas asíncronas | Repositorios, servicios y controladores usan `async/await` (`ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `SaveChangesAsync`). |
| Consultas directas a la base de datos | La validación de asiento ocupado ya no carga todos los tickets en memoria: `ExisteAsientoOcupadoAsync` resuelve la consulta en SQL con `AnyAsync`. |
| Cada usuario ve solo sus tickets | El `Cliente` se vincula con el usuario de Identity (`UsuarioId`). El rol `usuario` solo consulta sus propios tickets; un ticket ajeno responde 404. El rol `admin` ve todo. |
| Refresh token | El login devuelve un access token de corta duración y un refresh token. Se agregan los endpoints `refresh` (con rotación) y `logout`. En la base de datos solo se guarda el hash SHA-256 del refresh token. |
| Pruebas en Postman | Colección actualizada con login de administrador, refresh/logout y casos negativos (401, 403, 404, 409, 400). |

# Gestión de tickets

- Registrar tickets.
- Consultar todos los tickets y consultar un ticket por ID.
- Actualizar y eliminar tickets.
- Consultar los tickets asociados a un cliente.
- Generar el identificador del ticket mediante la base de datos.
- Asignar el estado inicial `Activo`.
- Validar los datos recibidos.
- Comprobar que existan el cliente y la película asociados.
- Evitar la venta duplicada de un asiento para la misma película, fecha de función y sala, considerando tickets activos. La comprobación se realiza con una consulta directa a la base de datos y sin distinguir mayúsculas.
- Restringir la consulta de tickets según el dueño: el rol `usuario` solo ve los tickets de su propio cliente.

# Persistencia con SQLite y Entity Framework Core

- Uso de `AppDbContext` como contexto de acceso a datos.
- Definición de los conjuntos `DbSet<Cliente>`, `DbSet<Pelicula>`, `DbSet<Ticket>` y `DbSet<RefreshToken>`.
- Configuración de claves primarias, propiedades obligatorias, longitudes máximas e índices mediante `OnModelCreating`.
- Datos iniciales de clientes, películas y tickets mediante `HasData()`.
- Repositorios de clientes, películas, tickets y refresh tokens implementados con Entity Framework Core y consultas LINQ asíncronas.
- Aplicación automática de migraciones pendientes al iniciar la API mediante `Database.Migrate()`.

# Relaciones entre entidades

La entidad `Ticket` contiene las claves foráneas `ClienteId` y `PeliculaId`.

- **Cliente – Ticket (1:N):** un cliente puede tener varios tickets; cada ticket pertenece a un cliente. La relación utiliza la propiedad de navegación `Ticket.Cliente` y la colección `Cliente.Tickets`.
- **Pelicula – Ticket (1:N):** una película puede estar asociada a varios tickets; cada ticket referencia una película mediante `PeliculaId`. La relación está configurada mediante Fluent API, sin propiedad de navegación en los modelos actuales.
- **Usuario (Identity) – Cliente (1:1 opcional):** cada usuario registrado tiene un cliente vinculado mediante `Cliente.UsuarioId`. Los clientes de los datos iniciales no tienen usuario. Si se elimina el usuario, `UsuarioId` queda en `null` (`SetNull`).
- **Usuario (Identity) – RefreshToken (1:N):** un usuario puede tener varios refresh tokens. Si se elimina el usuario, se eliminan sus refresh tokens (`Cascade`).
- Las relaciones de tickets utilizan `DeleteBehavior.Restrict`, para impedir que se elimine un cliente o una película mientras existan tickets relacionados.
- Se utiliza `[JsonIgnore]` en las propiedades de navegación del cliente para evitar ciclos al serializar las entidades a JSON.

# Migraciones

El proyecto incluye las siguientes migraciones:

1. `MigracionInicial`: crea las tablas iniciales de clientes, películas y tickets, junto con sus datos iniciales.
2. `AgregarTelefonitoCliente`: agrega el campo opcional `Telefono` a la tabla `Clientes`.
3. `RelacionTicketsClientes`: incorpora las claves foráneas de tickets hacia clientes y películas y sus índices.
4. `AgregarIdentity`: agrega las tablas necesarias para ASP.NET Core Identity, usuarios y roles.
5. `AgregarUsuarioACliente`: agrega la columna `UsuarioId` a `Clientes`, con índice único y clave foránea hacia `AspNetUsers`.
6. `AgregarRefreshTokens`: crea la tabla `RefreshTokens`, con clave foránea hacia `AspNetUsers` e índice único sobre `TokenHash`.

Las migraciones se encuentran en `API_CINE/Migrations/`. La aplicación ejecuta `contexto.Database.Migrate()` durante el inicio para aplicar las migraciones pendientes.

# Autenticación y autorización

Se implementó autenticación mediante ASP.NET Core Identity, JWT y refresh tokens:

- Registro de usuarios con correo, contraseña, nombre, DNI y teléfono opcional. Al registrarse se crea también el `Cliente` vinculado al usuario.
- Inicio de sesión con emisión de un access token JWT (15 minutos) y un refresh token (7 días).
- Renovación del access token mediante el refresh token, con rotación: el refresh token usado queda revocado y se entrega uno nuevo.
- Cierre de sesión (`logout`) que revoca el refresh token.
- En la base de datos solo se almacena el hash SHA-256 del refresh token, nunca el valor original.
- Validación de contraseña mediante Identity.
- Las contraseñas son administradas por Identity, que las almacena mediante hash.
- El token incluye identificador, nombre, correo y roles del usuario.
- Endpoint protegido para consultar la identidad del usuario autenticado.
- Roles implementados: `admin` y `usuario`.
- Los usuarios que se registran desde la API reciben el rol `usuario`.
- Al iniciar la aplicación se comprueba la existencia de los roles y se crea un administrador de prueba si todavía no existe.
- Las respuestas 401 (sin token, token inválido o expirado) y 403 (rol insuficiente) usan el mismo formato `ErrorResponse` que el resto de errores.

**Administrador de prueba (solo desarrollo):**

- Correo: `admin@cine.com`
- Contraseña: `Admin123`

Estas credenciales están definidas en el código para facilitar las pruebas locales. Deben cambiarse o eliminarse antes de cualquier despliegue real.

# Manejo de excepciones

La aplicación utiliza `ManejadorExcepciones` como manejador centralizado y excepciones personalizadas:

| Excepción                        | Código HTTP | Uso                                              |
| -------------------------------- | ----------: | ------------------------------------------------ |
| `NoEncontradoException`          |         404 | Recurso inexistente o ticket de otro usuario     |
| `ReglaNegocioException`          |         400 | Incumplimiento de una regla de negocio           |
| `ConflictoException`             |         409 | Conflicto, como un asiento ocupado o DNI repetido |
| `CredencialesInvalidasException` |         401 | Correo o contraseña incorrectos                  |
| `RefreshTokenInvalidoException`  |         401 | Refresh token inexistente, vencido o revocado    |
| Otras excepciones                |         500 | Error interno no previsto                        |

Los errores 401 y 403 generados por la autenticación JWT no son excepciones: se personalizan en `Program.cs` mediante `JwtBearerEvents` y se escriben con `RespuestasSeguridad`, usando el mismo formato `ErrorResponse`.

## Arquitectura y estructura del proyecto

El proyecto separa las responsabilidades en controladores, servicios, repositorios, modelos, DTO, contexto de datos y componentes transversales.

```text
CINEAPI10_SQLITE/
├── README.md
└── API_CINE/
    ├── Controllers/
    │   ├── AuthController.cs
    │   └── TicketsController.cs
    ├── Data/
    │   └── AppDbContext.cs
    ├── Dtos/
    │   ├── ErrorResponse.cs
    │   ├── TicketRequestDto.cs
    │   ├── RegistroRequestDto.cs
    │   ├── LoginRequestDto.cs
    │   ├── RefreshRequestDto.cs
    │   ├── TokenResponse.cs
    │   ├── UsuarioActual.cs
    │   └── UsuarioResponse.cs
    ├── Exceptions/
    │   ├── ConflictoException.cs
    │   ├── NoEncontradoException.cs
    │   ├── ReglaNegocioException.cs
    │   ├── CredencialesInvalidasException.cs
    │   └── RefreshTokenInvalidoException.cs
    ├── Middleware/
    │   ├── ManejadorExcepciones.cs
    │   └── RespuestasSeguridad.cs
    ├── Migrations/
    │   ├── MigracionInicial
    │   ├── AgregarTelefonitoCliente
    │   ├── RelacionTicketsClientes
    │   ├── AgregarIdentity
    │   ├── AgregarUsuarioACliente
    │   ├── AgregarRefreshTokens
    │   └── AppDbContextModelSnapshot.cs
    ├── Models/
    │   ├── Cliente.cs
    │   ├── Pelicula.cs
    │   ├── RefreshToken.cs
    │   └── Ticket.cs
    ├── Repository/
    │   ├── IClienteRepository.cs
    │   ├── ClienteRepository.cs
    │   ├── IPeliculaRepository.cs
    │   ├── PeliculaRepository.cs
    │   ├── IRefreshTokenRepository.cs
    │   ├── RefreshTokenRepository.cs
    │   ├── ITicketRepository.cs
    │   └── TicketRepository.cs
    ├── Services/
    │   ├── ITicketService.cs
    │   ├── TicketService.cs
    │   ├── AuthService.cs
    │   ├── RefreshTokenService.cs
    │   └── TokenService.cs
    ├── postman/
    │   └── CINE_API_DEFINITIVO.postman_collection.json
    ├── Properties/
    │   └── launchSettings.json
    ├── Program.cs
    ├── appsettings.json
    ├── appsettings.Development.json
    ├── dotnet-tools.json
    └── API_CINE.csproj
```

# Responsabilidad de las capas

- **Controllers:** reciben las solicitudes HTTP, aplican los atributos de autorización, leen el usuario autenticado desde el token y devuelven respuestas.
- **Services:** contienen la lógica de negocio, las validaciones, el filtro por dueño de los tickets, la emisión y rotación de tokens y la coordinación de operaciones.
- **Repository:** encapsula las consultas y operaciones de persistencia asíncronas sobre las entidades.
- **Data:** contiene `AppDbContext`, que representa la sesión de trabajo de Entity Framework Core con la base de datos.
- **Models:** representan las entidades `Cliente`, `Pelicula`, `Ticket` y `RefreshToken`.
- **DTOs:** definen los datos que recibe la API y las estructuras de respuesta.
- **Exceptions:** contiene las excepciones personalizadas.
- **Middleware:** centraliza el tratamiento de errores y el formato de las respuestas 401/403.
- **Migrations:** contiene el historial de cambios de la estructura de la base de datos.
- **Program.cs:** configura SQLite, Identity, JWT (incluidos sus eventos 401/403), inyección de dependencias, migraciones y middleware.

# Flujo general de una solicitud

```text
Cliente HTTP / Postman
        |
        v
Autenticación JWT y autorización por roles
        |
        v
Controller
        |
        v
Service (reglas de negocio)
        |
        v
Repository (consultas y operaciones)
        |
        v
AppDbContext / Entity Framework Core
        |
        v
Base de datos SQLite
```

# Autenticación — `/api/auth`

| Método | Endpoint | Descripción | Acceso |
| POST | `/api/auth/registro` | Registrar un usuario nuevo y su cliente | Público |
| POST | `/api/auth/login` | Iniciar sesión y obtener JWT y refresh token | Público |
| POST | `/api/auth/refresh` | Renovar el JWT con el refresh token | Público (requiere refresh token) |
| POST | `/api/auth/logout` | Revocar el refresh token | Público (requiere refresh token) |
| GET | `/api/auth/yo` | Consultar los datos del usuario autenticado | Requiere token |

**Ejemplo de registro:**

```http
POST /api/auth/registro
Content-Type: application/json
```

```json
{
  "correo": "usuario@correo.com",
  "clave": "usuario123",
  "nombre": "Usuario Prueba",
  "dni": "45678901",
  "telefono": "987654321"
}
```

La respuesta (201) incluye `id`, `correo` y el `clienteId` creado para el usuario. El DNI debe tener 8 dígitos y no puede repetirse (409).

**Ejemplo de inicio de sesión:**

```http
POST /api/auth/login
Content-Type: application/json
```

```json
{
  "correo": "usuario@correo.com",
  "clave": "usuario123"
}
```

La respuesta del login contiene:

```json
{
  "token": "<access token JWT>",
  "expira": "<fecha de expiración del JWT>",
  "refreshToken": "<refresh token>",
  "refreshExpira": "<fecha de expiración del refresh token>"
}
```

Para consumir rutas protegidas, enviar el token en el encabezado:

```http
Authorization: Bearer <token>
```

**Renovar el token (refresh):**

```http
POST /api/auth/refresh
Content-Type: application/json
```

```json
{
  "refreshToken": "<refresh token>"
}
```

Devuelve un nuevo par `token` / `refreshToken` con el mismo formato del login. El refresh token usado queda revocado; si se vuelve a usar, responde 401.

**Cerrar sesión (logout):**

```http
POST /api/auth/logout
Content-Type: application/json
```

```json
{
  "refreshToken": "<refresh token>"
}
```

Responde 204 y el refresh token deja de servir.

**Consultar el usuario autenticado:**

```http
GET /api/auth/yo
Authorization: Bearer <token>
```

# Tickets — `/api/tickets`

El controlador de tickets requiere autenticación. Los permisos se restringen según el rol:

| Método | Endpoint | Descripción | Rol permitido |

| GET | `/api/tickets` | Obtener tickets (`admin`: todos; `usuario`: solo los suyos) | `admin`, `usuario` |
| GET | `/api/tickets/{id}` | Obtener un ticket por ID (`usuario`: un ticket ajeno responde 404) | `admin`, `usuario` |
| GET | `/api/tickets/{id}/ticketscliente` | Listar tickets de un cliente (`usuario`: solo su propio cliente) | `admin`, `usuario` |
| POST | `/api/tickets` | Registrar un ticket | `admin` |
| PUT | `/api/tickets/{id}` | Actualizar un ticket | `admin` |
| DELETE | `/api/tickets/{id}` | Eliminar un ticket | `admin` |

**Ejemplo de creación de ticket:**

```http
POST /api/tickets
Content-Type: application/json
Authorization: Bearer <token-admin>
```

```json
{
  "clienteId": 1,
  "peliculaId": 1,
  "fechaFuncion": "2026-11-25T19:30:00",
  "sala": "Sala 1",
  "asiento": "F7",
  "precio": 20.00
}
```

Los IDs deben corresponder a clientes y películas existentes. El asiento debe estar disponible para la misma película, fecha de función y sala.

# Validaciones y reglas de negocio

El DTO `TicketRequestDto` aplica las siguientes validaciones:

- `ClienteId`: debe ser mayor que cero.
- `PeliculaId`: debe ser mayor que cero.
- `FechaFuncion`: es obligatoria.
- `Sala`: debe tener entre 3 y 20 caracteres.
- `Asiento`: debe respetar el formato de una fila de A a L y un número del 1 al 20. Ejemplo: `F7`.
- `Precio`: debe estar entre S/ 5 y S/ 50.

El DTO `RegistroRequestDto` aplica:

- `Correo`: obligatorio y con formato válido.
- `Clave`: entre 6 y 50 caracteres.
- `Nombre`: obligatorio.
- `Dni`: obligatorio, de 8 dígitos.
- `Telefono`: opcional.

Además, `TicketService` comprueba:

- Que el cliente exista.
- Que la película exista.
- Que no exista otro ticket activo con la misma película, fecha, sala y asiento (consulta directa en la base de datos con `AnyAsync`).
- Que el ticket consultado exista antes de actualizarlo o eliminarlo.
- Que un usuario con rol `usuario` solo acceda a sus propios tickets.

# Base de datos y migraciones

La cadena de conexión se configura en `appsettings.json` mediante la clave `ConnectionStrings:Conexion`. El proyecto utiliza SQLite y el archivo de base de datos configurado actualmente se llama `AppDb.db`.

# Requisitos

- SDK de .NET 10.
- Visual Studio o Visual Studio Code.
- Acceso a una terminal.
- Postman para probar los endpoints.

# Descargar y preparar el proyecto

1. Clonar o descargar el repositorio desde GitHub.
2. Extraer el ZIP si se descargó como archivo comprimido.
3. Abrir una terminal en la carpeta `API_CINE`, donde se encuentra `API_CINE.csproj`.

# Restaurar dependencias

```bash
dotnet restore
```

# Restaurar las herramientas locales de .NET

El proyecto incluye `dotnet-tools.json` con la herramienta `dotnet-ef`.

```bash
dotnet tool restore
```

# Aplicar migraciones manualmente (opcional)

```bash
dotnet ef database update
```

También se puede revisar el historial con:

```bash
dotnet ef migrations list
```

# Compilar el proyecto

```bash
dotnet build
```

# Ejecutar la API

```bash
dotnet run
```

Durante el inicio, la aplicación ejecuta `Database.Migrate()` y comprueba que existan los roles `admin` y `usuario`. También crea el administrador de prueba si no existe.

La terminal mostrará las direcciones locales en las que se ejecuta la aplicación. Utilizar la dirección correspondiente para enviar solicitudes desde Postman.

**Nota sobre la base de datos:** `AppDb.db` contiene datos locales de SQLite. La carpeta `Migrations/` debe conservarse en el repositorio; el archivo de base de datos local no debe utilizarse como sustituto de las migraciones.

# Configuración de seguridad para ejecución local

La configuración JWT se encuentra bajo la sección `Jwt` de `appsettings.json`:

- `Clave`: clave utilizada para firmar y validar tokens.
- `Emisor`: emisor esperado del token.
- `Audiencia`: audiencia esperada.
- `MinutosExpiracion`: duración del access token (15 minutos).
- `DiasRefreshToken`: duración del refresh token (7 días).

La clave incluida en la configuración de desarrollo no debe reutilizarse en producción. Para otros entornos, configurar una clave secreta propia mediante variables de entorno o un gestor de secretos. En .NET, la variable correspondiente a `Jwt:Clave` puede definirse como `Jwt__Clave`.

Las credenciales del administrador de prueba también deben cambiarse o retirarse antes de desplegar la aplicación.

# Pruebas con Postman

El proyecto incluye una colección de Postman:

`API_CINE/postman/CINE_API_DEFINITIVO.postman_collection.json`

La colección usa las variables `token` y `refreshToken` e incluye las siguientes solicitudes:

| Grupo | Solicitudes |
| Autenticación | `REGISTRO`, `LOGIN`, `LOGOUT`, `YO` |
| Tickets | `LISTAR-TICKETS`, `LISTAR-TICKET-ID`, `LISTAR-TICKETS-CLIENTE`, `CREAR-TICKET`, `ACTUALIZAR-TICKET`, `ELIMINAR-TICKET` |
| Casos negativos | `ERROR-TICKET-NO-EXISTE` (404), `CONFLICTO-ENCONTRADO` (409), `SOLI-INVALIDA` (400), `NO-AUTENTICADO` (401), `NO-AUTORIZADO` (403), `CREDENCIALES-INVALIDAS` (401), `TOKEN-REFRESH-INVALIDO` (401) |

Se recomienda probar el flujo en este orden:

1. Solicitar tickets sin token (401).
2. Iniciar sesión con el administrador de prueba (200) y con una clave incorrecta (401).
3. Registrar un usuario con nombre y DNI (201) e iniciar sesión con él (200).
4. Intentar crear un ticket con el usuario (403).
5. Crear un ticket con el administrador para el cliente del usuario (201).
6. Intentar vender el mismo asiento (409) y enviar datos inválidos (400).
7. Consultar los tickets con el usuario: solo debe ver el suyo (200) y un ticket ajeno responde 404.
8. Renovar el token con el refresh token (200) y reutilizar el refresh token anterior (401).
9. Eliminar el ticket de prueba (204) y consultarlo de nuevo (404).
10. Cerrar sesión (204) e intentar renovar con el refresh token revocado (401).

# Códigos HTTP utilizados

- `200 OK`: consulta, actualización o renovación de token exitosa.
- `201 Created`: recurso creado correctamente.
- `204 No Content`: eliminación o cierre de sesión exitoso.
- `400 Bad Request`: datos inválidos o regla de negocio incumplida.
- `401 Unauthorized`: falta autenticación, el token es inválido o expiró, las credenciales son incorrectas o el refresh token no es válido.
- `403 Forbidden`: el usuario está autenticado, pero no tiene el rol requerido.
- `404 Not Found`: recurso inexistente o ticket que pertenece a otro usuario.
- `409 Conflict`: conflicto de negocio, por ejemplo un asiento ya ocupado o un DNI ya registrado.
- `500 Internal Server Error`: error interno no previsto.
