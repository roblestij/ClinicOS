namespace OS.Application.DTOs
{
    using System;
    using OS.Domain.Enums;

    public class CreatePatientDto
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public Gender Gender { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? BloodType { get; set; }
        public string? Allergies { get; set; }
        public string? MedicalRecordNumber { get; set; }
        public string? Address { get; set; }
    }
}
