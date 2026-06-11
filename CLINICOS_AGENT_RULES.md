# CLINICOS_AGENT_RULES.md

## OBLIGATORIO

Todo agente debe leer:

1. CLINICOS_BUSINESS_CANON.md
2. CLINICOS_LICENSE_CONTRACT.md

antes de modificar cualquier línea de código.

---

# PROHIBIDO

* Crear productos paralelos.
* Duplicar módulos.
* Duplicar lógica de negocio.
* Crear ejecutables separados para LAN.
* Crear ejecutables separados para STANDALONE.
* Crear ejecutables separados para ADMIN.
* Crear ejecutables separados para USER.

---

# PERMITIDO

* Un único núcleo funcional.
* Un único motor de licencias.
* Comportamiento gobernado por licencia.

---

# ANTES DE MODIFICAR

Realizar:

1. Auditoría.
2. Análisis de impacto.
3. Verificación de dependencias.

---

# ANTES DE FINALIZAR

Obligatorio:

* Compilar Release.
* Ejecutar tests.
* Ejecutar interfaz real.
* Verificar apertura visual.
* Verificar logs.

No declarar éxito únicamente porque la compilación fue exitosa.

La aplicación debe ejecutarse realmente.

---

# CRITERIO DE CALIDAD

No aplicar parches temporales.

Toda corrección debe:

* Resolver causa raíz.
* Mantener arquitectura limpia.
* Respetar el modelo de negocio.
* Evitar deuda técnica.

---

# REGLA FINAL

Si existe una duda de interpretación:

NO asumir.

Consultar primero los documentos canónicos.
