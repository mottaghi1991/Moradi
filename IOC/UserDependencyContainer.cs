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
            Services.AddScoped<IUser, UserService>();
            Services.AddScoped<IAdminReportsRepository, AdminReportsRepository>();
            Services.AddScoped<IAdminReportsUseCase, AdminReportsUseCase>();
            Services.AddScoped<IUserSupportRepository, UserSupportRepository>();
            Services.AddScoped<IUserSupportUseCase, UserSupportUseCase>();

            #endregion
            #region Dr
            Services.AddScoped<IDietRepository, DietRepository>();
            Services.AddScoped<IDiet, DietService>();
            Services.AddScoped<IQuestionRepository, QuestionRepository>();
            Services.AddScoped<IQuestion, QuestionService>();
            Services.AddScoped<IUserDiet, UserDietServices>();
            Services.AddScoped<IDietEntryUseCase, DietEntryUseCase>();
            Services.AddScoped<IGetDietEntryFormUseCase, GetDietEntryFormUseCase>();
            Services.AddScoped<IGetUserDietOverviewQuery, GetUserDietOverviewQuery>();
            Services.AddScoped<IDietFormQuery, DietFormQuery>();
            Services.AddScoped<IShowLastDietQuery, ShowLastDietQuery>();
            Services.AddScoped<IAdminUserFormQuery, AdminUserFormQuery>();
            Services.AddScoped<IDietQuestionFormQuery, DietQuestionFormQuery>();
            Services.AddScoped<IConfirmExpiredDietUseCase, ConfirmExpiredDietUseCase>();
            Services.AddScoped<IStartDietPaymentUseCase, StartDietPaymentUseCase>();
            Services.AddScoped<ICompleteDietPaymentUseCase, CompleteDietPaymentUseCase>();
            Services.AddScoped<ISubmitDietAnswersUseCase, SubmitDietAnswersUseCase>();
            Services.AddScoped<IChooseDietRecipientUseCase, ChooseDietRecipientUseCase>();
            Services.AddScoped<IGetDietRecipientSelectionPageQuery, GetDietRecipientSelectionPageQuery>();
            Services.AddScoped<IDietProfileService, DietProfileService>();
            Services.AddScoped<IGetDietProfilePageQuery, GetDietProfilePageQuery>();
            Services.AddScoped<IGetDietProfileManagementPageQuery, GetDietProfileManagementPageQuery>();
            Services.AddScoped<IUserAnswerRepository, UserAnswerRepository>();
            Services.AddScoped<IUserAnswer, UserAnswerService>();
            Services.AddScoped<IQuestionOptionRepository, QuestionOptionRepository>();
            Services.AddScoped<IQuestionOptionService, QuestionOptionService>();
            Services.AddScoped<ISendDietRepository, SendDietRepository>();
            Services.AddScoped<ISendDiet, SendDietService>();
            Services.AddScoped<ISendDietToUserUseCase, SendDietToUserUseCase>();
            Services.AddScoped<IFileListRepository, FileListRepository>();
            Services.AddScoped<IFileListService, FileListService>();
            Services.AddScoped<IPostRepository, PostRepository>();
            Services.AddHttpClient<IWordPressPostProvider, WordPressPostProvider>();
            Services.AddScoped<IPost, PostService>();







            //ViewModel
        


            #endregion
            #region User

            Services.AddScoped<IPermissionListRepository, PermissionListRepository>();
            Services.AddScoped<IPermisionList, PermissionListService>();
            Services.AddScoped<IRoleRepository, RoleRepository>();
            Services.AddScoped<IRole, RoleService>();
            Services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            Services.AddScoped<IRolePermission, RolePermissionService>();
            Services.AddScoped<IViewRender, RenderViewToStringServices>();
     
         
        

      


            Services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();
            Services.AddScoped<IGetSiteSettingsUseCase, GetSiteSettingsUseCase>();
            Services.AddScoped<IUpdateSiteSettingsUseCase, UpdateSiteSettingsUseCase>();
            Services.AddScoped<IGetDietDetailPageQuery, GetDietDetailPageQuery>();
            Services.AddScoped<IGetContactPageQuery, GetContactPageQuery>();
            Services.AddScoped<ICalculateBmiUseCase, CalculateBmiUseCase>();
            Services.AddScoped<IHomeCommentUseCase, HomeCommentUseCase>();
            Services.AddMemoryCache();
            Services.AddHostedService<SiteSettingsWarmupService>();


            #endregion
            #region Shop


            Services.AddScoped<ICategoryRepository, CategoryRepository>();
            Services.AddScoped<ICategory, CategoryService>();
            Services.AddScoped<IGetPublicShopPageQuery, GetPublicShopPageQuery>();
            Services.AddScoped<IProductRepository, ProductRepository>();
            Services.AddScoped<IProduct, ProductService>();
            Services.AddScoped<IDeleteProductUseCase, DeleteProductUseCase>();
            Services.AddScoped<ICartRepository, CartRepository>();
            Services.AddScoped<ICart, CartService>();
            Services.AddScoped<ICartItemRepository, CartItemRepository>();
            Services.AddScoped<ICartItem, CartItemService>();
            Services.AddScoped<ICartUseCase, CartUseCase>();
            Services.AddScoped<IAddressRepository, AddressRepository>();
            Services.AddScoped<IAddress, AddressService>();
            Services.AddScoped<IGetUserAddressesPageQuery, GetUserAddressesPageQuery>();
            Services.AddScoped<IProvinceRepository, ProvinceRepository>();
            Services.AddScoped<IProvince, ProvinceService>();
            Services.AddScoped<IOrderRepository, OrderRepository>();
            Services.AddScoped<IOrder, OrderService>();
            Services.AddScoped<ICreateShopOrderUseCase, CreateShopOrderUseCase>();
            Services.AddScoped<IStartShopPaymentUseCase, StartShopPaymentUseCase>();
            Services.AddScoped<ICompleteShopPaymentUseCase, CompleteShopPaymentUseCase>();
            Services.AddScoped<IShipOrderUseCase, ShipOrderUseCase>();
            Services.AddScoped<IGetFinalInvoiceQuery, GetFinalInvoiceQuery>();
            Services.AddScoped<ICreateAloPeykOrderUseCase, CreateAloPeykOrderUseCase>();
            Services.AddScoped<IOrderItemRepository, OrderItemRepository>();
            Services.AddScoped<IOrderItem, OrderItemService>();
            Services.AddScoped<IDiscountRepository, DiscountRepository>();
            Services.AddScoped<IDiscount, DiscountService>();
            #endregion
            #region Sms
            // Keep SMS failures inside the SMS boundary so they cannot fail order/payment actions.
            Services.AddScoped<KavehNegarSmsServices>();
            Services.AddScoped<ISms>(provider => new ResilientSmsService(
                provider.GetRequiredService<KavehNegarSmsServices>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ResilientSmsService>>()));
            Services.AddScoped<IUserOtpRepository, UserOtpRepository>();
            Services.AddScoped<IUserOtp, UserOtpService>();



            #endregion

            #region Main



            Services.AddScoped<ISliderRepository, SliderRepository>();
            Services.AddScoped<ISliderService, SliderService>();
            Services.AddScoped<IPopUpRepository, PopUpRepository>();
            Services.AddScoped<IPopUpService, PopUpService>();
            Services.AddScoped<IComment, CommentServices>();
            Services.AddScoped<ISeoSettingRepository, SeoSettingRepository>();
            Services.AddScoped<ISeoSetting, SeoSettingService>();


            #endregion


            #region Payment
            Services.AddScoped<IPayment, PaymentServices>();

            #endregion


            #region Delivery

            Services.AddScoped<IDelivery, AloPeylServices>();
            Services.AddScoped<IGetDeliveryPriceUseCase, GetDeliveryPriceUseCase>();



            #endregion
        }
    }
}
