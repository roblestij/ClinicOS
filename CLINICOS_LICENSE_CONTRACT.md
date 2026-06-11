# CLINICOS_LICENSE_CONTRACT.md

## OBJETIVO

Definir el contrato que ClinicOS debe interpretar.

El software NO debe conocer cómo se genera una licencia.

El software únicamente debe interpretar este contrato.

---

# ESTRUCTURA

license_mode
role
deployment
tier
max_nodes
issued_at
expires_at
grace_days
hwid
version
signature

---

# LICENSE_MODE

Valores permitidos:

COMMERCIAL
DEMO
DEVELOPER

---

# ROLE

Valores permitidos:

ADMIN
USER

---

# DEPLOYMENT

Valores permitidos:

LAN
STANDALONE

---

# TIER

Valores permitidos:

LEVEL_1
LEVEL_2
LEVEL_3
LEVEL_4

---

# MAX_NODES

Cantidad máxima de equipos autorizados.

Debe prevalecer sobre cualquier interpretación secundaria.

---

# EXPIRES_AT

Fecha de expiración.

---

# GRACE_DAYS

Periodo de gracia posterior al vencimiento.

---

# HWID

Identificador autorizado para operación.

---

# SIGNATURE

Firma criptográfica obligatoria.

Debe validarse antes de confiar en cualquier dato de licencia.

---

# COMPORTAMIENTO

COMMERCIAL:

* Validar todo.

DEVELOPER:

* Ignorar validaciones.
* Habilitar todas las funciones.

DEMO:

* Ignorar validaciones.
* Activar solo lectura.
* Utilizar dataset ficticio.
