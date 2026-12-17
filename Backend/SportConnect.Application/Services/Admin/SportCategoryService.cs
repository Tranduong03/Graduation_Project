using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Admin;

public class SportCategoryService : ISportCategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public SportCategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<SportCategoryDto>> GetAllAsync()
    {
        var categories = await _unitOfWork.KeyedRepository<SportCategory, int>().GetAllAsync();
        return categories.Select(MapToDto);
    }

    public async Task<SportCategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.KeyedRepository<SportCategory, int>().GetByIdAsync(id);
        return category == null ? null : MapToDto(category);
    }

    public async Task<SportCategoryDto> CreateAsync(CreateSportCategoryDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var category = new SportCategory
        {
            Name = dto.Name,
            Color = dto.Color,
            Icon = dto.Icon,
            Status = dto.Status
        };

        await _unitOfWork.KeyedRepository<SportCategory, int>().AddAsync(category);
        await _unitOfWork.CompleteAsync();

        return MapToDto(category);
    }

    public async Task<bool> UpdateAsync(int id, CreateSportCategoryDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var repo = _unitOfWork.KeyedRepository<SportCategory, int>();
        var category = await repo.GetByIdAsync(id);
        if (category == null) return false;

        category.Name = dto.Name;
        category.Color = dto.Color;
        category.Icon = dto.Icon;
        category.Status = dto.Status;

        repo.Update(category);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var repo = _unitOfWork.KeyedRepository<SportCategory, int>();
        var category = await repo.GetByIdAsync(id);
        if (category == null) return false;

        repo.Remove(category);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    private static SportCategoryDto MapToDto(SportCategory category) =>
        new()
        {
            Id = category.Id,
            Name = category.Name,
            Color = category.Color,
            Icon = category.Icon,
            Status = category.Status
        };
}
