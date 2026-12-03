## 🎯 VELMAR TECHNOLOGY SRL — Pull Request de Ingeniería

> **Organización:** VELMAR TECHNOLOGY SRL — División de Ingeniería de Software  
> **Líder Fundador:** Victor J. Maldonado  
> **Gerente de Desarrollo Tecnológico:** Estiven A. Polanco  
> **Desarrollador Tecnológico:** Angel Luis Rosario  
> **Estándar:** Nivel Premio Turing · Zero-Mocks · Clean Architecture · DDD  

---

### 📌 1. Descripción del Cambio
<!-- Explica de forma concisa qué problema resuelve esta PR y cuál es la solución implementada -->

### 🏷️ 2. Tipo de Cambio
- [ ] 🚀 **Feature (`feat`):** Nueva funcionalidad de negocio.
- [ ] 🐛 **Fix (`fix`):** Corrección de bug o fallo de lógica.
- [ ] ♻️ **Refactor (`refactor`):** Mejora de diseño o modularización sin alterar comportamiento.
- [ ] ⚡ **Performance (`perf`):** Optimización de latencia, queries de BD o tamaño de bundle.
- [ ] 🛡️ **Security (`sec`):** Reforzamiento de autenticación, validación o sanitización.
- [ ] 📝 **Docs (`docs`):** Documentación técnica, diagramas o guías de despliegue.

---

### 🏛️ 3. Capas del Sistema Afectadas (Protocolo BETA)
- [ ] 🟢 **`Domain`:** Entidades puras, Value Objects, contratos de repositorio (cero deps externas).
- [ ] 🔵 **`Application`:** Casos de uso, DTOs, interfaces de servicios y eventos.
- [ ] 🟡 **`Infrastructure`:** Drizzle ORM, Neon PostgreSQL, Cloudflare R2, Resend API.
- [ ] 🟣 **`WebAPI / Controllers`:** Endpoints NestJS, guards, pipes, OpenAPI / Scalar.
- [ ] 📱 **`PWA Client` (`apps/pwa-client`):** Flujo de cotización, catálogo, resiliencia offline.
- [ ] 💻 **`Admin Portal` (`apps/admin-portal`):** Kanban de citas, configuración financiera, facturas NCF.

---

### 🧪 4. Quality Gates & Certificación de Pruebas (Protocolo ZETA)
- [ ] **Tests Unitarios:** Todas las pruebas pasan al 100% (`bun run test` / `bun run test:unit`).
- [ ] **Tipado Estricto:** `bun run type-check` finaliza con **0 errores** en todos los paquetes.
- [ ] **Linter & Formato:** `bun run lint` sin advertencias ni violaciones de estilo.
- [ ] **Zero Mocks en Runtime:** No se utilizan datos simulados o mocks en producción.
- [ ] **Test en Caliente en Vivo (MANDATORIO):** Conectividad Cloud y Smoke Test certificados (`bun run verify:infra` y `bun run scripts/smoke-e2e.ts`).

---

### 🛡️ 5. Checklist de Seguridad Inline (Protocolo DELTA)
- [ ] **Validación en Servidor:** Todos los inputs externos están validados estrictamente con Zod/Pipes.
- [ ] **Queries Parametrizadas:** Cero interpolación o concatenación de cadenas SQL en Drizzle.
- [ ] **Presigned URLs:** Expiración estricta de subidas a Cloudflare R2 ≤ 15 minutos (900s).
- [ ] **Principio de Privilegio Mínimo:** Control de roles estricto y sin exposición de datos confidenciales.
- [ ] **Manejo de Errores Honesto:** Sin ocultamiento silencioso de excepciones; respuestas bajo RFC 7807.

---

### 📸 6. Evidencia de Verificación
<!-- Pega aquí logs de terminal de 'verify:infra', outputs de tests o capturas de pantalla si aplica -->

---
*Aprobación requerida por el Lead Engineer antes del merge a `main`.*
