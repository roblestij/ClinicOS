namespace OS.Application.DTOs
{
    using System;
    using OS.Domain.Enums; // Gender enum

    public class UpdatePatientDto
    {
        public Guid Id { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? MedicalRecordNumber { get; set; }
        public string? Address { get; set; }
        public Gender? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
    }
}
