using AutoMapper;
using StoreApp.BusinessLogic.Models;
using StoreApp.DataAccess.Entities;

namespace StoreApp.BusinessLogic.Mapping;

/// <summary>
/// Профіль AutoMapper для трансформації доменних сутностей EF Core у плоскі моделі DTO.
/// </summary>
public sealed class StoreMappingProfile : Profile
{
    public StoreMappingProfile()
    {
        CreateMap<Product, ProductDto>()
            .ForMember(
                dest => dest.CategoryName,
                opt => opt.MapFrom(src => src.Category.Name));

        CreateMap<OrderLine, OrderLineDto>()
            .ForMember(
                dest => dest.ProductSku,
                opt => opt.MapFrom(src => src.Product.Sku))
            .ForMember(
                dest => dest.ProductName,
                opt => opt.MapFrom(src => src.Product.Name))
            .ForMember(
                dest => dest.CategoryName,
                opt => opt.MapFrom(src => src.Product.Category.Name));

        CreateMap<CustomerOrder, OrderReceiptDto>();
    }
}
