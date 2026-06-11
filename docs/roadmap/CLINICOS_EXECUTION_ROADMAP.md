# CLINICOS / SOFTWAREOS

# PLAN MAESTRO DE EJECUCIÓN POST-AUDITORÍA

**Fecha:** 2026-05-31
**Versión:** 1.0
**Basado en:** CLINICOS_COMPLIANCE_ARCHITECTURAL_AUDIT.md

---

# REGLA CRÍTICA

**PRESERVAR → CONSOLIDAR → EVOLUCIONAR**

NO reescribir.
NO destruir componentes certificados.
NO reemplazar arquitecturas funcionales.
NO reinventar módulos existentes.

---

# CONTEXTO DEL REPOSITORIO

**Estado Actual (Evidencia de Auditoría):**
- Clean Architecture: 4 capas (Domain, Application, Infrastructure, Presentation)
- Bounded Contexts: 12 identificados
- Entidades Clínicas: 11 (Patient, MedicalRecord, Appointment, ClinicalAmendment, EmergencyVisit, InpatientAdmission, LabOrder, LabResult, ImagingOrder, ImagingResult, MedicationInventory)
- Aggregate Roots: 4 (Patient, Appointment, MedicalRecord, ClinicalAmendment)
- Deployment Modes: 5 (SoftDev, Demo, Standalone, LAN, Unknown)
- Security: AES-256-GCM, RSA-2048, RBAC, Session Management, Hardware Binding, Privacy Shield, Backup/Restore
- Compliance: LFPDPPP completo, NOM-024 parcial, HIPAA parcial, NOM-004 no implementado, HITECH no implementado

**Alineación Global:** 72%

---

# FASE 1

## CORRECCIONES OBLIGATORIAS

### Objetivo
Corregir deuda técnica crítica, riesgos arquitectónicos, riesgos de seguridad y riesgos regulatorios.

### Ítems por Prioridad

#### 1.1 - CRÍTICO: Eliminar duplicación de DemoDataSeeder
- **Ubicación:** `src/Infrastructure/Data/DemoDataSeeder.cs` (2 archivos)
- **Evidencia:** A7, H1
- **Acción:** Consolidar en un único archivo
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Lógica de generación de datos demo
- **Consolidar:** Unificar en `src/Infrastructure/Data/Seeders/DemoDataSeeder.cs`

#### 1.2 - CRÍTICO: ModuleConfiguration como entidad con SpecialtyId
- **Ubicación:** `src/Core/Domain/Entities/ModuleConfiguration.cs`
- **Evidencia:** C4, H1
- **Acción:** Migrar SpecialtyId a metadata pura
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Entidad ModuleConfiguration
- **Evolucionar:** SpecialtyId → Metadata (JSON column)
- **Dependencia:** Fase 4 (Specialty Profile Architecture)

#### 1.3 - CRÍTICO: Disaster Recovery
- **Ubicación:** (NO existe)
- **Evidencia:** E13, H3, H5
- **Acción:** Implementar sistema de disaster recovery
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** `src/Infrastructure/Backup/DisasterRecoveryService.cs`
- **Preservar:** BackupService existente
- **Evolucionar:** Agregar capacidad de restore en ubicación alternativa

#### 1.4 - ALTA: Unificar tipos de encuentros clínicos
- **Ubicación:** `Appointment.cs`, `EmergencyVisit.cs`, `InpatientAdmission.cs`
- **Evidencia:** B4, H1
- **Acción:** Crear ClinicalEncounter aggregate root
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidades existentes
- **Evolucionar:** Crear ClinicalEncounter como aggregate root unificador
- **Dependencia:** Fase 3 (Clinical Encounter Engine)

#### 1.5 - ALTA: Unificar tipos de órdenes clínicas
- **Ubicación:** `LabOrder.cs`, `ImagingOrder.cs`
- **Evidencia:** B4, H1
- **Acción:** Crear ClinicalOrder aggregate root
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidades existentes
- **Evolucionar:** Crear ClinicalOrder como aggregate root unificador
- **Dependencia:** Fase 3 (Clinical Encounter Engine)

#### 1.6 - ALTA: NOM-004-SSA3
- **Ubicación:** (NO existe)
- **Evidencia:** F1, H4
- **Acción:** Implementar requisitos de NOM-004-SSA3
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** Entidades y servicios específicos de NOM-004
- **Dependencia:** Fase 7 (Compliance Consolidation)

#### 1.7 - ALTA: HITECH
- **Ubicación:** (NO existe)
- **Evidencia:** F6, H4
- **Acción:** Implementar requisitos de HITECH
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** Entidades y servicios específicos de HITECH
- **Dependencia:** Fase 7 (Compliance Consolidation)

#### 1.8 - MEDIA: Completar NOM-024-SSA3
- **Ubicación:** `AccessibilityValidator.cs`, `IClinicalSignatureService.cs`
- **Evidencia:** F2, H4
- **Acción:** Completar implementación de NOM-024-SSA3
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** AccessibilityValidator, IClinicalSignatureService
- **Evolucionar:** Agregar validaciones faltantes de NOM-024
- **Dependencia:** Fase 7 (Compliance Consolidation)

#### 1.9 - MEDIA: Completar HIPAA
- **Ubicación:** Múltiples archivos
- **Evidencia:** F5, H4
- **Acción:** Completar implementación de HIPAA
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación parcial existente
- **Evolucionar:** Agregar Business Associate Agreement, Breach Notification
- **Dependencia:** Fase 7 (Compliance Consolidation)

### Resumen Fase 1
- **Ítems:** 9
- **Quick Wins:** 1 (1.1)
- **Ítems Críticos:** 7
- **Ítems Medios:** 2
- **Estimación:** 6-8 semanas
- **Dependencias Externas:** Fase 3, Fase 4, Fase 7

---

# FASE 2

## CONSOLIDACIÓN

### Objetivo
Consolidar componentes sin romper compatibilidad.

### Componentes a Consolidar

#### 2.1 - Clinical Core
- **Ubicación:** `src/Core/Domain/Entities/` (entidades clínicas)
- **Evidencia:** B1-B6
- **Acción:** Organizar entidades clínicas en subcarpetas por bounded context
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Todas las entidades existentes
- **Consolidar:** Estructura de carpetas
- **Estructura propuesta:**
  ```
  src/Core/Domain/Entities/
  ├── Clinical/
  │   ├── Patient.cs
  │   ├── MedicalRecord.cs
  │   ├── Appointment.cs
  │   ├── ClinicalAmendment.cs
  │   ├── EmergencyVisit.cs
  │   └── InpatientAdmission.cs
  ├── Laboratory/
  │   ├── LabOrder.cs
  │   └── LabResult.cs
  ├── Imaging/
  │   ├── ImagingOrder.cs
  │   └── ImagingResult.cs
  └── Pharmacy/
      └── MedicationInventory.cs
  ```

#### 2.2 - Medical Records
- **Ubicación:** `src/Core/Domain/Entities/MedicalRecord.cs`, `src/Core/Domain/Entities/ClinicalAmendment.cs`
- **Evidencia:** B1, B2
- **Acción:** Consolidar servicios de medical records
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Entidades existentes
- **Consolidar:** Servicios de medical records en `src/Core/Application/Services/MedicalRecords/`

#### 2.3 - Consultations
- **Ubicación:** `Appointment.cs`, `EmergencyVisit.cs`
- **Evidencia:** B4
- **Acción:** Consolidar servicios de consultas
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Entidades existentes
- **Consolidar:** Servicios de consultas en `src/Core/Application/Services/Consultations/`
- **Dependencia:** Fase 3 (Clinical Encounter Engine)

#### 2.4 - Audit
- **Ubicación:** `src/Infrastructure/Services/ImmutableAuditService.cs`, `src/Infrastructure/Security/AuditService.cs`
- **Evidencia:** E5, E6
- **Acción:** Consolidar servicios de auditoría
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Servicios existentes
- **Consolidar:** Servicios de auditoría en `src/Infrastructure/Services/Audit/`

### Resumen Fase 2
- **Ítems:** 4
- **Quick Wins:** 3 (2.1, 2.2, 2.4)
- **Ítems Críticos:** 0
- **Ítems Medios:** 1 (2.3)
- **Estimación:** 2-3 semanas
- **Dependencias Externas:** Fase 3

---

# FASE 3

## CLINICAL ENCOUNTER ENGINE

### Objetivo
Determinar punto de partida real, entidades reutilizables, aggregate roots existentes y estrategia de migración.

### Punto de Partida Real

**Entidades Existentes (Evidencia B1-B6):**
- `Patient.cs` - Aggregate root existente
- `Appointment.cs` - Aggregate root existente
- `MedicalRecord.cs` - Aggregate root existente
- `ClinicalAmendment.cs` - Aggregate root existente
- `EmergencyVisit.cs` - Entidad existente
- `InpatientAdmission.cs` - Entidad existente

### Entidades Reutilizables

**Preservar:**
- `Patient.cs` - Mantener como aggregate root
- `MedicalRecord.cs` - Mantener como aggregate root
- `ClinicalAmendment.cs` - Mantener como aggregate root

**Evolucionar:**
- `Appointment.cs` - Migrar a ClinicalEncounter
- `EmergencyVisit.cs` - Migrar a ClinicalEncounter
- `InpatientAdmission.cs` - Migrar a ClinicalEncounter

### Estrategia de Migración

#### 3.1 - Crear ClinicalEncounter aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Clinical/ClinicalEncounter.cs`
- **Evidencia:** B5, B6, H1
- **Acción:** Crear ClinicalEncounter como aggregate root unificador
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** ClinicalEncounter aggregate root
- **Propiedades:**
  ```csharp
  public sealed class ClinicalEncounter : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid PatientId { get; set; }
      public EncounterType Type { get; set; } // Consultation, Emergency, Inpatient, Surgery
      public EncounterStatus Status { get; set; } // Scheduled, InProgress, Completed, Cancelled
      public DateTime ScheduledStartUtc { get; set; }
      public DateTime? ActualStartUtc { get; set; }
      public DateTime? ActualEndUtc { get; set; }
      public Guid? LocationId { get; set; } // Room, OR, Bed
      public Guid? AttendingStaffId { get; set; }
      // ... otras propiedades
  }
  ```
- **Enum EncounterType:**
  ```csharp
  public enum EncounterType
  {
      Consultation,
      Emergency,
      Inpatient,
      Surgery,
      Procedure
  }
  ```

#### 3.2 - Migrar Appointment a ClinicalEncounter
- **Ubicación:** `src/Core/Domain/Entities/Appointment.cs`
- **Evidencia:** B4, H1
- **Acción:** Migrar datos de Appointment a ClinicalEncounter
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad Appointment para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 3.1

#### 3.3 - Migrar EmergencyVisit a ClinicalEncounter
- **Ubicación:** `src/Core/Domain/Entities/EmergencyVisit.cs`
- **Evidencia:** B4, H1
- **Acción:** Migrar datos de EmergencyVisit a ClinicalEncounter
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad EmergencyVisit para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 3.1

#### 3.4 - Migrar InpatientAdmission a ClinicalEncounter
- **Ubicación:** `src/Core/Domain/Entities/InpatientAdmission.cs`
- **Evidencia:** B4, H1
- **Acción:** Migrar datos de InpatientAdmission a ClinicalEncounter
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad InpatientAdmission para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 3.1

#### 3.5 - Crear ClinicalOrder aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Clinical/ClinicalOrder.cs`
- **Evidencia:** B6, H2
- **Acción:** Crear ClinicalOrder como aggregate root unificador
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** ClinicalOrder aggregate root
- **Propiedades:**
  ```csharp
  public sealed class ClinicalOrder : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid EncounterId { get; set; }
      public OrderType Type { get; set; } // Lab, Imaging, Medication, Procedure
      public OrderStatus Status { get; set; } // Ordered, InProgress, Completed, Cancelled
      public DateTime OrderedAtUtc { get; set; }
      public Guid? OrderingStaffId { get; set; }
      // ... otras propiedades
  }
  ```
- **Enum OrderType:**
  ```csharp
  public enum OrderType
  {
      Laboratory,
      Imaging,
      Medication,
      Procedure,
      Supply
  }
  ```

#### 3.6 - Migrar LabOrder a ClinicalOrder
- **Ubicación:** `src/Core/Domain/Entities/LabOrder.cs`
- **Evidencia:** B4, H1
- **Acción:** Migrar datos de LabOrder a ClinicalOrder
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad LabOrder para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 3.5

#### 3.7 - Migrar ImagingOrder a ClinicalOrder
- **Ubicación:** `src/Core/Domain/Entities/ImagingOrder.cs`
- **Evidencia:** B4, H1
- **Acción:** Migrar datos de ImagingOrder a ClinicalOrder
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad ImagingOrder para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 3.5

### Resumen Fase 3
- **Ítems:** 7
- **Quick Wins:** 0
- **Ítems Críticos:** 7
- **Ítems Medios:** 0
- **Estimación:** 8-10 semanas
- **Dependencias Externas:** Ninguna (dependencia de Fase 1)

---

# FASE 4

## SPECIALTY PROFILE ARCHITECTURE

### Objetivo
Determinar qué puede migrarse a metadata, templates y configuración.

### Elementos Migrables a Metadata

#### 4.1 - SpecialtyId de ModuleConfiguration
- **Ubicación:** `src/Core/Domain/Entities/ModuleConfiguration.cs`
- **Evidencia:** C4, H1
- **Acción:** Migrar SpecialtyId a metadata pura (JSON column)
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Entidad ModuleConfiguration
- **Evolucionar:** SpecialtyId → Metadata (JSON column)
- **Implementación:**
  ```csharp
  public class ModuleConfiguration : AggregateRoot
  {
      // ... propiedades existentes
      public string? MetadataJson { get; set; } // JSON con specialty-specific config
  }
  ```

#### 4.2 - Specialty metadata
- **Ubicación:** `src/Core/Domain/Entities/Specialty.cs`
- **Evidencia:** C1, C2
- **Acción:** Agregar metadata JSON a Specialty
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Entidad Specialty
- **Evolucionar:** Agregar MetadataJson property
- **Implementación:**
  ```csharp
  public class Specialty : AggregateRoot
  {
      // ... propiedades existentes
      public string? MetadataJson { get; set; } // JSON con specialty-specific metadata
  }
  ```

### Elementos Migrables a Templates

#### 4.3 - Sistema de plantillas clínicas
- **Ubicación:** (NO existe)
- **Evidencia:** C3, H2
- **Acción:** Crear sistema de plantillas clínicas metadata-driven
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** ClinicalTemplate aggregate root
- **Implementación:**
  ```csharp
  public sealed class ClinicalTemplate : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public TemplateType Type { get; set; } // Consultation, Procedure, Surgery
      public Guid? SpecialtyId { get; set; }
      public string TemplateJson { get; set; } // JSON con estructura de template
      public bool IsActive { get; set; }
  }

  public enum TemplateType
  {
      Consultation,
      Procedure,
      Surgery,
      Discharge,
      Admission
  }
  ```
- **Ubicación:** `src/Core/Domain/Entities/Clinical/ClinicalTemplate.cs`

#### 4.4 - Sistema de formularios dinámicos
- **Ubicación:** (NO existe)
- **Evidencia:** C3, H2
- **Acción:** Crear sistema de formularios dinámicos metadata-driven
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** DynamicForm aggregate root
- **Implementación:**
  ```csharp
  public sealed class DynamicForm : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public Guid? TemplateId { get; set; }
      public string FormSchemaJson { get; set; } // JSON schema del formulario
      public bool IsActive { get; set; }
  }
  ```
- **Ubicación:** `src/Core/Domain/Entities/Clinical/DynamicForm.cs`

#### 4.5 - Sistema de widgets clínicos
- **Ubicación:** (NO existe)
- **Evidencia:** C3, H2
- **Acción:** Crear sistema de widgets clínicos metadata-driven
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** ClinicalWidget aggregate root
- **Implementación:**
  ```csharp
  public sealed class ClinicalWidget : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public WidgetType Type { get; set; } // Chart, Table, Form, Alert
      public string WidgetConfigJson { get; set; } // JSON con configuración del widget
      public bool IsActive { get; set; }
  }

  public enum WidgetType
  {
      Chart,
      Table,
      Form,
      Alert,
      Summary
  }
  ```
- **Ubicación:** `src/Core/Domain/Entities/Clinical/ClinicalWidget.cs`

### Elementos Migrables a Configuración

#### 4.6 - DoctorTitle metadata
- **Ubicación:** `src/Core/Domain/Entities/Specialty.cs` (DoctorTitle enum)
- **Evidencia:** C1, C2
- **Acción:** Migrar DoctorTitle a entidad con metadata
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Enum DoctorTitle para compatibilidad
- **Evolucionar:** Crear entidad DoctorTitle con metadata
- **Implementación:**
  ```csharp
  public sealed class DoctorTitle : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Title { get; set; }
      public Guid? SpecialtyId { get; set; }
      public string? MetadataJson { get; set; }
  }
  ```
- **Ubicación:** `src/Core/Domain/Entities/Clinical/DoctorTitle.cs`

### Resumen Fase 4
- **Ítems:** 6
- **Quick Wins:** 2 (4.2, 4.6)
- **Ítems Críticos:** 3 (4.3, 4.4, 4.5)
- **Ítems Medios:** 1 (4.1)
- **Estimación:** 6-8 semanas
- **Dependencias Externas:** Fase 1 (1.2)

---

# FASE 5

## UNIFIED CALENDAR ENGINE

### Objetivo
Diseñar hoja de ruta para soportar Appointments, Surgeries, Resource Reservations, Staff Scheduling y Room Scheduling utilizando un único motor de calendario.

### Estado Actual

**Entidades Existentes (Evidencia B1-B6):**
- `Appointment.cs` - Entidad existente
- `Appointment` tiene propiedades de calendario (ScheduledStartUtc, ScheduledEndUtc)

### Estrategia de Implementación

#### 5.1 - Crear UnifiedCalendar aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/UnifiedCalendar.cs`
- **Evidencia:** B1, Fase 6 (Surgical Suite)
- **Acción:** Crear UnifiedCalendar como aggregate root unificador
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** UnifiedCalendar aggregate root
- **Propiedades:**
  ```csharp
  public sealed class UnifiedCalendar : AggregateRoot
  {
      public Guid Id { get; set; }
      public CalendarItemType ItemType { get; set; } // Appointment, Surgery, Reservation, StaffSchedule, RoomSchedule
      public Guid ItemId { get; set; } // Reference to Appointment, SurgicalCase, etc.
      public DateTime StartUtc { get; set; }
      public DateTime EndUtc { get; set; }
      public Guid? ResourceId { get; set; } // Room, Equipment, Staff
      public Guid? LocationId { get; set; }
      public CalendarItemStatus Status { get; set; }
      public string? MetadataJson { get; set; }
  }

  public enum CalendarItemType
  {
      Appointment,
      Surgery,
      ResourceReservation,
      StaffSchedule,
      RoomSchedule
  }

  public enum CalendarItemStatus
  {
      Scheduled,
      Confirmed,
      InProgress,
      Completed,
      Cancelled
  }
  ```

#### 5.2 - Migrar Appointment a UnifiedCalendar
- **Ubicación:** `src/Core/Domain/Entities/Appointment.cs`
- **Evidencia:** B1, B4
- **Acción:** Migrar datos de Appointment a UnifiedCalendar
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Preservar:** Entidad Appointment para compatibilidad
- **Evolucionar:** Crear migración de datos
- **Dependencia:** 5.1

#### 5.3 - Crear Resource aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/Resource.cs`
- **Evidencia:** Fase 6 (Surgical Suite)
- **Acción:** Crear Resource aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** Resource aggregate root
- **Propiedades:**
  ```csharp
  public sealed class Resource : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public ResourceType Type { get; set; } // Room, Equipment, Staff
      public Guid? LocationId { get; set; }
      public bool IsActive { get; set; }
      public string? MetadataJson { get; set; }
  }

  public enum ResourceType
  {
      Room,
      Equipment,
      Staff
  }
  ```

#### 5.4 - Crear ResourceReservation aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/ResourceReservation.cs`
- **Evidencia:** Fase 6 (Surgical Suite)
- **Acción:** Crear ResourceReservation aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** ResourceReservation aggregate root
- **Propiedades:**
  ```csharp
  public sealed class ResourceReservation : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid ResourceId { get; set; }
      public DateTime StartUtc { get; set; }
      public DateTime EndUtc { get; set; }
      public ReservationStatus Status { get; set; }
      public string? Purpose { get; set; }
  }

  public enum ReservationStatus
  {
      Pending,
      Confirmed,
      InProgress,
      Completed,
      Cancelled
  }
  ```

#### 5.5 - Crear StaffSchedule aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/StaffSchedule.cs`
- **Evidencia:** Fase 6 (Surgical Suite)
- **Acción:** Crear StaffSchedule aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** StaffSchedule aggregate root
- **Propiedades:**
  ```csharp
  public sealed class StaffSchedule : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid StaffId { get; set; }
      public DateTime StartUtc { get; set; }
      public DateTime EndUtc { get; set; }
      public ScheduleType Type { get; set; } // Shift, OnCall, Surgery, Consultation
      public string? Notes { get; set; }
  }

  public enum ScheduleType
  {
      Shift,
      OnCall,
      Surgery,
      Consultation
  }
  ```

#### 5.6 - Crear RoomSchedule aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/RoomSchedule.cs`
- **Evidencia:** Fase 6 (Surgical Suite)
- **Acción:** Crear RoomSchedule aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** RoomSchedule aggregate root
- **Propiedades:**
  ```csharp
  public sealed class RoomSchedule : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid RoomId { get; set; }
      public DateTime StartUtc { get; set; }
      public DateTime EndUtc { get; set; }
      public RoomScheduleStatus Status { get; set; }
      public string? Purpose { get; set; }
  }

  public enum RoomScheduleStatus
  {
      Available,
      Occupied,
      Maintenance,
      Reserved
  }
  ```

### Resumen Fase 5
- **Ítems:** 6
- **Quick Wins:** 0
- **Ítems Críticos:** 2 (5.1, 5.2)
- **Ítems Medios:** 4 (5.3, 5.4, 5.5, 5.6)
- **Estimación:** 6-8 semanas
- **Dependencias Externas:** Fase 3 (3.1-3.4), Fase 6 (Surgical Suite)

---

# FASE 6

## SURGICAL SUITE

### Objetivo
Definir roadmap de implementación de Surgical Suite como bounded context real.

### Estado Actual

**Evidencia:** NO existe implementación de Surgical Suite

### Estrategia de Implementación

#### 6.1 - Crear SurgicalCase aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Surgical/SurgicalCase.cs`
- **Evidencia:** Requerimiento de usuario
- **Acción:** Crear SurgicalCase aggregate root
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** SurgicalCase aggregate root
- **Propiedades:**
  ```csharp
  public sealed class SurgicalCase : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid PatientId { get; set; }
      public Guid SurgeonId { get; set; }
      public Guid ProcedureId { get; set; }
      public SurgicalCaseStatus Status { get; set; }
      public SurgicalCasePriority Priority { get; set; }
      public DateTime ScheduledDateUtc { get; set; }
      public DateTime? ActualStartTimeUtc { get; set; }
      public DateTime? ActualEndTimeUtc { get; set; }
      public Guid? OperatingRoomId { get; set; }
      public string? Notes { get; set; }
  }

  public enum SurgicalCaseStatus
  {
      Scheduled,
      Confirmed,
      PreOp,
      InOR,
      Recovery,
      Discharged,
      Cancelled
  }

  public enum SurgicalCasePriority
  {
      Routine,
      Urgent,
      Emergency,
      Elective
  }
  ```

#### 6.2 - Crear SurgicalProcedure aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Surgical/SurgicalProcedure.cs`
- **Evidencia:** Requerimiento de usuario
- **Acción:** Crear SurgicalProcedure aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** SurgicalProcedure aggregate root
- **Propiedades:**
  ```csharp
  public sealed class SurgicalProcedure : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public string Description { get; set; }
      public int EstimatedDurationMinutes { get; set; }
      public bool IsActive { get; set; }
      public string? MetadataJson { get; set; }
  }
  ```

#### 6.3 - Crear OperatingRoom aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Surgical/OperatingRoom.cs`
- **Evidencia:** Requerimiento de usuario
- **Acción:** Crear OperatingRoom aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** OperatingRoom aggregate root
- **Propiedades:**
  ```csharp
  public sealed class OperatingRoom : AggregateRoot
  {
      public Guid Id { get; set; }
      public string Code { get; set; }
      public string Name { get; set; }
      public OperatingRoomStatus Status { get; set; }
      public bool IsActive { get; set; }
      public string? MetadataJson { get; set; }
  }

  public enum OperatingRoomStatus
  {
      Available,
      Occupied,
      Maintenance,
      Cleaning
  }
  ```

#### 6.4 - Crear SurgicalTeam aggregate root
- **Ubicación:** `src/Core/Domain/Entities/Surgical/SurgicalTeam.cs`
- **Evidencia:** Requerimiento de usuario
- **Acción:** Crear SurgicalTeam aggregate root
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** SurgicalTeam aggregate root
- **Propiedades:**
  ```csharp
  public sealed class SurgicalTeam : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid SurgicalCaseId { get; set; }
      public Guid StaffId { get; set; }
      public SurgicalTeamRole Role { get; set; }
      public DateTime? CheckInTimeUtc { get; set; }
      public DateTime? CheckOutTimeUtc { get; set; }
  }

  public enum SurgicalTeamRole
  {
      Surgeon,
      AssistantSurgeon,
      Anesthesiologist,
      ScrubNurse,
      CirculatingNurse,
      Other
  }
  ```

#### 6.5 - Integrar SurgicalCase con UnifiedCalendar
- **Ubicación:** `src/Core/Domain/Entities/Scheduling/UnifiedCalendar.cs`
- **Evidencia:** Fase 5 (Unified Calendar Engine)
- **Acción:** Agregar CalendarItemType.Surgery
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** UnifiedCalendar aggregate root
- **Evolucionar:** Agregar CalendarItemType.Surgery
- **Dependencia:** 5.1, 6.1

#### 6.6 - Crear SurgicalWorkflowService
- **Ubicación:** `src/Core/Application/Services/Surgical/SurgicalWorkflowService.cs`
- **Evidencia:** Requerimiento de usuario (Workflow Quirúrgico)
- **Acción:** Crear servicio de workflow quirúrgico
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** SurgicalWorkflowService
- **Workflow:**
  ```
  Programada → Confirmada → Preoperatorio → En quirófano → Recuperación → Alta
  ```
- **Implementación:**
  ```csharp
  public interface ISurgicalWorkflowService
  {
      Task<SurgicalCase> ScheduleAsync(Guid surgicalCaseId);
      Task<SurgicalCase> ConfirmAsync(Guid surgicalCaseId);
      Task<SurgicalCase> StartPreOpAsync(Guid surgicalCaseId);
      Task<SurgicalCase> StartSurgeryAsync(Guid surgicalCaseId);
      Task<SurgicalCase> StartRecoveryAsync(Guid surgicalCaseId);
      Task<SurgicalCase> DischargeAsync(Guid surgicalCaseId);
  }
  ```

#### 6.7 - Crear ReceptionVisibilityService
- **Ubicación:** `src/Core/Application/Services/Surgical/ReceptionVisibilityService.cs`
- **Evidencia:** Requerimiento de usuario (Recepción Visibility)
- **Acción:** Crear servicio de visibilidad para recepción
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Crear:** ReceptionVisibilityService
- **Funcionalidad:**
  - Verificar si el paciente tiene cirugía programada
  - Mostrar fecha, hora, quirófano, equipo asignado
  - Sin acceso al expediente clínico completo
- **Implementación:**
  ```csharp
  public interface IReceptionVisibilityService
  {
      Task<SurgicalCaseInfo?> GetScheduledSurgeryAsync(Guid patientId);
  }

  public class SurgicalCaseInfo
  {
      public DateTime ScheduledDateUtc { get; set; }
      public string OperatingRoom { get; set; }
      public string Surgeon { get; set; }
      public string Procedure { get; set; }
      public SurgicalCaseStatus Status { get; set; }
  }
  ```

### Resumen Fase 6
- **Ítems:** 7
- **Quick Wins:** 0
- **Ítems Críticos:** 3 (6.1, 6.6, 6.7)
- **Ítems Medios:** 4 (6.2, 6.3, 6.4, 6.5)
- **Estimación:** 8-10 semanas
- **Dependencias Externas:** Fase 5 (Unified Calendar Engine)

---

# FASE 7

## COMPLIANCE CONSOLIDATION

### Objetivo
Identificar brechas reales para NOM-004, NOM-024, LFPDPPP, Derechos ARCO, HIPAA y HITECH basándose únicamente en evidencia encontrada.

### Estado Actual (Evidencia F1-F6)

**LFPDPPP:** Completo (100%)
- ArcoRequest implementado
- ConsentRecord implementado
- PatientConsent implementado
- PrivacyNoticeAcceptance implementado
- IArcoRequestService implementado
- IPrivacyRightsService implementado
- IPatientConsentService implementado
- ComplianceManager implementado

**NOM-024:** Parcial (30%)
- AccessibilityValidator implementado
- IClinicalSignatureService implementado
- Menciones en UI

**HIPAA:** Parcial (50%)
- AES-256-GCM implementado
- SHA-256 implementado
- Consent management implementado
- ARCO rights implementado
- Audit logging implementado
- RBAC implementado
- Menciones en UI

**NOM-004:** No implementado (0%)

**HITECH:** No implementado (0%)

### Estrategia de Implementación

#### 7.1 - Completar NOM-024-SSA3
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F2, H4
- **Acción:** Completar implementación de NOM-024-SSA3
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** AccessibilityValidator, IClinicalSignatureService
- **Evolucionar:** Agregar validaciones faltantes
- **Brechas:**
  - Validación de contraste de colores (parcial)
  - Validación de tamaño de fuente (parcial)
  - Validación de navegación por teclado (parcial)
  - Validación de etiquetas ARIA (falta)
  - Validación de estructura semántica (falta)

#### 7.2 - Implementar NOM-004-SSA3
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F1, H4
- **Acción:** Implementar requisitos de NOM-004-SSA3
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** Entidades y servicios específicos de NOM-004
- **Requisitos principales:**
  - Expediente clínico electrónico (ECE)
  - Historia clínica
  - Notas médicas
  - Consentimientos informados
  - Hojas de registro
  - Reportes de laboratorio
  - Reportes de imagenología
  - Prescripciones médicas
- **Implementación:**
  ```csharp
  public sealed class Nom004Expediente : AggregateRoot
  {
      public Guid Id { get; set; }
      public Guid PatientId { get; set; }
      public string Folio { get; set; }
      public DateTime CreatedAtUtc { get; set; }
      public DateTime? UpdatedAtUtc { get; set; }
      public string? MetadataJson { get; set; }
  }
  ```

#### 7.3 - Completar HIPAA
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F5, H4
- **Acción:** Completar implementación de HIPAA
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación parcial existente
- **Evolucionar:** Agregar componentes faltantes
- **Brechas:**
  - Business Associate Agreement (BAA) (falta)
  - Breach Notification (falta)
  - Risk Assessment (parcial)
  - Security Rule (parcial)
  - Privacy Rule (parcial)
- **Implementación:**
  ```csharp
  public sealed class HipaaBaa : AggregateRoot
  {
      public Guid Id { get; set; }
      public string PartnerName { get; set; }
      public DateTime SignedAtUtc { get; set; }
      public DateTime ExpiresAtUtc { get; set; }
      public BaaStatus Status { get; set; }
  }

  public sealed class HipaaBreachNotification : AggregateRoot
  {
      public Guid Id { get; set; }
      public DateTime BreachDateUtc { get; set; }
      public DateTime DiscoveryDateUtc { get; set; }
      public int AffectedIndividuals { get; set; }
      public string Description { get; set; }
      public BreachStatus Status { get; set; }
  }
  ```

#### 7.4 - Implementar HITECH
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F6, H4
- **Acción:** Implementar requisitos de HITECH
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** Entidades y servicios específicos de HITECH
- **Requisitos principales:**
  - Meaningful Use (MU)
  - EHR Certification
  - Privacy and Security
  - Breach Notification
  - Enforcement
- **Implementación:**
  ```csharp
  public sealed class HitechMeaningfulUse : AggregateRoot
  {
      public Guid Id { get; set; }
      public string ReportingPeriod { get; set; }
      public DateTime StartDateUtc { get; set; }
      public DateTime EndDateUtc { get; set; }
      public MuStatus Status { get; set; }
      public string? MetadataJson { get; set; }
  }

  public sealed class HitechEhrCertification : AggregateRoot
  {
      public Guid Id { get; set; }
      public string CertificationId { get; set; }
      public string CertificationBody { get; set; }
      public DateTime CertifiedAtUtc { get; set; }
      public DateTime ExpiresAtUtc { get; set; }
      public CertificationStatus Status { get; set; }
  }
  ```

#### 7.5 - Consolidar LFPDPPP
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F3, F4
- **Acción:** Consolidar implementación de LFPDPPP
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Toda la implementación existente
- **Consolidar:** Organizar en carpetas específicas de compliance

#### 7.6 - Consolidar Derechos ARCO
- **Ubicación:** `src/Core/Domain/Entities/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F4
- **Acción:** Consolidar implementación de Derechos ARCO
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Toda la implementación existente
- **Consolidar:** Organizar en carpetas específicas de compliance

### Resumen Fase 7
- **Ítems:** 6
- **Quick Wins:** 2 (7.5, 7.6)
- **Ítems Críticos:** 2 (7.2, 7.4)
- **Ítems Medios:** 2 (7.1, 7.3)
- **Estimación:** 8-10 semanas
- **Dependencias Externas:** Fase 1 (1.6, 1.7)

---

# FASE 8

## COMMERCIAL READINESS

### Objetivo
Determinar trabajo restante para Demo, Standalone y LAN hasta alcanzar estado Release Candidate.

### Estado Actual (Evidencia D1-D10)

**Deployment Modes:** 100% implementado
- SoftDev: Implementado
- Demo: Implementado
- Standalone: Implementado
- LAN: Implementado
- DeploymentCapabilities: Centralizado
- LicenseValidationInterceptor: Implementado
- ReadOnlyModeService: Implementado
- DemoModeBehavior: Implementado

### Estrategia de Implementación

#### 8.1 - Validar Demo Mode
- **Ubicación:** `src/Infrastructure/Configuration/DeploymentModeService.cs`, `src/Presentation/UI/Behaviors/DemoModeBehavior.cs`
- **Evidencia:** D1-D10
- **Acción:** Validar que Demo Mode funcione correctamente
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Implementación existente
- **Validar:**
  - Datos demo se generan correctamente
  - Escritura está bloqueada
  - Banner de demo se muestra
  - Interceptor EF Core bloquea escrituras

#### 8.2 - Validar Standalone Mode
- **Ubicación:** `src/Infrastructure/Configuration/DeploymentModeService.cs`
- **Evidencia:** D1-D10
- **Acción:** Validar que Standalone Mode funcione correctamente
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Implementación existente
- **Validar:**
  - Licencia se valida correctamente
  - HWID se verifica correctamente
  - Escritura está permitida
  - No hay dependencias de red

#### 8.3 - Validar LAN Mode
- **Ubicación:** `src/Infrastructure/Configuration/DeploymentModeService.cs`
- **Evidencia:** D1-D10
- **Acción:** Validar que LAN Mode funcione correctamente
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - Licencia se valida correctamente
  - HWID se verifica correctamente
  - Escritura está permitida
  - Conexión a base de datos central funciona
  - Sincronización de datos funciona

#### 8.4 - Validar Security
- **Ubicación:** `src/Infrastructure/Security/`, `src/Infrastructure/Services/`
- **Evidencia:** E1-E13
- **Acción:** Validar que todos los componentes de seguridad funcionen correctamente
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - AES-256-GCM funciona correctamente
  - RSA-2048 funciona correctamente
  - RBAC funciona correctamente
  - Session Management funciona correctamente
  - Hardware Binding funciona correctamente
  - Privacy Shield funciona correctamente
  - Backup/Restore funciona correctamente

#### 8.5 - Validar Compliance
- **Ubicación:** `src/Infrastructure/Compliance/`, `src/Core/Application/Services/Compliance/`
- **Evidencia:** F1-F6
- **Acción:** Validar que todos los componentes de compliance funcionen correctamente
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - LFPDPPP funciona correctamente
  - NOM-024 funciona correctamente
  - HIPAA funciona correctamente
  - ARCO rights funcionan correctamente
- **Dependencia:** Fase 7

#### 8.6 - Validar Deployment
- **Ubicación:** `src/Infrastructure/Configuration/`, `src/Presentation/`
- **Evidencia:** D1-D10
- **Acción:** Validar que el despliegue funcione correctamente
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - Instalación funciona correctamente
  - Configuración funciona correctamente
  - Actualización funciona correctamente
  - Desinstalación funciona correctamente

#### 8.7 - Validar UI/UX
- **Ubicación:** `src/Presentation/UI/`
- **Evidencia:** Auditoría general
- **Acción:** Validar que la UI/UX funcione correctamente
- **Riesgo:** Bajo
- **Complejidad:** Baja
- **Quick Win:** Sí
- **Preservar:** Implementación existente
- **Validar:**
  - Navegación funciona correctamente
  - Formularios funcionan correctamente
  - Validaciones funcionan correctamente
  - Localización funciona correctamente
  - Accesibilidad funciona correctamente

#### 8.8 - Validar Performance
- **Ubicación:** Todo el código
- **Evidencia:** Auditoría general
- **Acción:** Validar que el rendimiento sea aceptable
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - Tiempo de carga es aceptable
  - Tiempo de respuesta es aceptable
  - Uso de memoria es aceptable
  - Uso de CPU es aceptable

#### 8.9 - Validar Stability
- **Ubicación:** Todo el código
- **Evidencia:** Auditoría general
- **Acción:** Validar que la estabilidad sea aceptable
- **Riesgo:** Medio
- **Complejidad:** Media
- **Quick Win:** No
- **Preservar:** Implementación existente
- **Validar:**
  - No hay memory leaks
  - No hay deadlocks
  - No hay race conditions
  - No hay crashes

#### 8.10 - Generar Release Candidate
- **Ubicación:** Todo el proyecto
- **Evidencia:** Auditoría general
- **Acción:** Generar Release Candidate
- **Riesgo:** Alto
- **Complejidad:** Alta
- **Quick Win:** No
- **Crear:** Release Candidate
- **Dependencia:** 8.1-8.9

### Resumen Fase 8
- **Ítems:** 10
- **Quick Wins:** 3 (8.1, 8.2, 8.7)
- **Ítems Críticos:** 1 (8.10)
- **Ítems Medios:** 6 (8.3, 8.4, 8.5, 8.6, 8.8, 8.9)
- **Estimación:** 4-6 semanas
- **Dependencias Externas:** Fase 7

---

# RESUMEN FINAL

## Orden Exacto de Ejecución

1. **Fase 1** (6-8 semanas) - Correcciones obligatorias
2. **Fase 2** (2-3 semanas) - Consolidación
3. **Fase 3** (8-10 semanas) - Clinical Encounter Engine
4. **Fase 4** (6-8 semanas) - Specialty Profile Architecture
5. **Fase 5** (6-8 semanas) - Unified Calendar Engine
6. **Fase 6** (8-10 semanas) - Surgical Suite
7. **Fase 7** (8-10 semanas) - Compliance Consolidation
8. **Fase 8** (4-6 semanas) - Commercial Readiness

**Total estimado:** 48-63 semanas (11-15 meses)

## Dependencias Entre Fases

- Fase 1 → Fase 4 (1.2 → 4.1)
- Fase 1 → Fase 7 (1.6, 1.7 → 7.2, 7.4)
- Fase 2 → Fase 3 (2.3 → 3.1-3.4)
- Fase 3 → Fase 5 (3.1-3.4 → 5.1, 5.2)
- Fase 5 → Fase 6 (5.1 → 6.5)
- Fase 7 → Fase 8 (7.1-7.4 → 8.5)

## Riesgos de Implementación

**Riesgos Críticos:**
- Migración de Appointment a ClinicalEncounter (Fase 3)
- Migración de EmergencyVisit a ClinicalEncounter (Fase 3)
- Migración de InpatientAdmission a ClinicalEncounter (Fase 3)
- Migración de LabOrder a ClinicalOrder (Fase 3)
- Migración de ImagingOrder a ClinicalOrder (Fase 3)
- Implementación de NOM-004 (Fase 7)
- Implementación de HITECH (Fase 7)
- Generación de Release Candidate (Fase 8)

**Riesgos Medios:**
- ModuleConfiguration metadata migration (Fase 1, Fase 4)
- Disaster Recovery implementation (Fase 1)
- Unified Calendar implementation (Fase 5)
- Surgical Suite implementation (Fase 6)
- LAN Mode validation (Fase 8)
- Security validation (Fase 8)
- Compliance validation (Fase 8)
- Deployment validation (Fase 8)
- Performance validation (Fase 8)
- Stability validation (Fase 8)

## Estimación Relativa de Complejidad

**Alta Complejidad:**
- Fase 3 (Clinical Encounter Engine) - 8-10 semanas
- Fase 6 (Surgical Suite) - 8-10 semanas
- Fase 7 (Compliance Consolidation) - 8-10 semanas

**Media Complejidad:**
- Fase 1 (Correcciones obligatorias) - 6-8 semanas
- Fase 4 (Specialty Profile Architecture) - 6-8 semanas
- Fase 5 (Unified Calendar Engine) - 6-8 semanas
- Fase 8 (Commercial Readiness) - 4-6 semanas

**Baja Complejidad:**
- Fase 2 (Consolidación) - 2-3 semanas

## Quick Wins

**Fase 1:**
- 1.1 - Eliminar duplicación de DemoDataSeeder

**Fase 2:**
- 2.1 - Clinical Core (organizar carpetas)
- 2.2 - Medical Records (consolidar servicios)
- 2.4 - Audit (consolidar servicios)

**Fase 4:**
- 4.2 - Specialty metadata
- 4.6 - DoctorTitle metadata

**Fase 7:**
- 7.5 - Consolidar LFPDPPP
- 7.6 - Consolidar Derechos ARCO

**Fase 8:**
- 8.1 - Validar Demo Mode
- 8.2 - Validar Standalone Mode
- 8.7 - Validar UI/UX

**Total Quick Wins:** 10

## Componentes que NO Deben Tocarse

**Security (Evidencia E1-E13):**
- EncryptionService - PRESERVAR
- AES-256-GCM implementation - PRESERVAR
- RSA-2048 implementation - PRESERVAR
- RBAC (RbacPolicyService) - PRESERVAR
- Session Management (SessionManagementService) - PRESERVAR
- Hardware Binding (HardwareBinding, HardwareIdentifier) - PRESERVAR
- Privacy Shield (PrivacyShieldService) - PRESERVAR
- Backup/Restore (BackupService) - PRESERVAR

**Compliance (Evidencia F3, F4):**
- LFPDPPP implementation - PRESERVAR
- ARCO rights (ArcoRequest) - PRESERVAR
- Consent management (ConsentRecord, PatientConsent) - PRESERVAR
- ComplianceManager - PRESERVAR

**Deployment Modes (Evidencia D1-D10):**
- DeploymentModeService - PRESERVAR
- DeploymentCapabilities - PRESERVAR
- LicenseValidationInterceptor - PRESERVAR
- ReadOnlyModeService - PRESERVAR
- DemoModeBehavior - PRESERVAR

**Architecture (Evidencia A1-A7):**
- Clean Architecture layering - PRESERVAR
- Bounded contexts - PRESERVAR
- Aggregate roots (Patient, MedicalRecord, ClinicalAmendment) - PRESERVAR

## Componentes que Deben Evolucionar

**Clinical Domain (Evidencia B1-B6):**
- Appointment → ClinicalEncounter - EVOLUCIONAR
- EmergencyVisit → ClinicalEncounter - EVOLUCIONAR
- InpatientAdmission → ClinicalEncounter - EVOLUCIONAR
- LabOrder → ClinicalOrder - EVOLUCIONAR
- ImagingOrder → ClinicalOrder - EVOLUCIONAR
- ModuleConfiguration → Metadata - EVOLUCIONAR
- Specialty → Metadata - EVOLUCIONAR
- DoctorTitle → Entity with metadata - EVOLUCIONAR

**Compliance (Evidencia F2, F5):**
- NOM-024 - EVOLUCIONAR (completar)
- HIPAA - EVOLUCIONAR (completar)

## Componentes que Deben Crearse

**Clinical Encounter Engine (Fase 3):**
- ClinicalEncounter aggregate root - CREAR
- ClinicalOrder aggregate root - CREAR

**Specialty Profile Architecture (Fase 4):**
- ClinicalTemplate aggregate root - CREAR
- DynamicForm aggregate root - CREAR
- ClinicalWidget aggregate root - CREAR
- DoctorTitle entity - CREAR

**Unified Calendar Engine (Fase 5):**
- UnifiedCalendar aggregate root - CREAR
- Resource aggregate root - CREAR
- ResourceReservation aggregate root - CREAR
- StaffSchedule aggregate root - CREAR
- RoomSchedule aggregate root - CREAR

**Surgical Suite (Fase 6):**
- SurgicalCase aggregate root - CREAR
- SurgicalProcedure aggregate root - CREAR
- OperatingRoom aggregate root - CREAR
- SurgicalTeam aggregate root - CREAR
- SurgicalWorkflowService - CREAR
- ReceptionVisibilityService - CREAR

**Compliance (Fase 7):**
- NOM-004 entities - CREAR
- HIPAA BAA entity - CREAR
- HIPAA BreachNotification entity - CREAR
- HITECH MeaningfulUse entity - CREAR
- HITECH EHR Certification entity - CREAR

---

**FIN DEL PLAN MAESTRO DE EJECUCIÓN**

**Fecha:** 2026-05-31
**Versión:** 1.0
**Documento:** CLINICOS_EXECUTION_ROADMAP.md
