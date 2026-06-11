using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests
{
    public class ClinicalEncounterValidationTests
    {
        [Fact]
        public async Task ValidateAgainstSpecialtyProfileAsync_Throws_WhenRequiredFieldMissing()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var profile = new SpecialtyProfile
            {
                Id = Guid.NewGuid(),
                Name = "General Medicine",
                RequiredFields = "[\"ChiefComplaint\", \"SoapAssessment\"]"
            };
            await context.SpecialtyProfiles.AddAsync(profile);

            var encounter = new ClinicalEncounter
            {
                Id = Guid.NewGuid(),
                PatientId = Guid.NewGuid(),
                ProviderId = Guid.NewGuid(),
                SpecialtyProfileId = profile.Id,
                ChiefComplaint = "Fever",
                SoapSubjective = "Patient reports 38.5°C fever",
                SoapObjective = "Vital signs stable"
            };
            await context.ClinicalEncounters.AddAsync(encounter);
            await context.SaveChangesAsync();

            var service = new ClinicalEncounterService(context);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ValidateAgainstSpecialtyProfileAsync(encounter.Id));
        }

        [Fact]
        public async Task ValidateAgainstSpecialtyProfileAsync_Succeeds_WhenRequiredFieldsPresent()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var profile = new SpecialtyProfile
            {
                Id = Guid.NewGuid(),
                Name = "General Medicine",
                RequiredFields = "[\"ChiefComplaint\", \"SoapAssessment\"]"
            };
            await context.SpecialtyProfiles.AddAsync(profile);

            var encounter = new ClinicalEncounter
            {
                Id = Guid.NewGuid(),
                PatientId = Guid.NewGuid(),
                ProviderId = Guid.NewGuid(),
                SpecialtyProfileId = profile.Id,
                ChiefComplaint = "Fever",
                SoapAssessment = "Possible viral infection"
            };
            await context.ClinicalEncounters.AddAsync(encounter);
            await context.SaveChangesAsync();

            var service = new ClinicalEncounterService(context);
            await service.ValidateAgainstSpecialtyProfileAsync(encounter.Id);
        }
    }
}
