using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using RealEstateApp.Core.Application.Interfaces.Repositories;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.DTOs.SaleType;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Core.Application.Services
{
    public class SaleTypeService : ISaleTypeService
    {
        private readonly IGenericRepository<SaleType> _repository;
        private readonly IMapper _mapper;

        public SaleTypeService(IGenericRepository<SaleType> repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<List<SaleTypeResponse>> GetAllViewModel()
        {
            var list = await _repository.GetAllAsync();
            return _mapper.Map<List<SaleTypeResponse>>(list);
        }

        public async Task<SaveSaleTypeRequest?> GetByIdSaveViewModel(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;
            return _mapper.Map<SaveSaleTypeRequest>(entity);
        }

        public async Task<SaveSaleTypeRequest> Add(SaveSaleTypeRequest vm)
        {
            var entity = _mapper.Map<SaleType>(vm);
            entity = await _repository.AddAsync(entity);
            return _mapper.Map<SaveSaleTypeRequest>(entity);
        }

        public async Task Update(SaveSaleTypeRequest vm, int id)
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
