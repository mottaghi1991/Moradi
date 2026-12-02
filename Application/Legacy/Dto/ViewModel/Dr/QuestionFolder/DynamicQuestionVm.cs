using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Dto.ViewModel.Dr.QuestionFolder
{
    public class DynamicQuestionVm : IValidatableObject
    {

        public int QuestionId { get; set; }
        [ValidateNever]
        public string? QuestionText { get; set; }
        public FieldType FieldType { get; set; }
        public QuestionConcept? Concept { get; set; }
        public string? Answer { get; set; }
        public decimal Order { get; set; }
        public bool IsRequired { get; set; }
        public int DietId { get; set; }
        [ValidateNever]
        public List<SelectListItem> Options { get; set; } = new();

        public List<IFormFile>? Attachments { get; set; }

        // The current Question schema stores display type only. These IDs are
        // the existing date/numeric questions listed in the supplied data.
        public string ValidationKind => QuestionId switch
        {
            5 or 39 or 63 or 87 => "jalali-date",
            6 or 7 or 40 or 41 or 64 or 65 or 88 or 89 or 106 or 111 or 112 or
                126 or 127 or 128 or 129 or 130 or 131 => "decimal",
            10 or 44 or 68 or 92 or 107 or 124 => "integer",
            _ => string.Empty
        };

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (IsRequired && string.IsNullOrWhiteSpace(Answer))
            {
                yield return new ValidationResult(
                    "پر کردن این گزینه اجباری می‌باشد",
                    new[] { nameof(Answer) }
                );
                yield break;
            }

            if (string.IsNullOrWhiteSpace(Answer))
                yield break;

            var value = NormalizeDigits(Answer).Trim();
            var error = ValidationKind switch
            {
                "jalali-date" when !IsValidJalaliDate(value) => "تاریخ تولد را به شکل سال/ماه/روز وارد کنید؛ مثال: ۱۳۶۲/۳/۱۵.",
                "decimal" when !IsNonNegativeNumber(value) => "لطفاً فقط عدد معتبر وارد کنید.",
                "integer" when !Regex.IsMatch(value, @"^\d+$") => "لطفاً عدد صحیح وارد کنید.",
                _ => null
            };

            if (error != null)
                yield return new ValidationResult(error, new[] { nameof(Answer) });
        }

        private static string NormalizeDigits(string value)
        {
            return value
                .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3').Replace('۴', '4')
                .Replace('۵', '5').Replace('۶', '6').Replace('۷', '7').Replace('۸', '8').Replace('۹', '9')
                .Replace('٠', '0').Replace('١', '1').Replace('٢', '2').Replace('٣', '3').Replace('٤', '4')
                .Replace('٥', '5').Replace('٦', '6').Replace('٧', '7').Replace('٨', '8').Replace('٩', '9');
        }

        private static bool IsNonNegativeNumber(string value)
        {
            value = value.Replace('٫', '.').Replace(',', '.');
            return decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                && number >= 0;
        }

        private static bool IsValidJalaliDate(string value)
        {
            var match = Regex.Match(value, @"^(?<year>\d{4})/(?<month>\d{1,2})/(?<day>\d{1,2})$");
            if (!match.Success || !int.TryParse(match.Groups["year"].Value, out var year)
                || !int.TryParse(match.Groups["month"].Value, out var month)
                || !int.TryParse(match.Groups["day"].Value, out var day))
                return false;

            try
            {
                var date = new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
                return date.Date <= DateTime.Today;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
    }
}
