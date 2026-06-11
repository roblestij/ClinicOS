using OS.Application.DTOs;

namespace OS.Application.Interfaces;

public interface ISpecialtyService
{
    Task<List<SpecialtyDto>> GetAllSpecialtiesAsync();
    Task<SpecialtyDto?> GetSpecialtyByIdAsync(Guid id);
    Task<List<SpecialtyDto>> GetActiveSpecialtiesAsync();
    Task<List<DoctorTitleDto>> GetDoctorTitlesAsync();
    Task<List<DoctorTitleDto>> GetDoctorTitlesAsync(Guid specialtyId);
    Task<SpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto);
    Task<SpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto, Guid createdBy);
    Task<bool> DeactivateSpecialtyAsync(Guid id, Guid deactivatedBy, string reason);
    Task<DoctorTitleDto> CreateDoctorTitleAsync(CreateDoctorTitleDto dto);
    Task<DoctorTitleDto> CreateDoctorTitleAsync(CreateDoctorTitleDto dto, Guid createdBy);
    Task<bool> DeleteDoctorTitleAsync(Guid id, Guid deletedBy, string reason);
}
