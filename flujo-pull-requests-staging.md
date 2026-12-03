# Regla de Ingeniería: Flujo de Pull Requests y Blindaje de Producción

> **VELMAR TECHNOLOGY SRL — División de Ingeniería de Software**  
> **Líder Fundador:** Victor J. Maldonado  
> **Gerente de Desarrollo Tecnológico:** Estiven A. Polanco  
> **Desarrollador Tecnológico:** Angel Luis Rosario  
> **Estado:** Obligatorio en todos los frentes de trabajo de MITEFREE.

---

## 🛑 MANDATO SUPREMO: NUNCA COMITEAR O PUSHEAR DIRECTO A `main`

Dado que MITEFREE se encuentra certificado para producción, la rama `main` está blindada. Todo cambio futuro (features, fixes, refactorizaciones o mejoras) debe realizarse bajo el siguiente flujo:

### 🛠️ CÓMO TRABAJAR EN LOS PRÓXIMOS CAMBIOS:

1. **Crear una rama desde `staging`:**
   ```bash
   git checkout staging
   git pull origin staging
   git checkout -b feature/nombre-de-la-mejora
   ```

2. **Validar y comitear:**
   ```bash
   bun run type-check
   bun run test:unit
   ```

3. **Subir y abrir PR:**
   ```bash
   git push -u origin feature/nombre-de-la-mejora
   ```
   *GitHub mostrará automáticamente el botón para abrir la Pull Request hacia `staging` usando la plantilla corporativa (`.github/pull_request_template.md`).*

---

### 🛡️ QUALITY GATES OBLIGATORIOS ANTES DE MERGEAR LA PR:
- [x] `bun run type-check`: 0 errores en todos los paquetes.
- [x] `bun run test`: 100% pruebas pasando sin regresiones.
- [x] Protocolo ALPHA respetado (plan documentado antes de ejecutar tareas multi-archivo).
- [x] Protocolo DELTA de seguridad verificado.
