using OS.Application.Interfaces;
using OS.Application.DTOs;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace OS.Infrastructure.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ClinicDbContext _dbContext;

    public SpecialtyService(ClinicDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<List<SpecialtyDto>> GetAllSpecialtiesAsync()
    {
        return await _dbContext.Specialties
            .Select(s => new SpecialtyDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<SpecialtyDto?> GetSpecialtyByIdAsync(Guid id)
    {
        var specialty = await _dbContext.Specialties.FindAsync(id);
        if (specialty == null) return null;

        return new SpecialtyDto
        {
            Id = specialty.Id,
            Name = specialty.Name,
            Description = specialty.Description,
            IsActive = specialty.IsActive
        };
    }

    public async Task<List<SpecialtyDto>> GetActiveSpecialtiesAsync()
    {
        return await _dbContext.Specialties
            .Where(s => s.IsActive)
            .Select(s => new SpecialtyDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<List<DoctorTitleDto>> GetDoctorTitlesAsync()
    {
        return await _dbContext.DoctorTitles
            .Select(t => new DoctorTitleDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Abbreviation,
                IsPrimary = t.IsPrimary
            })
            .ToListAsync();
    }

    public async Task<List<DoctorTitleDto>> GetDoctorTitlesAsync(Guid specialtyId)
    {
        return await _dbContext.DoctorTitles
            .Where(t => t.SpecialtyId == specialtyId)
            .Select(t => new DoctorTitleDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Abbreviation,
                IsPrimary = t.IsPrimary
            })
            .ToListAsync();
    }

    public async Task<SpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto)
    {
        return await CreateSpecialtyAsync(dto, Guid.Empty);
    }

    public async Task<SpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto, Guid createdBy)
    {
        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Code = dto.Code,
            Name = dto.Name,
            Description = dto.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        _dbContext.Specialties.Add(specialty);
        await _dbContext.SaveChangesAsync();

        return new SpecialtyDto
        {
            Id = specialty.Id,
            Name = specialty.Name,
            Description = specialty.Description,
            IsActive = specialty.IsActive
        };
    }

    public async Task<bool> DeactivateSpecialtyAsync(Guid id, Guid deactivatedBy, string reason)
    {
        var specialty = await _dbContext.Specialties.FindAsync(id);
        if (specialty == null) return false;

        specialty.IsActive = false;
        specialty.UpdatedAt = DateTime.UtcNow;
        specialty.UpdatedBy = deactivatedBy;

        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<DoctorTitleDto> CreateDoctorTitleAsync(CreateDoctorTitleDto dto)
    {
        return await CreateDoctorTitleAsync(dto, Guid.Empty);
    }

    public async Task<DoctorTitleDto> CreateDoctorTitleAsync(CreateDoctorTitleDto dto, Guid createdBy)
    {
        var title = new DoctorTitle
        {
            Id = Guid.NewGuid(),
            SpecialtyId = dto.SpecialtyId,
            Title = dto.Title,
            Abbreviation = dto.Abbreviation,
            IsPrimary = dto.IsPrimary,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        _dbContext.DoctorTitles.Add(title);
        await _dbContext.SaveChangesAsync();

        return new DoctorTitleDto
        {
            Id = title.Id,
            Title = title.Title,
            Description = title.Abbreviation,
            IsPrimary = title.IsPrimary
        };
    }

    public async Task<bool> DeleteDoctorTitleAsync(Guid id, Guid deletedBy, string reason)
    {
        var title = await _dbContext.DoctorTitles.FindAsync(id);
        if (title == null) return false;

        _dbContext.DoctorTitles.Remove(title);
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
