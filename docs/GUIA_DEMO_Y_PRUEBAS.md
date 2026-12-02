# Guía de Demostración y Pruebas — RealEstateApp

Esta guía documenta las cuentas iniciales generadas por los sembradores del backend (`src/Infrastructure/RealEstateApp.Infrastructure.Persistence/Seeds/`) y los datos base disponibles para pruebas funcionales y de demostración.

> **Cuándo se crean los datos:** En entorno `Development` automáticamente al iniciar el WebApi, o en otros entornos cuando `SeedInitialData=true` (`SEED_INITIAL_DATA=true`). Si las tablas ya existen, los sembradores omiten duplicados.

---

## 1. Cuentas Iniciales Sembradas (`Seeds/`)

| Rol | Usuario | Correo Electrónico | Contraseña | Estado Inicial | Alcance de Demostración |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Admin** | `adminuser` | `admin@realestate.com` | `Admin123!` | Activa | Dashboard KPIs, gestión de agentes/usuarios, aprobación KYC, comisiones y catálogos. |
| **Admin** | `adminuser2` | `admin2@realestate.com` | `Admin123!` | Activa | Segunda cuenta administrativa para pruebas multi-admin. |
| **Agent** | `agentuser` | `agent@realestate.com` | `Agent123!` | Activa (KYC Aprobado) | Carlos Mendoza — publicar propiedades, aceptar ofertas (cierre atómico), pipeline Kanban, chat y citas. |
| **Agent** | `agentuser2` | `agent2@realestate.com` | `Agent123!` | Activa | Ana Gómez — segundo corredor para probar reasignación de propiedades y competencia de portafolio. |
| **Agent** | `agentuser3` | `agent3@realestate.com` | `Agent123!` | **Inactiva / Bloqueada** | Pedro Martínez — bloqueada con `LockoutEnd = MaxValue` para probar activación por `Admin`. |
| **Client** | `clientuser` | `client@realestate.com` | `Client123!` | Activa | Explorar catálogo, favoritos, búsquedas guardadas, ofertas, citas, chat y simulador hipotecario. |
| **Client** | `clientuser2` | `client2@realestate.com` | `Client123!` | Activa | Segundo comprador para probar competencia de ofertas y rechazo en cascada. |
| **Developer** | `developeruser` | `developer@realestate.com` | `Developer123!` | Activa | Portal técnico `/developer`, consulta de endpoints y CRUD de catálogos. |
| **Developer** | `developeruser2` | `dev2@realestate.com` | `Developer123!` | Activa | Segunda cuenta de desarrollador API. |
| **Owner** | `owneruser` | `owner@realestate.com` | `Owner123!` | Activa | Propietario directo con cuota máxima de 2 inmuebles publicados. |

*(En la pantalla `/login` existe un panel rápido de demostración con acceso de 1 clic para las cuentas principales).*

---

## 2. Inventario y Catálogos Sembrados

- **Territorio RD (`DefaultDominicanProvinces`):** 32 demarcaciones (Distrito Nacional + 31 provincias) con sus municipios.
- **Catálogos (`DefaultRealEstateData`):**
  - 5 tipos de propiedad (*Apartamento, Villa, Casa, Penthouse, Terreno*)
  - 3 tipos de venta (*Venta Directa, Alquiler, Alquiler Vacacional*)
  - 8 mejoras/amenidades (*Piscina, Planta Eléctrica, Jacuzzi, Gimnasio, Seguridad 24/7, Ascensor, Balcón con vista al mar, Parqueo techado*)
- **Planes de Suscripción (`DefaultSubscriptionPlans`):** 3 planes (*Starter/Gratuito*, *Profesional*, *Inmobiliaria Premium*).
- **Propiedades de ejemplo (4):**
  - `APT101` — Apartamento Moderno Bella Vista (Disponible, Destacada)
  - `VIL202` — Villa Exclusiva Punta Cana (Disponible, Destacada)
  - `CAS303` — Casa Familiar Arroyo Hondo (Disponible)
  - `PNT404` — Penthouse Vista al Mar Anacaona (Vendida)
- **Actividad transaccional inicial:** 6 imágenes, 2 favoritos, 2 ofertas (1 pendiente en `APT101`, 1 aceptada en `PNT404`), 3 mensajes de chat y 1 verificación KYC aprobada para `agent@realestate.com`.

---

## 3. Guión Rápido de Demostración

1. **Público (`/` y `/properties`):** Filtrado paginado, mapa interactivo (`/map`), comparación de propiedades (`/compare`) y simulador hipotecario en `RD$` (`/mortgage`).
2. **Comprador (`client@realestate.com`):** Agendar una visita, iniciar chat en tiempo real (`/hubs/chat`) y enviar una oferta sobre `APT101`.
3. **Agente (`agent@realestate.com`):** Responder en el chat en vivo, mover prospectos en el Kanban (`/agent/leads`) y aceptar una oferta para validar la transición atómica a vendida, rechazo en cascada y generación automática de comisión.
4. **Administrador (`admin@realestate.com`):** Revisar KPIs en `/admin`, activar a `agent3@realestate.com`, aprobar verificaciones KYC y revisar comisiones generadas.
5. **Propietario (`owner@realestate.com`):** Verificar la regla de tope de 2 propiedades al intentar publicar una tercera.

---

## 4. Comandos de Verificación Automatizada

```powershell
# Suite completa Backend (53 archivos / 496 ejecuciones xUnit)
dotnet test RealEstateApp.slnx

# Suite completa Frontend (13 archivos / 126 tests Vitest)
cd src/Presentation/RealEstateApp.ClientApp
npm run lint; npm run build; npm run test
```
