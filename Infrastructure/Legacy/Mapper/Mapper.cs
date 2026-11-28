using AutoMapper;
using Application.Legacy.Dto.Shop.Batch;
using Application.Legacy.Dto.ViewModel.Admin;
using Application.Legacy.Dto.ViewModel.Admin.SettingDto;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Dto.ViewModel.Shop.Category;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Application.Legacy.Dto.ViewModel.User;
using Domain.Dr;
using Domain.Main;
using Domain.Shop;
using Domain.User;


namespace Infrastructure.Legacy.Mapper
{
    public class Mapper:Profile
    {
        public Mapper()
        {
            CreateMap<MyUser, RegisterViewModel>().ReverseMap();

            CreateMap<Setting, EditSettingViewModel>().ReverseMap();
            CreateMap<Diet, AddDietVm>().ReverseMap();
            CreateMap<Diet, EditDietVm>().ReverseMap();

            CreateMap<Category,CategoryAddVM>().ReverseMap();
            CreateMap<Category,CategoryEditVM>().ReverseMap();


            CreateMap<PopUp, PopUpVm>().ReverseMap();
            CreateMap<PopUp, PopUpEditVm>().ReverseMap();

            CreateMap<Product, ProductAddVM>().ReverseMap();
            CreateMap<Product, ProductEditVm>().ReverseMap();

            CreateMap<ProductBatch, BatchAddVM>().ReverseMap();


            CreateMap<Setting, SettingVm>().ReverseMap();
            CreateMap<Slider, SliderEditVm>().ReverseMap();
        }
    }
}
