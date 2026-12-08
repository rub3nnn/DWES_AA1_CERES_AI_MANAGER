# Ceres AI Manager

**Actividad de Aprendizaje 1 · Desarrollo Web en Entorno Servidor**
Primera evaluación · Curso 2026-2027 · Fundación San Valero (SEAS)

**Alumno:** Rubén Morales · a29005@svalero.com

---

## Propósito

Ceres AI Manager es una pasarela de IA compatible con la Messages API de Anthropic, al estilo de OpenRouter. Sirve para dar acceso a modelos de IA a varios usuarios controlando cuánto gasta cada uno.

- Cada usuario tiene un plan con un límite diario de tokens.
- Cada usuario tiene sus propias claves `sk-ceres-…`. De cada clave solo se guarda su hash SHA-256.
- La pasarela reenvía las peticiones a Anthropic con la clave del servidor, registra el consumo (tokens, coste y duración) y responde con un 429 cuando el usuario agota su límite.

## Funcionalidades

- **API REST con CRUD** de planes, usuarios, claves de API y modelos de IA. Usa los códigos HTTP adecuados (200, 201, 204, 400, 401, 403, 404, 409, 429 y 502) y devuelve los errores en formato `ProblemDetails`.
- **Modelo de datos con 5 entidades relacionadas:** `Plan`, `User`, `ApiKey`, `AiModel` y `UsageRecord`. Tienen propiedades `string`, `int`, `decimal`, `bool` y `DateTime`, y validaciones de entrada.
- **Recursos relacionados, búsquedas, filtros y ordenación:** por ejemplo `/api/plans/{id}/users`, `/api/users/{id}/keys` o `/api/models/{id}/usage`. Se ordena con `sortBy` y `order`, y cada listado tiene sus propios filtros.
- **Estadísticas:** consumo agrupado por modelo, ranking de usuarios y totales por día.
- **Pasarela `POST /v1/messages`**, compatible con los SDK de Anthropic cambiando solo la URL base.
- **Panel web** en React, contenerizado con nginx, para gestionar todo lo anterior y probar la pasarela.
- **Documentación interactiva** con Scalar y una **colección de Postman** con tests.

## Estructura

```
.
├── backend/                 API REST · ASP.NET Core (.NET 10) + PostgreSQL (Npgsql)
│   ├── Controllers/         Rutas HTTP
│   ├── Services/            Reglas de negocio
│   ├── Repositories/        Acceso a datos (SQL)
│   ├── Gateway/             POST /v1/messages y proveedor de IA (Anthropic)
│   ├── Models/ Dtos/ Errors/
│   ├── db/init.sql          Esquema y datos de prueba
│   ├── Dockerfile           Imagen de la API
│   ├── .env.example         Variables secretas (copiar a backend/.env)
│   └── CeresAiManager.http  Peticiones de ejemplo
├── frontend/                Panel web · React + Vite + TypeScript (Dockerfile con nginx)
├── postman/                 Colección de Postman
└── docker-compose.yml       PostgreSQL + API + panel web
```

## Puertos

| Servicio | Puerto en el anfitrión |
|---|---|
| API | **9005** |
| PostgreSQL | **5009** |
| Panel web | **9006** |

## Ejecución con Docker Compose

Necesitas Docker y una clave de API de Anthropic.

1. Copia `backend/.env.example` a `backend/.env` y pon tu clave en `ANTHROPIC_API_KEY`. La clave no va dentro de la imagen: Compose la pasa al contenedor al arrancar.

2. Levanta la base de datos, la API y el panel web:

```bash
docker compose up -d
```

| Recurso | URL |
|---|---|
| Panel web | http://localhost:9006 |
| API | http://localhost:9005 |
| Documentación (Scalar) | http://localhost:9005/scalar |

El panel web se sirve con nginx, que reenvía `/api`, `/v1` y `/scalar` al contenedor de la API. Así el navegador solo habla con un origen.

La base de datos se crea y se llena con datos de prueba la primera vez, a partir de `backend/db/init.sql`. Para empezar de cero:

```bash
docker compose down -v
```

### Imagen en Docker Hub

La imagen de la API está publicada en Docker Hub como [`rub3nnn/ceres-api`](https://hub.docker.com/r/rub3nnn/ceres-api) (etiquetas `1.0.0` y `latest`). Compose la descarga del registro, así que la API no se compila en tu equipo. El panel web sí se construye la primera vez desde `frontend/Dockerfile`.

Para generar y publicar una versión nueva:

```bash
docker build -t rub3nnn/ceres-api:1.0.0 -t rub3nnn/ceres-api:latest ./backend
```

```bash
docker push rub3nnn/ceres-api:1.0.0 && docker push rub3nnn/ceres-api:latest
```

## Desarrollo en local (sin contenedor de la API)

Necesitas además el SDK de .NET 10 y Node 20 o superior.

```bash
docker compose up -d db
```

```bash
cd backend && set -a && . ./.env && set +a && dotnet run
```

```bash
cd frontend && npm install && npm run dev
```

| Servicio | URL |
|---|---|
| Panel web | http://localhost:5173 |
| API | http://localhost:5180 |
| Documentación (Scalar) | http://localhost:5180/scalar |

En desarrollo, Vite reenvía `/api`, `/v1` y `/scalar` al backend, así que el navegador solo habla con un origen y no hace falta CORS. Para apuntar el frontend a otra URL de la API, usa la variable `API_URL`, por ejemplo `API_URL=http://localhost:9005 npm run dev`.

En VS Code (*Run and Debug*), **Full stack** arranca la API (con breakpoints en C#) y Vite.

## Colección de Postman

Importa `postman/ceres-ai-manager.postman_collection.json` en Postman. Contiene 52 peticiones agrupadas por recurso, y cada una tiene tests que comprueban el código de estado.

La variable `baseUrl` apunta a `http://localhost:9005`. Se puede ejecutar entera con el *Runner*: las peticiones de creación guardan el id que usan las siguientes. Las dos peticiones de la pasarela que esperan un 200 llaman de verdad a Anthropic.

## Qué cubre el panel web

| Pantalla | Endpoints |
|---|---|
| Panel | `GET /api/stats/usage-by-model`, `GET /api/stats/top-users`, `GET /api/stats/daily-usage` |
| Playground | `POST /v1/messages` |
| Usuarios | `GET/POST /api/users`, `PUT/DELETE /api/users/{id}` |
| Ficha de usuario | `GET /api/users/{id}`, `GET /api/users/{id}/usage/today`, `GET/POST /api/users/{id}/keys`, `GET /api/users/{id}/usage` |
| Claves | `GET/PUT/DELETE /api/keys/{id}` |
| Planes y ficha de plan | `GET/POST /api/plans`, `GET/PUT/DELETE /api/plans/{id}`, `GET /api/plans/{id}/users` |
| Modelos y ficha de modelo | `GET/POST /api/models`, `GET/PUT/DELETE /api/models/{id}`, `GET /api/models/{id}/usage` |

## Claves de prueba

Están sembradas en `backend/db/init.sql`. El Playground las ofrece en un desplegable.

| Clave | Caso |
|---|---|
| `sk-ceres-demo-ana-0000000000000001` | Ana, plan Pro |
| `sk-ceres-demo-luis-000000000000002` | Luis, plan Básico |
| `sk-ceres-demo-marta-00000000000003` | Usuario inactivo → 403 |
| `sk-ceres-demo-pablo-00000000000004` | Límite diario agotado → 429 |
| `sk-ceres-demo-ana-revocada-0000005` | Clave revocada → 403 |
