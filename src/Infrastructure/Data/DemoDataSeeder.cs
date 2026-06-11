using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Security;
using Serilog;

namespace OS.Infrastructure.Data;

/// <summary>
/// Seeds the database with fictitious demo data when in Demo mode.
/// All data is completely fictional and for demonstration purposes only.
/// </summary>
public sealed class DemoDataSeeder
{
    private readonly ClinicDbContext _context;
    private readonly IDeploymentModeService _deploymentModeService;
    private readonly IPasswordHashingService _passwordHashingService;

    public DemoDataSeeder(
        ClinicDbContext context,
        IDeploymentModeService deploymentModeService,
        IPasswordHashingService passwordHashingService)
    {
        _context = context;
        _deploymentModeService = deploymentModeService;
        _passwordHashingService = passwordHashingService;
    }

    public async Task SeedIfEmptyAsync(CancellationToken cancellationToken = default)
    {
        if (!_deploymentModeService.IsDemo)
        {
            Log.Information("Demo data seeder skipped: deployment mode is not Demo");
            return;
        }

        if (await HasDataAsync(cancellationToken))
        {
            Log.Information("Demo data seeder skipped: Database already has data");
            return;
        }

        Log.Information("Starting demo data seeder...");

        try
        {
            await SeedSpecialtiesAsync(cancellationToken);
            await SeedDoctorTitlesAsync(cancellationToken);
            await SeedUsersAsync(cancellationToken);
            await SeedPatientsAsync(cancellationToken);
            await SeedMedicalRecordsAsync(cancellationToken);
            await SeedAppointmentsAsync(cancellationToken);
            await SeedMedicationsAsync(cancellationToken);

            Log.Information("Demo data seeder completed successfully");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Demo data seeder failed");
            throw;
        }
    }

    private async Task<bool> HasDataAsync(CancellationToken cancellationToken)
    {
        return await _context.Patients.AnyAsync(cancellationToken) ||
               await _context.Users.AnyAsync(cancellationToken);
    }

    private async Task SeedSpecialtiesAsync(CancellationToken cancellationToken)
    {
        if (await _context.Specialties.AnyAsync(cancellationToken))
            return;

        var specialties = new List<Specialty>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Code = "CARDIO",
                Name = "Cardiología",
                Description = "Especialidad médica que se encarga del diagnóstico y tratamiento de las enfermedades del corazón y del sistema circulatorio.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = Guid.Empty
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "NEURO",
                Name = "Neurología",
                Description = "Especialidad médica que se encarga del diagnóstico y tratamiento de las enfermedades del sistema nervioso.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = Guid.Empty
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "PEDIA",
                Name = "Pediatría",
                Description = "Especialidad médica que se encarga del cuidado de la salud de los niños y adolescentes.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = Guid.Empty
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "ORTO",
                Name = "Ortopedia",
                Description = "Especialidad médica que se encarga del diagnóstico y tratamiento de las enfermedades del sistema musculoesquelético.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = Guid.Empty
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "DERMA",
                Name = "Dermatología",
                Description = "Especialidad médica que se encarga del diagnóstico y tratamiento de las enfermedades de la piel.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = Guid.Empty
            }
        };

        await _context.Specialties.AddRangeAsync(specialties, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} specialties", specialties.Count);
    }

    private async Task SeedDoctorTitlesAsync(CancellationToken cancellationToken)
    {
        if (await _context.DoctorTitles.AnyAsync(cancellationToken))
            return;

        var specialties = await _context.Specialties.Where(s => s.IsActive).ToListAsync(cancellationToken);
        var systemUserId = Guid.Empty;

        var titles = new List<DoctorTitle>();
        foreach (var specialty in specialties)
        {
            titles.Add(new DoctorTitle
            {
                Id = Guid.NewGuid(),
                SpecialtyId = specialty.Id,
                Title = $"Especialista en {specialty.Name}",
                Abbreviation = $"Dr. {specialty.Code}",
                IsPrimary = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = systemUserId
            });
        }

        await _context.DoctorTitles.AddRangeAsync(titles, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} doctor titles", titles.Count);
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _context.Users.AnyAsync(cancellationToken))
            return;

        var demoPasswordHash = _passwordHashingService.HashPassword("Demo123!");

        var users = new List<User>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Username = "admin",
                FullName = "Dr. Administrador Demo",
                Email = "admin@demo.clinicos",
                PasswordHash = demoPasswordHash,
                Role = "Admin",
                IsActive = true,
                Permissions = new List<string> { "all" },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                Username = "dr.garcia",
                FullName = "Dr. Carlos García López",
                Email = "carlos.garcia@demo.clinicos",
                PasswordHash = demoPasswordHash,
                Role = "Doctor",
                IsActive = true,
                Permissions = new List<string> { "patients.read", "patients.write", "medical_records.read", "medical_records.write" },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                Username = "dra.martinez",
                FullName = "Dra. María Elena Martínez Ruiz",
                Email = "maria.martinez@demo.clinicos",
                PasswordHash = demoPasswordHash,
                Role = "Doctor",
                IsActive = true,
                Permissions = new List<string> { "patients.read", "patients.write", "medical_records.read", "medical_records.write" },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                Username = "enfermera.rodriguez",
                FullName = "Lic. Ana Rodríguez Sánchez",
                Email = "ana.rodriguez@demo.clinicos",
                PasswordHash = demoPasswordHash,
                Role = "Staff",
                IsActive = true,
                Permissions = new List<string> { "patients.read", "appointments.read", "appointments.write" },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        await _context.Users.AddRangeAsync(users, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} users", users.Count);
    }

    private async Task SeedPatientsAsync(CancellationToken cancellationToken)
    {
        if (await _context.Patients.AnyAsync(cancellationToken))
            return;

        var patients = new List<Patient>
        {
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "Juan",
                LastName = "Pérez González",
                DateOfBirth = new DateTime(1985, 3, 15),
                Cedula = "DEMO-001",
                Gender = Gender.Male,
                MedicalRecordNumber = "MR-DEMO-001",
                Phone = "555-0101",
                Email = "juan.perez@demo.email",
                Address = "Av. Demo 123, Colonia Centro",
                Notes = "Paciente demo para pruebas del sistema",
                IsBlocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "María",
                LastName = "López Hernández",
                DateOfBirth = new DateTime(1990, 7, 22),
                Cedula = "DEMO-002",
                Gender = Gender.Female,
                MedicalRecordNumber = "MR-DEMO-002",
                Phone = "555-0102",
                Email = "maria.lopez@demo.email",
                Address = "Calle Demo 456, Colonia Norte",
                Notes = "Paciente demo para pruebas del sistema",
                IsBlocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "Roberto",
                LastName = "Sánchez Ramírez",
                DateOfBirth = new DateTime(1978, 11, 8),
                Cedula = "DEMO-003",
                Gender = Gender.Male,
                MedicalRecordNumber = "MR-DEMO-003",
                Phone = "555-0103",
                Email = "roberto.sanchez@demo.email",
                Address = "Blvd. Demo 789, Colonia Sur",
                Notes = "Paciente demo para pruebas del sistema. Historial de hipertensión.",
                IsBlocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "Carmen",
                LastName = "Flores Morales",
                DateOfBirth = new DateTime(1965, 5, 30),
                Cedula = "DEMO-004",
                Gender = Gender.Female,
                MedicalRecordNumber = "MR-DEMO-004",
                Phone = "555-0104",
                Email = "carmen.flores@demo.email",
                Address = "Callejón Demo 321, Colonia Este",
                Notes = "Paciente demo para pruebas del sistema. Diabetes tipo 2.",
                IsBlocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "Luis",
                LastName = "Torres Castro",
                DateOfBirth = new DateTime(2000, 9, 12),
                Cedula = "DEMO-005",
                Gender = Gender.Male,
                MedicalRecordNumber = "MR-DEMO-005",
                Phone = "555-0105",
                Email = "luis.torres@demo.email",
                Address = "Av. Demo 654, Colonia Oeste",
                Notes = "Paciente demo para pruebas del sistema",
                IsBlocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        await _context.Patients.AddRangeAsync(patients, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} patients", patients.Count);
    }

    private async Task SeedMedicalRecordsAsync(CancellationToken cancellationToken)
    {
        if (await _context.MedicalRecords.AnyAsync(cancellationToken))
            return;

        var patients = await _context.Patients.ToListAsync(cancellationToken);
        var doctors = await _context.Users.Where(u => u.Role == "Doctor").ToListAsync(cancellationToken);

        var records = new List<MedicalRecord>();
        var rng = new Random();

        foreach (var patient in patients)
        {
            var doctor = doctors[rng.Next(doctors.Count)];
            var daysAgo = rng.Next(1, 90);

            records.Add(new MedicalRecord
            {
                Id = Guid.NewGuid(),
                PatientId = patient.Id,
                DoctorId = doctor.Id,
                Date = DateTime.UtcNow.AddDays(-daysAgo),
                DiagnosisCode = "Z00.0",
                Diagnosis = "Examen general de rutina sin diagnóstico anormal",
                Notes = "Paciente en buen estado general. Signos vitales normales.",
                Treatment = "Se recomienda continuar con hábitos saludables y revisión anual.",
                Prescription = "No se prescribió medicamento.",
                DoctorName = doctor.FullName,
                IsLocked = true,
                LockedAtUtc = DateTime.UtcNow.AddDays(-daysAgo),
                LockedByUserId = doctor.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-daysAgo),
                UpdatedAt = DateTime.UtcNow.AddDays(-daysAgo)
            });
        }

        await _context.MedicalRecords.AddRangeAsync(records, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} medical records", records.Count);
    }

    private async Task SeedAppointmentsAsync(CancellationToken cancellationToken)
    {
        if (await _context.Appointments.AnyAsync(cancellationToken))
            return;

        var patients = await _context.Patients.ToListAsync(cancellationToken);
        var doctors = await _context.Users.Where(u => u.Role == "Doctor").ToListAsync(cancellationToken);

        var appointments = new List<Appointment>();
        var rng = new Random();
        var statuses = new[] { AppointmentStatus.Scheduled, AppointmentStatus.Completed, AppointmentStatus.Cancelled };

        foreach (var patient in patients)
        {
            // Create 2-3 appointments per patient
            for (int i = 0; i < rng.Next(2, 4); i++)
            {
                var doctor = doctors[rng.Next(doctors.Count)];
                var daysOffset = rng.Next(-30, 30);
                var appointmentDate = DateTime.UtcNow.AddDays(daysOffset).AddHours(rng.Next(8, 17)).AddMinutes(rng.Next(0, 59));

                appointments.Add(new Appointment
                {
                    Id = Guid.NewGuid(),
                    PatientId = patient.Id,
                    DoctorId = doctor.Id,
                    AppointmentDate = appointmentDate,
                    DurationMinutes = 30,
                    Status = statuses[rng.Next(statuses.Length)],
                    Reason = "Consulta de seguimiento",
                    Notes = "Paciente demo para pruebas del sistema",
                    CreatedAt = DateTime.UtcNow.AddDays(-daysOffset - 1),
                    UpdatedAt = DateTime.UtcNow.AddDays(-daysOffset - 1)
                });
            }
        }

        await _context.Appointments.AddRangeAsync(appointments, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} appointments", appointments.Count);
    }

    private async Task SeedMedicationsAsync(CancellationToken cancellationToken)
    {
        if (await _context.MedicationInventories.AnyAsync(cancellationToken))
            return;

        var medications = new List<MedicationInventory>
        {
            new()
            {
                Id = Guid.NewGuid(),
                MedicationCode = "MED-DEMO-001",
                MedicationName = "Paracetamol 500mg",
                Description = "Analgésico y antipirético",
                Concentration = "500mg",
                DosageForm = "Tableta",
                CurrentStock = 150,
                MinStock = 50,
                MaxStock = 200,
                Unit = "tabletas",
                UnitPrice = 0.50m,
                NextExpirationDate = DateTime.UtcNow.AddMonths(18),
                StorageLocation = "A-01",
                RequiresRefrigeration = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                MedicationCode = "MED-DEMO-002",
                MedicationName = "Ibuprofeno 400mg",
                Description = "Analgésico antiinflamatorio",
                Concentration = "400mg",
                DosageForm = "Tableta",
                CurrentStock = 100,
                MinStock = 30,
                MaxStock = 150,
                Unit = "tabletas",
                UnitPrice = 0.75m,
                NextExpirationDate = DateTime.UtcNow.AddMonths(24),
                StorageLocation = "A-02",
                RequiresRefrigeration = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                MedicationCode = "MED-DEMO-003",
                MedicationName = "Amoxicilina 500mg",
                Description = "Antibiótico de amplio espectro",
                Concentration = "500mg",
                DosageForm = "Cápsula",
                CurrentStock = 80,
                MinStock = 20,
                MaxStock = 100,
                Unit = "cápsulas",
                UnitPrice = 1.20m,
                NextExpirationDate = DateTime.UtcNow.AddMonths(12),
                StorageLocation = "B-01",
                RequiresRefrigeration = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                MedicationCode = "MED-DEMO-004",
                MedicationName = "Insulina Humana NPH",
                Description = "Insulina de acción intermedia",
                Concentration = "100 UI/ml",
                DosageForm = "Inyectable",
                CurrentStock = 25,
                MinStock = 10,
                MaxStock = 50,
                Unit = "ml",
                UnitPrice = 15.00m,
                NextExpirationDate = DateTime.UtcNow.AddMonths(6),
                StorageLocation = "REF-01",
                RequiresRefrigeration = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                MedicationCode = "MED-DEMO-005",
                MedicationName = "Omeprazol 20mg",
                Description = "Inhibidor de la bomba de protones",
                Concentration = "20mg",
                DosageForm = "Cápsula",
                CurrentStock = 120,
                MinStock = 40,
                MaxStock = 180,
                Unit = "cápsulas",
                UnitPrice = 0.85m,
                NextExpirationDate = DateTime.UtcNow.AddMonths(30),
                StorageLocation = "A-03",
                RequiresRefrigeration = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        await _context.MedicationInventories.AddRangeAsync(medications, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        Log.Information("Seeded {Count} medications", medications.Count);
    }
}
