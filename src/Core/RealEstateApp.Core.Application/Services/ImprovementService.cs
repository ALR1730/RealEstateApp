using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using RealEstateApp.Core.Application.Interfaces.Repositories;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.DTOs.Improvement;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Core.Application.Services
{
    public class ImprovementService : IImprovementService
    {
        private readonly IGenericRepository<Improvement> _repository;
        private readonly IMapper _mapper;

        public ImprovementService(IGenericRepository<Improvement> repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<List<ImprovementResponse>> GetAllViewModel()
        {
            var list = await _repository.GetAllAsync();
            return _mapper.Map<List<ImprovementResponse>>(list);
        }

        public async Task<SaveImprovementRequest?> GetByIdSaveViewModel(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;
            return _mapper.Map<SaveImprovementRequest>(entity);
        }

        public async Task<SaveImprovementRequest> Add(SaveImprovementRequest vm)
        {
            var entity = _mapper.Map<Improvement>(vm);
            entity = await _repository.AddAsync(entity);
            return _mapper.Map<SaveImprovementRequest>(entity);
        }

        public async Task Update(SaveImprovementRequest vm, int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return;

            entity.Name = vm.Name;
            entity.Description = vm.Description;
            await _repository.UpdateAsync(entity);
        }

        public async Task Delete(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return;
            await _repository.DeleteAsync(entity);
        }
    }
}
