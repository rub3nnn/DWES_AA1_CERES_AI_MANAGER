# Changelog

## [1.0.1] - 2026-12-08

### Documentación

- Evidencias de funcionamiento en la carpeta `evidencias/`.
- Sección de decisiones técnicas y uso crítico de la IA en el README.

## [1.0.0] - 2026-12-08

### Añadido

- API REST con CRUD de planes, usuarios, claves de API y modelos de IA, con búsquedas, filtros y ordenación.
- Consumos por usuario y por modelo, y uso del día frente al límite del plan.
- Pasarela `POST /v1/messages` compatible con la Messages API de Anthropic, con límite diario de tokens por usuario.
- Estadísticas: consumo por modelo, ranking de usuarios y uso por día.
- Documentación OpenAPI con Scalar y colección de Postman.
- Panel web en React para gestionar la aplicación y probar la pasarela.
- Docker: imagen de la API publicada en Docker Hub (`rub3nnn/ceres-api:1.0.0`), panel web servido con nginx y orquestación con Docker Compose.
