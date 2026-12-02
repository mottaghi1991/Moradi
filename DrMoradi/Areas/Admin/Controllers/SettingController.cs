using AutoMapper;
using Application.Legacy.Dto.ViewModel.Admin;
using Application.Legacy.Dto.ViewModel.Admin.SettingDto;
using Application.Legacy.Extensions;
using Application.Files;
using Application.Admin;
using Application.Admin;
using Application.Seo;
using Application.Legacy.Static;
using Application.MainPage;
using Domain.Main;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using WebStore.Base;

namespace Mandella.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SettingController : BaseController
    {
        private readonly ISiteSettingsService _siteSettings;
        private readonly IMapper _mapper;
        private readonly IOptions<Setting> _Headersetting;
        private readonly ISeoSettingService _seoSetting;
        private readonly IFileStorage _fileStorage;
        public SettingController(ISiteSettingsService siteSettings, IMapper mapper, IOptions<Setting> headersetting, ISeoSettingService seoSetting, IFileStorage fileStorage)
        {
            _siteSettings = siteSettings;
            _mapper = mapper;
            _Headersetting = headersetting;
            _seoSetting = seoSetting;
            _fileStorage = fileStorage;
        }
        public async Task<IActionResult> Index()
        {
            var obj = await _siteSettings.GetAsync();

            return View(_mapper.Map<SettingVm>(obj));



        }
        [HttpPost]
        public async Task<IActionResult> Edit(SettingVm setting)
        {
            if (!ModelState.IsValid)
            {
                return View(setting);
            }
            var old = await _siteSettings.GetAsync();
            if(setting.LogoFile!=null)
            {
                var Logoname = _fileStorage.GetFileName(setting.LogoFile);
                var path = _fileStorage.UploadFile(setting.LogoFile, Logoname, PathTools.Logo);
                old.Logo = path.FilePath;
            }
            if (setting.MainBannerFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.MainBannerFile);
                var path = _fileStorage.UploadFile(setting.LogoFile, Bannername, "Banner");
                old.MainBanner = path.FilePath;
            }
            if (setting.IconFirstFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconFirstFile);
                var path = _fileStorage.UploadFile(setting.IconFirstFile, Bannername, "Icon");
                old.IconFirst = path.FilePath;
            }
            if (setting.IconSecondFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconSecondFile);
                var path = _fileStorage.UploadFile(setting.IconSecondFile, Bannername, "Icon");
                old.IconSecond = path.FilePath;
            }
            if (setting.IconThirdFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconThirdFile);
                var path = _fileStorage.UploadFile(setting.IconThirdFile, Bannername, "Icon");
                old.IconThird = path.FilePath;
            }
            old.IconFirstLink = setting.IconFirstLink;
            old.IconSecondLink = setting.IconSecondLink;
            old.IconThirdLink = setting.IconThirdLink;
            old.Number1 = setting.Number1;
            old.Number2 = setting.Number2;
            old.Mobile = setting.Mobile;
            old.Email = setting.Email ?? string.Empty;
            old.MainBannerAddress = setting.MainBannerAddress;
            old.MapAddress = setting.MapAddress;
            old.SiteName = setting.SiteName;
            old.Address = setting.Address;
            old.WorkTime = setting.WorkTime;
            old.FooterDescript = setting.FooterDescript;
            old.ShowBlog = setting.ShowBlog;
            // Only providers with a registered and configured adapter can be activated.
            old.ActivePaymentGateway = setting.ActivePaymentGateway == "Zarinpal"
                ? "Zarinpal"
                : old.ActivePaymentGateway;
           var result = await _siteSettings.UpdateAsync(old);
            if (result)
                TempData[Success] = SuccessMessage;
            else
                TempData[Error] = ErrorMessage;
            return RedirectToAction("Index");
        }
      
       
        //[HttpGet]
        //public async Task<IActionResult> SeoSetting()
        //{
        //    var obj = await _seoSetting.GetPublicData();
        //    return View(_mapper.Map<SeoSettingAddVm>(obj));
        //}
        //[HttpPost]
        //public async Task<IActionResult> SeoSetting(SeoSettingAddVm seoSetting)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return View(seoSetting);
        //    }
        //    var obj = await _seoSetting.GetPublicData();

        //    if (seoSetting.OgImageFile != null)
        //    {
        //        string FIleName, FilePAth = null;
        //        FIleName = FileTools.GetFileName(seoSetting.OgImageFile);
        //        FilePAth = FileTools.UploadFile(seoSetting.OgImageFile, FIleName, "OgImage");
        //        FileTools.DeleteFile(obj.OgImage);
        //        obj.OgImage = seoSetting.CanonicalUrl + FilePAth;
        //    }
        //    obj.MetaTitle = seoSetting.MetaTitle;
        //    obj.MetaDescription = seoSetting.MetaDescription;
        //    obj.MetaKeywords = seoSetting.MetaKeywords;
        //    obj.CanonicalUrl = seoSetting.CanonicalUrl;
        //    obj.OgTitle = seoSetting.OgTitle;
        //    obj.OgDescription = seoSetting.OgDescription;
        //    var json = JsonLdBuilder.JsonLdSchemaBuilder.GenerateHomePageSchema(SiteURL, "سایت شخصی علی متقی", obj.MetaDescription);
        //    obj.JsonLdSchema = json;
        //    var result = await _seoSetting.update(obj);
        //    if (result)
        //    {
        //        TempData[Success] = SuccessMessage;
        //        return RedirectToAction("SeoSetting");
        //    }
        //    else
        //    {
        //        TempData[Error] = ErrorMessage;
        //        return View(seoSetting);
        //    }

        //}
    }
}

