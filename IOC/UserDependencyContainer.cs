using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Application.Files;
using Application.Admin;
using Application.Admin.Reports;
using Application.Admin.UserSupport;
using Application.Sms;
using Application.Shop;
using Application.Delivery;
using Application.Dr;
using Application.MainPage;
using Application.Payment;
using Application.Seo;
using Application.Users;
using Infrastructure.Delivery;
using Infrastructure.Files;
using Infrastructure.Dr;
using Infrastructure.Dr.DietProfiles;
using Infrastructure.MainPage;
using Infrastructure.Payment;
using Infrastructure.Seo;
using Infrastructure.Shop;
using Infrastructure.Sms;
using Infrastructure.Users;
using Infrastructure.Reports;
using Infrastructure.Admin.UserSupport;
using Domain.Dr;
using Domain.Main;
using Domain.Seo;
using Domain.Shop;
using Domain.SMS;
using Domain.User;
using Domain.User.Permission;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;

namespace IOC
{
    public class UserDependencyContainer
    {
        public static void RegisterServices(IServiceCollection Services)
        {

            Services.AddScoped<IFileStorage, FileStorage>();


            #region Admin

            Services.AddScoped<IUserRepository, UserRepository>();
            Services.AddScoped<IPasswordHasher<MyUser>, PasswordHasher<MyUser>>();
            Services.AddScoped<IUserService, UserService>();
            Services.AddScoped<IAdminReportsRepository, AdminReportsRepository>();
            Services.AddScoped<IAdminReportsService, AdminReportsService>();
            Services.AddScoped<IAdminReportsUseCase, AdminReportsUseCase>();
            Services.AddScoped<IUserSupportRepository, UserSupportRepository>();
            Services.AddScoped<IUserSupportService, UserSupportService>();
            Services.AddScoped<IUserSupportUseCase, UserSupportUseCase>();

            #endregion
            #region Dr
            Services.AddScoped<IDietRepository, DietRepository>();
            Services.AddScoped<IDietService, DietService>();
            Services.AddScoped<IQuestionRepository, QuestionRepository>();
            Services.AddScoped<IQuestionService, QuestionService>();
            Services.AddScoped<IUserDietRepository, UserDietRepository>();
            Services.AddScoped<IUserDietService, UserDietService>();
            Services.AddScoped<IDietIntakeUseCase, DietIntakeUseCase>();
            Services.AddScoped<IDietPaymentUseCase, DietPaymentUseCase>();
            Services.AddScoped<IDietManagementUseCase, DietManagementUseCase>();
            Services.AddScoped<DietUseCase>();
            Services.AddScoped<IDietProfileRepository, DietProfileRepository>();
            Services.AddScoped<IDietProfileService, DietProfileService>();
            Services.AddScoped<DietProfileUseCase>();
            Services.AddScoped<IUserAnswerRepository, UserAnswerRepository>();
            Services.AddScoped<IUserAnswerService, UserAnswerService>();
            Services.AddScoped<IQuestionOptionRepository, QuestionOptionRepository>();
            Services.AddScoped<IQuestionOptionService, QuestionOptionService>();
            Services.AddScoped<ISendDietRepository, SendDietRepository>();
            Services.AddScoped<ISendDietService, SendDietService>();
            Services.AddScoped<IFileListRepository, FileListRepository>();
            Services.AddScoped<IFileListService, FileListService>();
            Services.AddScoped<IPostRepository, PostRepository>();
            Services.AddHttpClient<IWordPressPostProvider, WordPressPostProvider>();
            Services.AddScoped<IPostService, PostService>();







            //ViewModel
        


            #endregion
            #region User

            Services.AddScoped<IPermissionListRepository, PermissionListRepository>();
            Services.AddScoped<IPermissionListService, PermissionListService>();
            Services.AddScoped<IRoleRepository, RoleRepository>();
            Services.AddScoped<IRoleService, RoleService>();
            Services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            Services.AddScoped<IRolePermissionService, RolePermissionService>();
            Services.AddScoped<IViewRender, RenderViewToStringServices>();
     
         
        

      


            Services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();
            Services.AddScoped<ISiteSettingsService, SiteSettingsService>();
            Services.AddScoped<IGetDietDetailPageUseCase, GetDietDetailPageUseCase>();
            Services.AddScoped<IGetContactPageUseCase, GetContactPageUseCase>();
            Services.AddScoped<ICalculateBmiUseCase, CalculateBmiUseCase>();
            Services.AddScoped<IHomeCommentUseCase, HomeCommentUseCase>();
            Services.AddMemoryCache();
            Services.AddHostedService<SiteSettingsWarmupService>();


            #endregion
            #region Shop


            Services.AddScoped<ICategoryRepository, CategoryRepository>();
            Services.AddScoped<ICategoryService, CategoryService>();
            Services.AddScoped<IReplaceProductCategoriesUseCase, ReplaceProductCategoriesUseCase>();
            Services.AddScoped<IGetPublicShopPageUseCase, GetPublicShopPageUseCase>();
            Services.AddScoped<IProductRepository, ProductRepository>();
            Services.AddScoped<IProductService, ProductService>();
            Services.AddScoped<ICartRepository, CartRepository>();
            Services.AddScoped<ICartService, CartService>();
            Services.AddScoped<ICartItemRepository, CartItemRepository>();
            Services.AddScoped<ICartItemService, CartItemService>();
            Services.AddScoped<IAddressRepository, AddressRepository>();
            Services.AddScoped<IAddressService, AddressService>();
            Services.AddScoped<IProvinceRepository, ProvinceRepository>();
            Services.AddScoped<IPostPriceCalculator, PostPriceCalculator>();
            Services.AddScoped<IProvinceService, ProvinceService>();
            Services.AddScoped<IOrderRepository, OrderRepository>();
            Services.AddScoped<IOrderService, OrderService>();
            Services.AddScoped<IShopCheckoutUseCase, ShopCheckoutUseCase>();
            Services.AddScoped<IShopPaymentUseCase, ShopPaymentUseCase>();
            Services.AddScoped<IOrderFulfillmentUseCase, OrderFulfillmentUseCase>();
            Services.AddScoped<IOrderItemRepository, OrderItemRepository>();
            Services.AddScoped<IOrderItemService, OrderItemService>();
            Services.AddScoped<IDiscountRepository, DiscountRepository>();
            Services.AddScoped<IDiscountService, DiscountService>();
            #endregion
            #region Sms
            // Keep SMS failures inside the SMS boundary so they cannot fail order/payment actions.
            Services.AddScoped<KavehNegarSmsServices>();
            Services.AddScoped<ISms>(provider => new ResilientSmsService(
                provider.GetRequiredService<KavehNegarSmsServices>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ResilientSmsService>>()));
            Services.AddScoped<IUserOtpRepository, UserOtpRepository>();
            Services.AddScoped<IUserOtpService, UserOtpService>();



            #endregion

            #region Main



            Services.AddScoped<ISliderRepository, SliderRepository>();
            Services.AddScoped<ISliderService, SliderService>();
            Services.AddScoped<IPopUpRepository, PopUpRepository>();
            Services.AddScoped<IPopUpService, PopUpService>();
            Services.AddScoped<ICommentRepository, CommentRepository>();
            Services.AddScoped<ICommentService, CommentService>();
            Services.AddScoped<ISeoSettingRepository, SeoSettingRepository>();
            Services.AddScoped<ISeoSettingService, SeoSettingService>();


            #endregion


            #region Payment
            Services.AddScoped<IPaymentTransactionRepository, PaymentTransactionRepository>();
            Services.AddScoped<IPaymentTransactionService, PaymentTransactionService>();
            Services.AddScoped<IPaymentUnitOfWork, PaymentUnitOfWork>();
            Services.AddScoped<IPayment, PaymentService>();
            Services.AddHttpClient<ZarinpalPaymentGateway>();
            Services.AddTransient<IPaymentGateway>(provider => provider.GetRequiredService<ZarinpalPaymentGateway>());
            Services.AddHttpClient<BehpardakhtPaymentGateway>();
            Services.AddTransient<IPaymentGateway>(provider => provider.GetRequiredService<BehpardakhtPaymentGateway>());

            #endregion


            #region Delivery

            Services.AddScoped<IDelivery, AloPeylServices>();
            Services.AddScoped<IGetDeliveryPriceUseCase, GetDeliveryPriceUseCase>();



            #endregion
        }
    }
}
