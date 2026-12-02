# Propuesta Comercial y Presentación Ejecutiva — RealEstateApp

## Objetivos de la Plataforma

Ofrecer una solución integral para **firmas inmobiliarias, corredores independientes y propietarios** en República Dominicana que digitalice el portafolio, ordene el embudo de ventas y garantice integridad transaccional desde la captación hasta el cierre.

---

## Beneficios Clave para la Operación Inmobiliaria

```mermaid
graph TD
    A["Prospecto Interesado"] --> B["Búsqueda Paginada y Mapa Interactivo (Leaflet)"]
    B --> C["Simulador Hipotecario (RD$) y BuyAbility"]
    C --> D["Chat en Vivo por Propiedad (SignalR)"]
    D --> E["Oferta Económica / Contraoferta"]
    E --> F["Aceptación Atómica (Propiedad Vendida)"]
    F --> G["Rechazo en Cascada + Registro de Comisión"]
```

1. **Catálogo Moderno y Experiencia Interactiva:**
   - Fichas de inmuebles con soporte para hasta **15 fotografías**, enlace a Video Tours / Tour 360°, historial de cambios de precio y geolocalización sobre mapas interactivos (**Leaflet + OpenStreetMap**).
   - Búsqueda rápida paginada, comparador lado a lado y búsqueda en lenguaje natural guiada por reglas (`AiSearch`).
   - Experiencia 100% localizada a República Dominicana (**`RD$`** con conversión visual `DOP ↔ USD` y divisiones provinciales/municipales reales).

2. **Herramientas Financieras para Calificar Compradores:**
   - **Simulador Hipotecario Francés (`RD$`):** cálculo de cuota mensual, capital, intereses acumulados y tabla imprimible.
   - **Evaluación `BuyAbility`:** estimación automática de capacidad de endeudamiento y monto máximo sugerido de compra.

3. **Cierre Comercial Seguro y Control de Comisiones:**
   - **Cierre Atómico (`Unit of Work` + `RowVersion`):** al aceptar una oferta o contraoferta, el sistema cierra la propiedad, rechaza en cascada las propuestas competidoras y liquida la comisión del corredor en una sola transacción.
   - **CRM Kanban (`Lead Pipeline`):** seguimiento visual por etapas de cada prospecto captado.

4. **Gobernanza Multi-Rol y Verificación KYC:**
   - Portales diferenciados para **Administrador**, **Agente**, **Cliente**, **Propietario** (cupo de 2 publicaciones directas) y **Desarrollador**.
   - Control administrativo de activación de corredores, verificación documental KYC, reasignación masiva de carteras y auditoría de comisiones.

---

## Cuentas de Demostración Recomendadas

| Rol | Correo | Contraseña | Enfoque de la Demo |
| :--- | :--- | :--- | :--- |
| **Administrador** | `admin@realestate.com` | `Admin123!` | KPIs ejecutivos, verificación KYC, reasignación y comisiones. |
| **Agente** | `agent@realestate.com` | `Agent123!` | Publicación de portafolio, CRM Kanban, chat en vivo y cierre atómico. |
| **Cliente** | `client@realestate.com` | `Client123!` | Simulador en `RD$`, BuyAbility, mapa, citas y envío de ofertas. |
| **Propietario** | `owner@realestate.com` | `Owner123!` | Publicación directa patrimonial (máximo 2 propiedades). |

*(Detalle completo de las 10 cuentas iniciales en [GUIA_DEMO_Y_PRUEBAS.md](GUIA_DEMO_Y_PRUEBAS.md)).*
