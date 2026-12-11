<div align="center">

# SiteWatch

**Monitoreo de sitios web para agencias y freelancers.**
Uptime, velocidad, SSL, SEO y WordPress, con alertas, páginas de estado por cliente e informes escritos con IA.

[![CI](https://github.com/Victoria-Mondino/sitewatch/actions/workflows/ci.yml/badge.svg)](https://github.com/Victoria-Mondino/sitewatch/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![Next.js 14](https://img.shields.io/badge/Next.js-14-000000?logo=nextdotjs&logoColor=white)
![MySQL 8](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-compose-2496ED?logo=docker&logoColor=white)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

[**Ver demo en vivo →**](https://web-fawn-sigma-88.vercel.app) &nbsp;·&nbsp; [API](#endpoints-principales) &nbsp;·&nbsp; [Cómo correrlo](#cómo-correrlo)

<img src="docs/screenshots/dashboard.png" alt="Dashboard de SiteWatch: KPIs, gráfico de tiempo de respuesta, barra de uptime de 90 días y lista de sitios" width="100%">

</div>

---

## El problema

Una agencia mantiene decenas de sitios de clientes. Normalmente se entera de que uno está caído **cuando llama el cliente**. Los certificados SSL vencen sin aviso. Un plugin rompe el SEO y nadie lo nota. Y cuando el cliente pregunta "¿cómo anda mi web?", armar un informe lleva una tarde.

**SiteWatch** chequea cada sitio cada 1, 5 o 15 minutos, avisa por email, Slack o Discord apenas algo falla y le da a cada cliente su propia página de estado pública. Con un clic, además, genera un informe en lenguaje simple, listo para enviar.

## Funcionalidades

| | |
|---|---|
| 🟢 **Uptime y tiempo de respuesta** | Worker en segundo plano (.NET `BackgroundService`) con paralelismo acotado. Uptime de 24 h, 7 d y 30 d calculado en SQL con índices compuestos. |
| 🔒 **Certificado SSL** | Lee la fecha de vencimiento con un handshake TLS. Alerta cuando faltan menos de 15 días (como máximo una vez por día). |
| 🔎 **SEO básico, puntaje 0–100** | Title, meta description, H1, robots/noindex, canonical, imágenes sin `alt`, `lang` y viewport, con pesos por ítem. |
| 🧩 **Detección de WordPress** | Por meta generator, `/wp-content/`, `wp-json` o el header `Link`. Muestra la versión si está expuesta (y lo marca como riesgo). |
| 🚨 **Incidentes** | Se abren cuando el sitio se cae y se cierran cuando vuelve, con la duración calculada. |
| 📣 **Alertas** | Email (SMTP con MailKit) y webhook compatible con **Slack y Discord** en un mismo payload. Si un canal falla, el chequeo sigue igual. |
| ✨ **Informe con IA** | Claude (SDK oficial de Anthropic) u OpenAI, según qué API key haya. Sin key, o si la IA falla, se genera un informe **por reglas**: el botón nunca da error. |
| 🌐 **Página de estado por cliente** | `/status/[cliente]`, pública, estilo Statuspage, con la barra de 90 días y la línea de tiempo de incidentes. |
| 🏷️ **Badge embebible** | `Uptime 99.9%` en JS + jQuery: se pega en cualquier sitio con un `<script>`. |
| 🔐 **Auth JWT** | Un usuario admin con contraseña hasheada con BCrypt. |
| 🎭 **Modo demo** | `NEXT_PUBLIC_DEMO=true`: el frontend funciona solo con datos simulados deterministas, ideal para Vercel. |

## Capturas

| Ficha del sitio | Página de estado pública |
|---|---|
| <img src="docs/screenshots/site-detail.png" alt="Ficha de un sitio con KPIs, gráfico, barra de 90 días, checklist SEO e incidentes"> | <img src="docs/screenshots/status-page.png" alt="Página de estado pública de un cliente"> |

| Celular | Skeleton loaders |
|---|---|
| <img src="docs/screenshots/mobile.jpg" alt="Dashboard en un celular" width="280"> | <img src="docs/screenshots/loading.png" alt="Estado de carga con skeletons"> |

## Arquitectura

```mermaid
flowchart LR
    subgraph Cliente
        B[Navegador<br/>Dashboard Next.js]
        P[Status page pública<br/>/status/cliente]
        W[Sitio del cliente<br/>badge JS + jQuery]
    end

    subgraph API["ASP.NET Core 8 API"]
        C[Controllers + JWT<br/>Swagger]
        S[Servicios<br/>Sites · Stats · Reports]
        K[CheckWorker<br/>BackgroundService]
        R[CheckRunner<br/>HTTP · SSL · SEO · WP]
        I[IncidentService]
        A[AlertService]
    end

    DB[(MySQL 8<br/>EF Core)]
    T[Sitios monitoreados]
    AI[Claude / OpenAI]
    N[Email · Slack · Discord]

    B -- REST + JWT --> C
    P -- público --> C
    W -- /api/public/badge --> C
    C --> S --> DB
    K -- sitios pendientes --> R
    R -- GET + TLS --> T
    R --> I --> DB
    R --> A --> N
    S -- informe --> AI
```

**Estructura del repo**

```
api/                     Solución .NET 8
├── SiteWatch.Api            Controllers, JWT, Swagger, ProblemDetails
├── SiteWatch.Core           Entidades, DTOs, interfaces, analizador SEO, detector de WordPress
├── SiteWatch.Infrastructure EF Core + MySQL, migraciones, seed, worker, alertas, informes IA
└── SiteWatch.Tests          xUnit (SEO, incidentes, uptime, worker, informes, validaciones)
web/                     Next.js 14 (App Router) + TypeScript + Tailwind + Recharts + Vitest
widget/                  Badge embebible (JS + jQuery) y página de demo
docker-compose.yml       db + api + web
.github/workflows/ci.yml Build, tests y smoke test con Docker
```

### Decisiones técnicas

- **Consultas de uptime en SQL, no en memoria.** Todo se agrega con `GROUP BY` sobre el índice `(SiteId, CheckedAt)`. Con ~30.000 chequeos, el dashboard completo responde en ~60 ms.
- **Snapshot desnormalizado.** El sitio guarda su último estado (status, ms, SSL, SEO), así la lista no recorre el historial.
- **Un `DbContext` por chequeo.** El worker abre un scope de DI por sitio y procesa en paralelo con `Parallel.ForEachAsync` y `MaxDegreeOfParallelism`.
- **Las alertas salen después de guardar.** Si Slack tarda o falla, no bloquea ni revierte el chequeo.
- **Los proveedores de IA forman una cadena.** Anthropic → OpenAI → reglas, cada uno detrás de `IReportGenerator`. Con Claude, además, se activa el *fallback* del lado del servidor ante rechazos de política.
- **La misma lógica en los dos lados.** El informe por reglas existe en C# (API) y en TypeScript (modo demo), con las mismas reglas y los mismos textos.

## Stack

<p>
  <img src="https://skillicons.dev/icons?i=dotnet,cs,mysql,nextjs,react,ts,tailwind,jquery,docker,githubactions" alt="Stack" />
</p>

- **Backend:** ASP.NET Core 8 Web API, Entity Framework Core 8 (Pomelo MySQL), Swagger/OpenAPI, JWT Bearer, BCrypt, MailKit, AngleSharp, SDK oficial de Anthropic.
- **Base de datos:** MySQL 8 con migraciones de EF Core y datos de prueba (6 sitios públicos reales con 90 días de historial).
- **Frontend:** Next.js 14 (App Router), React 18, TypeScript, Tailwind CSS, Recharts, SWR y tipografía Geist.
- **Widget:** JavaScript + jQuery, sin build; jQuery se carga solo si la página no lo tiene.
- **DevOps:** Docker Compose (MySQL con healthcheck, imágenes multi-stage, usuarios sin root) y GitHub Actions.

## Cómo correrlo

### Con Docker (recomendado)

```bash
git clone https://github.com/Victoria-Mondino/sitewatch.git
cd sitewatch
cp .env.example .env        # opcional: todo tiene valores por defecto
docker compose up --build
```

| Servicio | URL |
|---|---|
| Dashboard | http://localhost:3000 (usuario `admin`, contraseña `admin123`) |
| API + Swagger | http://localhost:5080/swagger |
| MySQL | `localhost:3307` |

La API aplica las migraciones y carga los datos de prueba al arrancar. El worker empieza a chequear los sitios reales en menos de un minuto.

### Sin Docker

Requisitos: .NET 8 SDK, Node 20 y MySQL 8.

```bash
# API (http://localhost:5080)
cd api
ConnectionStrings__Default="Server=127.0.0.1;Database=sitewatch;User=root;Password=TU_PASSWORD;" \
  dotnet run --project SiteWatch.Api

# Frontend (http://localhost:3000)
cd web
npm install
npm run dev
```

### Solo el frontend (modo demo)

```bash
cd web
NEXT_PUBLIC_DEMO=true npm run dev
```

**Deploy en Vercel:** importá el repo y elegí `web` como *Root Directory*. Sin `NEXT_PUBLIC_API_URL` la app arranca sola en modo demo (sin login ni backend). Para conectarla a una API real, configurá `NEXT_PUBLIC_API_URL`.

### Variables de entorno

| Variable | Para qué |
|---|---|
| `ANTHROPIC_API_KEY` / `ANTHROPIC_MODEL` | Informes con Claude (por defecto `claude-opus-5-5`) |
| `OPENAI_API_KEY` / `OPENAI_MODEL` | Informes con OpenAI (se usa si no hay key de Anthropic) |
| `ALERT_WEBHOOK_URL` | Webhook entrante de Slack o Discord |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM`, `ALERT_EMAIL_TO` | Alertas por email |
| `ADMIN_USERNAME`, `ADMIN_PASSWORD`, `JWT_KEY` | Usuario admin y firma de los tokens (**cambialos en producción**) |
| `PUBLIC_API_URL`, `CORS_ORIGINS` | URL pública de la API y orígenes permitidos del dashboard |

Ver [`.env.example`](.env.example).

## Endpoints principales

Documentación interactiva completa en `/swagger`.

| Método | Ruta | Auth | Descripción |
|---|---|---|---|
| `POST` | `/api/auth/login` | — | Devuelve un JWT |
| `GET` | `/api/dashboard` | JWT | KPIs, serie de 24 h, uptime de 90 días e incidentes recientes |
| `GET` | `/api/sites` | JWT | Lista con uptime de 24 h/30 d, SSL, SEO y sparkline |
| `POST` | `/api/sites` | JWT | Crea un sitio (valida URL, intervalo 1/5/15 y etiquetas) |
| `GET` · `PUT` · `DELETE` | `/api/sites/{id}` | JWT | Detalle, edición y borrado |
| `POST` | `/api/sites/{id}/check` | JWT | Chequea en el momento |
| `GET` | `/api/sites/{id}/response-times?hours=24` | JWT | Buckets de 15 min (≤ 24 h) o de 1 h |
| `GET` | `/api/sites/{id}/uptime-daily?days=90` | JWT | Uptime por día |
| `GET` | `/api/sites/{id}/incidents` | JWT | Historial de incidentes |
| `POST` | `/api/sites/{id}/report` | JWT | Genera el informe para el cliente (IA o reglas) |
| `GET` | `/api/public/status/{cliente}` | — | Datos de la página de estado (cache de 30 s) |
| `GET` | `/api/public/badge/{id}` | — | Datos del badge (CORS abierto, cache de 60 s) |
| `GET` | `/health` | — | Healthcheck (incluye la base de datos) |

Los errores devuelven `ProblemDetails` (RFC 7807).

## Badge embebible

```html
<span class="sitewatch-badge" data-site="1"></span>
<script src="https://code.jquery.com/jquery-3.7.1.min.js"></script>
<script src="https://tu-dashboard.com/sitewatch-badge.js" data-api="https://tu-api.com"></script>
```

Opciones: `data-label`, `data-theme="light"`, `data-refresh="120"` y `data-demo="true"`. Ver [`widget/demo.html`](widget/demo.html).

## Tests

```bash
cd api && dotnet test      # 35 tests xUnit
cd web && npm test         # 16 tests Vitest
```

En CI corren los tests de backend y frontend, el lint, el typecheck y la build. Después se levanta el `docker compose` completo y se ejecuta un smoke test contra la API real.

## Roadmap

- [ ] Multiusuario con roles (agencia → equipo → cliente)
- [ ] Chequeos desde varias regiones y confirmación antes de abrir un incidente
- [ ] Core Web Vitals (Lighthouse/PageSpeed) en la ficha del sitio
- [ ] Ventanas de mantenimiento programadas
- [ ] Informe mensual automático por email, en PDF
- [ ] Retención y compactación del historial de chequeos
- [ ] Monitoreo de palabras clave ("la página contiene X")
- [ ] Notificaciones por Telegram y WhatsApp

## Licencia

MIT
