using OS.Application.DTOs;

namespace OS.Application.Interfaces;

public interface IPatientService
{
    Task<PatientDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<PatientDto>> GetAllPatientsAsync();
    Task<PatientDto> CreatePatientAsync(CreatePatientDto dto);
    Task UpdatePatientAsync(UpdatePatientDto dto);
    Task DeletePatientAsync(Guid id);
    Task BlockPatientAsync(Guid id, string reason);
    Task UnblockPatientAsync(Guid id);
    Task<IEnumerable<MedicalRecordDto>> GetMedicalHistoryAsync(Guid patientId);
    Task AddMedicalRecordAsync(Guid patientId, CreateMedicalRecordDto dto);
    Task<PagedResult<PatientDto>> GetPatientsPagedAsync(int page, int pageSize);
    Task<IEnumerable<PatientDto>> SearchPatientsAsync(string query);
    // Existing legacy methods for backward compatibility
    Task<IEnumerable<PatientListDto>> GetAllAsync();
    Task<PatientDto> CreateAsync(CreatePatientDto dto);
    Task UpdateAsync(UpdatePatientDto dto);
    Task DeleteAsync(Guid id);
    Task BlockAsync(Guid id, string reason);
    Task UnblockAsync(Guid id);
}
