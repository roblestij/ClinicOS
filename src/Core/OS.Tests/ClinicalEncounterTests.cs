using System;
using OS.Domain.Entities;
using Xunit;

namespace OS.Tests
{
    public class ClinicalEncounterTests
    {
        [Fact]
        public void AddDiagnosis_Allows_When_NotSigned()
        {
            var enc = new ClinicalEncounter { PatientId = Guid.NewGuid(), ProviderId = Guid.NewGuid(), SpecialtyProfileId = Guid.NewGuid(), Status = ClinicalEncounter.Statuses.Draft };
            enc.AddDiagnosis("A01");
            Assert.Contains("A01", enc.Diagnoses);
        }

        [Fact]
        public void Sign_Prevents_Modification()
        {
            var enc = new ClinicalEncounter { PatientId = Guid.NewGuid(), ProviderId = Guid.NewGuid(), SpecialtyProfileId = Guid.NewGuid() };
            enc.AddDiagnosis("D1");
            var signer = Guid.NewGuid();
            enc.SignEncounter(signer);
            Assert.True(enc.IsSigned);
            Assert.Throws<InvalidOperationException>(() => enc.AddDiagnosis("D2"));
        }

        [Fact]
        public void InvalidateSignature_Allows_Edit()
        {
            var enc = new ClinicalEncounter { PatientId = Guid.NewGuid(), ProviderId = Guid.NewGuid(), SpecialtyProfileId = Guid.NewGuid() };
            enc.AddDiagnosis("D1");
            var signer = Guid.NewGuid();
            enc.SignEncounter(signer);
            enc.InvalidateSignature(Guid.NewGuid());
            Assert.False(enc.IsSigned);
            enc.AddDiagnosis("D2");
            Assert.Contains("D2", enc.Diagnoses);
        }
    }
}
