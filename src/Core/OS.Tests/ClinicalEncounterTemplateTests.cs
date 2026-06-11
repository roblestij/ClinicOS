using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests
{
    public class ClinicalEncounterTemplateTests
    {
        [Fact]
        public async Task ApplyTemplateValuesAsync_Succeeds_WhenRequiredFieldsAndValidationPass()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var template = new ClinicalTemplate
            {
                Id = Guid.NewGuid(),
                SpecialtyProfileId = Guid.NewGuid(),
                Name = "SOAP Intake",
                Definition = "{ \"title\": \"SOAP Form\", \"fields\": [ { \"name\": \"chiefComplaint\", \"label\": \"Chief Complaint\", \"required\": true }, { \"name\": \"temperature\", \"label\": \"Temperature\", \"required\": false, \"validationRegex\": \"^\\\\d{1,2}\\\\.\\\\d$\" } ] }"
            };
            await context.ClinicalTemplates.AddAsync(template);

            var encounter = new ClinicalEncounter
            {
                Id = Guid.NewGuid(),
                PatientId = Guid.NewGuid(),
                ProviderId = Guid.NewGuid(),
                SpecialtyProfileId = template.SpecialtyProfileId,
                ChiefComplaint = "Headache"
            };
            await context.ClinicalEncounters.AddAsync(encounter);
            await context.SaveChangesAsync();

            var service = new ClinicalEncounterService(context);
            var values = new Dictionary<string, string?>
            {
                ["chiefComplaint"] = "Headache",
                ["temperature"] = "37.5"
            };

            await service.ApplyTemplateValuesAsync(encounter.Id, template.Id, values);
            var savedValues = await service.GetTemplateValuesAsync(encounter.Id, template.Id);

            Assert.Equal("Headache", savedValues["chiefComplaint"]);
            Assert.Equal("37.5", savedValues["temperature"]);
        }

        [Fact]
        public async Task ApplyTemplateValuesAsync_Throws_WhenRequiredFieldMissing()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var template = new ClinicalTemplate
            {
                Id = Guid.NewGuid(),
                SpecialtyProfileId = Guid.NewGuid(),
                Name = "SOAP Intake",
                Definition = "{ \"title\": \"SOAP Form\", \"fields\": [ { \"name\": \"chiefComplaint\", \"label\": \"Chief Complaint\", \"required\": true } ] }"
            };
            await context.ClinicalTemplates.AddAsync(template);

            var encounter = new ClinicalEncounter
            {
                Id = Guid.NewGuid(),
                PatientId = Guid.NewGuid(),
                ProviderId = Guid.NewGuid(),
                SpecialtyProfileId = template.SpecialtyProfileId
            };
            await context.ClinicalEncounters.AddAsync(encounter);
            await context.SaveChangesAsync();

            var service = new ClinicalEncounterService(context);
            var values = new Dictionary<string, string?>();

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ApplyTemplateValuesAsync(encounter.Id, template.Id, values));
        }
    }
}
