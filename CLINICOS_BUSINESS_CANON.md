# CLINICOS_BUSINESS_CANON.md

## PROPÓSITO

Este documento representa la verdad oficial del modelo de negocio de ClinicOS.

Toda decisión técnica, comercial o funcional debe respetar este documento.

Si existe una contradicción entre código y este documento, prevalece este documento.

---

# PRINCIPIO FUNDAMENTAL

ClinicOS es un único sistema.

No existen múltiples productos funcionales.

No existen múltiples bases de código.

Existe un único núcleo funcional.

---

# MODOS DE LICENCIA

## COMMERCIAL

Modo productivo para clientes.

Requiere licencia válida.

Debe validar:

* Firma criptográfica
* HWID
* Vigencia
* Periodo de gracia

Su comportamiento se define mediante el archivo .key.

---

## DEVELOPER

Modo interno de desarrollo.

No requiere:

* Licencia
* HWID
* Vigencia

Tiene acceso total al sistema.

Todas las funciones están habilitadas.

---

## DEMO

Modo demostración.

No requiere:

* Licencia
* HWID
* Vigencia

Debe:

* Utilizar datos ficticios
* Operar en solo lectura
* Permitir navegación completa
* Impedir uso productivo

---

# ROLES

## ADMIN

Puede:

* Administrar sistema
* Gestionar usuarios
* Configurar parámetros
* Autorizar equipos

---

## USER

Opera dentro de los permisos asignados.

No posee privilegios administrativos.

---

# DEPLOYMENT

## LAN

Operación mediante red local.

---

## STANDALONE

Operación local en un único equipo.

---

# LICENCIA

La licencia no es únicamente una activación.

La licencia define cómo debe comportarse ClinicOS.

El software interpreta la licencia.

---

# EQUIPOS

Los límites de equipos son definidos por la licencia.

El administrador consume capacidad autorizada.

No puede exceder el máximo autorizado.

---

# REGLAS NO NEGOCIABLES

* Existe un único núcleo funcional.
* Existe un único ejecutable comercial.
* LAN no es un producto.
* STANDALONE no es un producto.
* ADMIN no es un producto.
* USER no es un producto.
* La licencia gobierna el comportamiento.
* La generación de licencias ocurre fuera de ClinicOS.
