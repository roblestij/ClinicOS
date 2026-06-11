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
    public class SpecialtyRuntimeEngineTests
    {
        [Fact]
        public async Task GetSpecialtyRuntimeDefinitionAsync_Composes_Profile_Template_Widgets_And_PrintMetadata()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var profile = new SpecialtyProfile
            {
                Id = Guid.NewGuid(),
                Code = "PSY",
                Name = "Psychiatry",
                FieldDefinitions = "{ \"fields\": [ { \"name\": \"phq9\", \"label\": \"PHQ9\", \"type\": \"number\", \"min\": 0, \"max\": 27 } ] }",
                EnabledWidgets = "[ { \"name\": \"phq9-widget\", \"widgetType\": \"PHQ9\", \"fieldName\": \"phq9\" } ]",
                PrintTemplates = "{ \"Note\": \"PHQ9={{phq9}}\" }"
            };

            var template = new ClinicalTemplate
            {
                Id = Guid.NewGuid(),
                SpecialtyProfileId = profile.Id,
                Name = "Psychiatric",
                TemplateType = "Psychiatric",
                Definition = "{ \"sections\": [ { \"title\": \"Mental Status\", \"fields\": [ { \"name\": \"mood\", \"label\": \"Mood\" } ] } ] }"
            };

            await context.SpecialtyProfiles.AddAsync(profile);
            await context.ClinicalTemplates.AddAsync(template);
            var encounter = await AddEncounterAsync(context, profile.Id);

            var service = new ClinicalEncounterService(context);
            var runtime = await service.GetSpecialtyRuntimeDefinitionAsync(encounter.Id);

            Assert.Equal("PSY", runtime.SpecialtyCode);
            Assert.Contains(runtime.Fields, x => x.Name == "phq9");
            Assert.Contains(runtime.Fields, x => x.Name == "mood");
            Assert.Contains(runtime.Widgets, x => x.WidgetType == "PHQ9");
            Assert.Equal("Psychiatric", runtime.Templates[0].TemplateType);
            Assert.Equal("PHQ9={{phq9}}", runtime.PrintTemplates["Note"]);
        }

        [Fact]
        public async Task ApplySpecialtyFieldValuesAsync_Executes_Range_Regex_Conditional_And_CrossFieldRules()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var profile = new SpecialtyProfile
            {
                Id = Guid.NewGuid(),
                Name = "Emergency",
                FieldDefinitions = "{ \"fields\": [ { \"name\": \"triage\", \"required\": true }, { \"name\": \"heartRate\", \"type\": \"number\", \"min\": 30, \"max\": 220 }, { \"name\": \"phone\", \"validationRegex\": \"^[0-9]{10}$\" }, { \"name\": \"guardian\", \"condition\": \"minor=true\", \"required\": true }, { \"name\": \"confirmGuardian\" } ] }",
                ValidationRules = "[ { \"fieldName\": \"confirmGuardian\", \"ruleType\": \"CrossField\", \"parameter\": \"guardian\", \"message\": \"Guardian confirmation must match.\" } ]"
            };

            await context.SpecialtyProfiles.AddAsync(profile);
            var encounter = await AddEncounterAsync(context, profile.Id);
            var service = new ClinicalEncounterService(context);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ApplySpecialtyFieldValuesAsync(encounter.Id, new Dictionary<string, string?>
            {
                ["triage"] = "Yellow",
                ["heartRate"] = "250",
                ["phone"] = "5555555555"
            }));

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ApplySpecialtyFieldValuesAsync(encounter.Id, new Dictionary<string, string?>
            {
                ["triage"] = "Yellow",
                ["heartRate"] = "90",
                ["phone"] = "555",
            }));

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ApplySpecialtyFieldValuesAsync(encounter.Id, new Dictionary<string, string?>
            {
                ["minor"] = "true",
                ["triage"] = "Yellow",
                ["heartRate"] = "90",
                ["phone"] = "5555555555",
                ["guardian"] = "Ana",
                ["confirmGuardian"] = "Luis"
            }));

            await service.ApplySpecialtyFieldValuesAsync(encounter.Id, new Dictionary<string, string?>
            {
                ["minor"] = "true",
                ["triage"] = "Yellow",
                ["heartRate"] = "90",
                ["phone"] = "5555555555",
                ["guardian"] = "Ana",
                ["confirmGuardian"] = "Ana"
            });

            var values = await service.GetSpecialtyFieldValuesAsync(encounter.Id);
            Assert.Equal("Yellow", values["triage"]);
        }

        [Fact]
        public async Task RenderPrintTemplateAsync_Uses_Profile_Template_And_DynamicValues()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);

            var profile = new SpecialtyProfile
            {
                Id = Guid.NewGuid(),
                Name = "Nutrition",
                FieldDefinitions = "[ { \"name\": \"bmi\" } ]",
                PrintTemplates = "{ \"Note\": \"Dx={{Diagnoses}} BMI={{bmi}} Plan={{SoapPlan}}\" }"
            };

            await context.SpecialtyProfiles.AddAsync(profile);
            var encounter = await AddEncounterAsync(context, profile.Id);
            encounter.Diagnoses.Add("Obesity");
            encounter.SoapPlan = "Nutrition plan";
            await context.SaveChangesAsync();

            var service = new ClinicalEncounterService(context);
            await service.ApplySpecialtyFieldValuesAsync(encounter.Id, new Dictionary<string, string?> { ["bmi"] = "31.2" });

            var rendered = await service.RenderPrintTemplateAsync(encounter.Id, "Note");

            Assert.Equal("Dx=Obesity BMI=31.2 Plan=Nutrition plan", rendered);
        }

        private static async Task<ClinicalEncounter> AddEncounterAsync(ClinicDbContext context, Guid specialtyProfileId)
        {
            var encounter = new ClinicalEncounter
            {
                Id = Guid.NewGuid(),
                PatientId = Guid.NewGuid(),
                ProviderId = Guid.NewGuid(),
                SpecialtyProfileId = specialtyProfileId
            };
            await context.ClinicalEncounters.AddAsync(encounter);
            await context.SaveChangesAsync();
            return encounter;
        }
    }
}
