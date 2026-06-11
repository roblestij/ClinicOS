using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests
{
    public class PatientChartTests
    {
        [Fact]
        public async Task BuildPatientChartAsync_Aggregates_Encounters_Diagnoses_And_Surgeries()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var patient = new Patient { Id = Guid.NewGuid(), FirstName = "Ana", LastName = "Lopez", DateOfBirth = DateTime.UtcNow.AddYears(-70) };
            await context.Patients.AddAsync(patient);

            var encounter = new ClinicalEncounter { Id = Guid.NewGuid(), PatientId = patient.Id, ProviderId = Guid.NewGuid(), ChiefComplaint = "Headache" };
            encounter.Diagnoses.Add("Tension headache");
            encounter.Prescriptions.Add("Paracetamol 500mg");
            await context.ClinicalEncounters.AddAsync(encounter);

            var surgery = new Surgery { Id = Guid.NewGuid(), ProcedureName = "Appendectomy" };
            await context.Surgeries.AddAsync(surgery);

            var schedule = new SurgerySchedule { Id = Guid.NewGuid(), PatientId = patient.Id, SurgeonId = Guid.NewGuid(), ScheduledDateTime = DateTime.UtcNow.AddDays(1), OperatingRoomNumber = "OR1" };
            await context.SurgerySchedules.AddAsync(schedule);

            var proc = new SurgeryScheduleProcedure { Id = Guid.NewGuid(), SurgeryScheduleId = schedule.Id, SurgeryId = surgery.Id };
            await context.SurgeryScheduleProcedures.AddAsync(proc);

            await context.SaveChangesAsync();

            var svc = new PatientChartService(context);
            var chart = await svc.BuildPatientChartAsync(patient.Id);

            Assert.NotNull(chart.Patient);
            Assert.Contains("Tension headache", chart.Diagnoses);
            Assert.Contains("Paracetamol 500mg", chart.Prescriptions);
            Assert.Contains(chart.SurgicalProcedures, s => s.ProcedureName == "Appendectomy");
            Assert.Contains("Advanced age", chart.Summary.RiskFactors);
        }
    }
}
