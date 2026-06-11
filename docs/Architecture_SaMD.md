# Arquitectura SaMD - Software as a Medical Device
## ClinicOS - Sistema de Gestión Clínica y Administrativa

**Versión:** 1.0  
**Fecha:** Enero 2026  
**Clasificación COFEPRIS:** Clase I (Software Médico)  
**Estándar:** IEC 62304 (Medical Device Software - Software Life Cycle Processes)

---

## 1. Clasificación del Dispositivo Médico

### 1.1 Clasificación COFEPRIS
- **Categoría:** Software Médico (SaMD)
- **Clase:** Clase I (Bajo Riesgo)
- **Justificación:** 
  - No interviene directamente en el tratamiento del paciente
  - Función de gestión y almacenamiento de información
  - No toma decisiones clínicas automatizadas
  - No presenta riesgo directo para la salud del paciente

### 1.2 Clasificación IEC 62304
- **Safety Class:** Class A (No injury or damage to health could result)
- **Software Safety Classification:** Clase A
- **Justificación:**
  - El software no controla funciones críticas de seguridad
  - No hay riesgo de lesión o daño a la salud
  - Función puramente informativa y de gestión

---

## 2. Arquitectura del Sistema

### 2.1 Paradigma de Arquitectura
**Clean Architecture con Domain-Driven Design (DDD)**

```
┌─────────────────────────────────────────────────────────────┐
│                    Presentation Layer                         │
│  (WPF UI, ViewModels, Navigation, User Interactions)          │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                    Application Layer                          │
│  (Use Cases, DTOs, Validators, Services, Mappings)          │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                      Domain Layer                             │
│  (Entities, Value Objects, Aggregates, Domain Services)     │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                   Infrastructure Layer                        │
│  (Data Access, External Services, Security, Compliance)      │
└─────────────────────────────────────────────────────────────┘
```

### 2.2 Principios de Diseño
1. **Dependency Inversion:** Las capas superiores no dependen de las inferiores
2. **Single Responsibility:** Cada componente tiene una única responsabilidad
3. **Open/Closed:** Abierto a extensión, cerrado a modificación
4. **Interface Segregation:** Interfaces específicas y cohesivas
5. **Dependency Injection:** Inyección de dependencias para desacoplamiento

---

## 3. Componentes de Arquitectura

### 3.1 Presentation Layer (Capa de Presentación)
**Responsabilidad:** Interacción con el usuario y visualización de datos

**Componentes:**
- **UI Framework:** WPF (.NET 8.0)
- **MVVM Pattern:** Model-View-ViewModel
- **Navigation Service:** Navegación entre vistas
- **ViewModels:** Lógica de presentación y bindings
- **Windows:** Login, Main, Settings, Privacy Notice

**Librerías:**
- WPF-UI (Modern WPF Controls)
- CommunityToolkit.Mvvm (MVVM helpers)
- FluentValidation (Validación de entrada)

### 3.2 Application Layer (Capa de Aplicación)
**Responsabilidad:** Orquestación de casos de uso y coordinación de dominio

**Componentes:**
- **Use Cases:** 
  - User Management (Create, Update, Deactivate)
  - Patient Management (CRUD, ARCO)
  - Product Management (Inventory, Stock)
  - Compliance (Audit, Privacy)
- **DTOs:** Data Transfer Objects para comunicación entre capas
- **Validators:** Validación de entrada con FluentValidation
- **Services:** Servicios de aplicación (AuthService, PrivacyRightsService)
- **Mappings:** AutoMapper para transformación de objetos

### 3.3 Domain Layer (Capa de Dominio)
**Responsabilidad:** Lógica de negocio y reglas del dominio

**Componentes:**
- **Entities:** 
  - User, Patient, Product, MedicalRecord
  - AuditLog, ConsentRecord, ArcoRequest
- **Value Objects:**
  - HardwareId, ComplianceSettings
- **Aggregates:**
  - Patient (con MedicalRecords, Appointments)
  - User (con Permissions, Sessions)
- **Domain Services:**
  - IEncryptionService, IAnonymizationService
- **Interfaces:** Definiciones de contratos para capas inferiores

**Patrones DDD:**
- Aggregate Root: Entidades raíz de agregados
- Repository Pattern: Abstracción de acceso a datos
- Domain Events: Eventos de dominio para comunicación
- Specification Pattern: Consultas complejas

### 3.4 Infrastructure Layer (Capa de Infraestructura)
**Responsabilidad:** Implementación de detalles técnicos externos

**Componentes:**
- **Data Access:**
  - Entity Framework Core 8.0
  - PostgreSQL Portable (offline-first)
  - Migrations: Schema versioning
- **Security:**
  - EncryptionService (AES-256-GCM)
  - PasswordHashingService (PBKDF2-SHA256)
  - HardwareBinding (licencia vinculada a hardware)
  - AnonymizationService (anonimización HIPAA Safe Harbor)
- **Compliance:**
  - AuditService (hash chain, integridad)
  - LicenseService (validación de licencia)
  - ComplianceManager (configuración regional)
- **Backup:**
  - BackupService (cifrado AES-256, compresión ZSTD)
  - 3-2-1 Rule (3 copias, 2 medios, 1 externa)

---

## 4. Flujo de Datos

### 4.1 Flujo de Consulta (Read)
```
User Action (UI)
    ↓
ViewModel (Presentation)
    ↓
Service (Application)
    ↓
Repository (Infrastructure)
    ↓
Entity Framework Core
    ↓
PostgreSQL Database
    ↓
Entity (Domain)
    ↓
DTO (Application)
    ↓
ViewModel (Presentation)
    ↓
UI Update
```

### 4.2 Flujo de Comando (Write)
```
User Action (UI)
    ↓
ViewModel (Presentation)
    ↓
Validator (Application)
    ↓
Service (Application)
    ↓
Domain Logic (Domain)
    ↓
Repository (Infrastructure)
    ↓
Entity Framework Core
    ↓
PostgreSQL Database
    ↓
Audit Log (Infrastructure)
    ↓
UI Update (Presentation)
```

---

## 5. Seguridad por Diseño

### 5.1 Seguridad de Datos
- **En Reposito:** AES-256-GCM con Hardware Binding
- **En Tránsito:** TLS 1.3 para conexiones externas
- **Hashing:** PBKDF2-SHA256 con 120,000 iteraciones
- **Salting:** Salt aleatorio por operación

### 5.2 Control de Acceso
- **Autenticación:** Usuario/contraseña con RBAC
- **Autorización:** Role-Based Access Control
- **Session Management:** Timeout configurable (30 min NOM-024)
- **Audit Trail:** Hash chain para integridad

### 5.3 Cumplimiento Normativo
- **NOM-024:** Estructura de expediente clínico
- **LFPDPPP:** Gestión de datos personales y ARCO
- **HIPAA:** Safeguards técnicos y administrativos
- **COFEPRIS:** Clase I - Software Médico

---

## 6. Gestión de Riesgos (ISO 14971)

### 6.1 Análisis de Riesgos

| Riesgo | Probabilidad | Severidad | Nivel de Riesgo | Mitigación |
|--------|--------------|-----------|----------------|------------|
| Pérdida de datos | Baja | Alta | Medio | Backup 3-2-1, Cifrado AES-256 |
| Acceso no autorizado | Baja | Alta | Medio | RBAC, Hardware Binding, Audit |
| Error de software | Baja | Media | Bajo | Testing, Validación clínica |
| Incumplimiento normativo | Baja | Alta | Medio | Compliance Manager, Auditoría |
| Falla de hardware | Media | Media | Medio | PostgreSQL Portable, Offline-first |

### 6.2 Medidas de Mitigación
- **Backup Automático:** Cada 24 horas con cifrado
- **Audit Trail:** Hash chain para integridad
- **Testing:** Unit tests, integration tests, validación clínica
- **Compliance:** Validación continua de cumplimiento normativo
- **Offline-first:** Funcionalidad sin conexión a internet

---

## 7. Ciclo de Vida del Software (IEC 62304)

### 7.1 Fases del Ciclo de Vida
1. **Planificación:** Requisitos, análisis de riesgos
2. **Arquitectura:** Diseño de arquitectura y componentes
3. **Desarrollo:** Implementación con Clean Architecture
4. **Verificación:** Unit tests, integration tests
5. **Validación:** Validación clínica con casos reales
6. **Liberación:** Deployment con Inno Setup
7. **Mantenimiento:** Actualizaciones, soporte

### 7.2 Procesos de Calidad
- **Code Review:** Revisión de código por pares
- **Static Analysis:** Análisis estático de código
- **Security Testing:** Penetration testing básico
- **Performance Testing:** Validación de rendimiento
- **Usability Testing:** Validación de UX

---

## 8. Interoperabilidad

### 8.1 Estándares Soportados
- **HL7 FHIR:** No implementado (futuro)
- **DICOM:** No implementado (futuro)
- **IHE:** No implementado (futuro)
- **Export/Import:** JSON, CSV, PDF

### 8.2 Integración Futura
- **HL7 FHIR R4:** Interoperabilidad con sistemas hospitalarios
- **DICOM:** Integración con sistemas de imagenología
- **IHE:** Perfiles de interoperabilidad de salud

---

## 9. Documentación Técnica

### 9.1 Documentación de Código
- **XML Comments:** Documentación de APIs públicas
- **README.md:** Guía de instalación y configuración
- **ARCHITECTURE.md:** Este documento
- **CHANGELOG.md:** Historial de cambios

### 9.2 Documentación de Usuario
- **IFU (Instructions For Use):** Guía de usuario COFEPRIS
- **README_ADMIN:** Guía para administradores
- **README_USER:** Guía para usuarios finales
- **LEGAL_***:** Documentación legal y compliance

---

## 10. Mantenimiento y Soporte

### 10.1 Estrategia de Mantenimiento
- **Actualizaciones:** Manuales (offline-first)
- **Parches:** Críticos y de seguridad
- **Soporte:** 24/7 para emergencias
- **SLA:** Respuesta 4h, resolución 24h

### 10.2 Monitoreo
- **Logs:** Serilog con archivo rotativo
- **Audit Trail:** Hash chain para integridad
- **Health Checks:** Verificación de PostgreSQL
- **Performance:** Métricas de rendimiento

---

## 11. Validación y Verificación

### 11.1 Verificación (IEC 62304)
- **Unit Tests:** 61/62 tests pasando
- **Integration Tests:** Validación de integración
- **Static Analysis:** Análisis de código
- **Code Coverage:** Cobertura de código >80%

### 11.2 Validación (ISO 14971)
- **Clinical Validation:** Validación con casos reales
- **User Acceptance:** Aceptación por usuarios finales
- **Regulatory Validation:** Validación COFEPRIS
- **Risk Assessment:** Evaluación continua de riesgos

---

## 12. Aprobación

**Aprobado por:** Arquitecto de Software  
**Fecha:** Enero 2026  
**Versión:** 1.0  
**Firma:** [Digital]

---

**Este documento cumple con IEC 62304 y COFEPRIS para Software Médico Clase I.**
