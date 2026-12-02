using Application.Admin.Reports;
using Domain;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Reports;

public sealed partial class AdminReportsRepository
{
    public async Task<RecipientAnalytics> GetRecipientAnalyticsAsync(StageFilter filter, DateTime? from, DateTime? to)
    {
        var diets = await _context.Diets.AsNoTracking().OrderBy(diet => diet.Name)
            .Select(diet => new StageDietOption(diet.Id, diet.Name)).ToListAsync();
        var query = _context.UserDiet.AsNoTracking().Where(row => !row.IsDeleted);
        if (from.HasValue) query = query.Where(row => row.CreateAt >= from.Value);
        if (to.HasValue) query = query.Where(row => row.CreateAt < to.Value);
        if (filter.DietId.HasValue) query = query.Where(row => row.DietId == filter.DietId.Value);
        if (filter.Gender is 0 or 1)
            query = query.Where(row => (int)(row.Profile != null && row.Profile.Relationship != SelfRelationship
                ? row.Profile.Gender : row.User.gender) == filter.Gender.Value);

        var orders = await query.Select(row => new
        {
            row.Id, row.Status, row.CreateAt, row.DietId,
            Key = row.Profile != null && row.Profile.Relationship != SelfRelationship ? row.ProfileId!.Value : -row.UserId,
            Gender = row.Profile != null && row.Profile.Relationship != SelfRelationship ? row.Profile.Gender : row.User.gender
        }).ToListAsync();
        var recipients = orders.GroupBy(row => row.Key).ToList();
        var lookup = orders.ToDictionary(row => row.Id);
        var answers = await _context.userAnswers.AsNoTracking().Where(answer => !answer.IsDeleted && query.Any(order => order.Id == answer.UserDietId))
            .Select(answer => new { answer.Id, answer.UserDietId, answer.QuestionId, answer.question.Concept, answer.Answer }).ToListAsync();
        var values = answers.Select(answer => new { Row = lookup[answer.UserDietId], Concept = LegacyConcept(answer.QuestionId, answer.Concept), Value = Normalize(answer.Answer), answer.Id })
            .Where(answer => answer.Concept.HasValue && !string.IsNullOrWhiteSpace(answer.Value))
            .GroupBy(answer => (answer.Row.Key, answer.Concept))
            .ToDictionary(group => group.Key, group => group.OrderByDescending(answer => answer.Row.CreateAt).ThenByDescending(answer => answer.Row.Id).ThenByDescending(answer => answer.Id).Select(answer => answer.Value).ToList());
        var metrics = new List<StageMetric>();
        var distributions = new List<StageDistribution>();
        var paid = orders.Count(row => row.Status is UserDietstatus.Pay or UserDietstatus.send);
        var returning = recipients.Count(group => group.Count(row => row.Status == UserDietstatus.send) > 1);
        metrics.Add(new("نرخ پرداخت فرم‌ها", orders.Count == 0 ? "—" : $"{100d * paid / orders.Count:0.#}٪", orders.Count));
        metrics.Add(new("مراجعان با دریافت چند رژیم", returning.ToString("N0"), recipients.Count));
        IEnumerable<string> Latest(QuestionConcept concept) => values.Where(pair => pair.Key.Concept == concept).Select(pair => pair.Value[0]);
        Dictionary<int, double> Numbers(QuestionConcept concept, double min, double max) => values.Where(pair => pair.Key.Concept == concept)
            .Select(pair => (pair.Key.Key, Number: pair.Value.Select(ParseNumber).FirstOrDefault(number => number >= min && number <= max))).Where(pair => pair.Number.HasValue)
            .ToDictionary(pair => pair.Key, pair => pair.Number!.Value);
        void Average(string label, IEnumerable<double> data, string unit)
        {
            var list = data.ToList();
            metrics.Add(new(label, list.Count == 0 ? "—" : $"{list.Average():0.#} {unit}", list.Count));
        }
        void Distribution(string title, IEnumerable<string> data, int top = 10)
        {
            var list = data.ToList();
            var bars = list.GroupBy(value => value).Select(group => new StageBar(group.Key, group.Count())).OrderByDescending(bar => bar.Count).ThenBy(bar => bar.Label).ToList();
            var visible = bars.Take(top).ToList();
            if (bars.Count > top) visible.Add(new("سایر موارد", bars.Skip(top).Sum(bar => bar.Count)));
            distributions.Add(new(title, list.Count, visible));
        }
        var weight = Numbers(QuestionConcept.Weight, 2, 500);
        var height = Numbers(QuestionConcept.Height, 40, 250);
        var ages = values.Where(pair => pair.Key.Concept == QuestionConcept.BirthDate).Select(pair => pair.Value.Select(Age).FirstOrDefault(age => age.HasValue)).OfType<double>().ToList();
        var bmi = weight.Where(pair => height.ContainsKey(pair.Key)).Select(pair => pair.Value / Math.Pow(height[pair.Key] / 100, 2)).Where(value => value is >= 5 and <= 100).ToList();
        Average("میانگین سن", ages, "سال");
        Average("میانگین وزن", weight.Values, "کیلوگرم");
        Average("میانگین قد", height.Values, "سانتی‌متر");
        Average("میانگین BMI", bmi, "");
        Average("میانگین تعداد فرزندان", Numbers(QuestionConcept.ChildrenCount, 0, 30).Values, "فرزند");
        Average("میانگین کاهش وزن گزارش‌شده", Numbers(QuestionConcept.WeightLoss, 0, 100).Values, "کیلوگرم");
        Average("میانگین پایبندی گزارش‌شده", Numbers(QuestionConcept.DietAdherence, 0, 100).Values, "٪");
        Distribution("گروه‌های سنی", ages.Select(age => age < 18 ? "زیر ۱۸" : age < 30 ? "۱۸ تا ۲۹" : age < 45 ? "۳۰ تا ۴۴" : age < 60 ? "۴۵ تا ۵۹" : "۶۰ و بیشتر"));
        Distribution("توزیع عدد BMI", bmi.Select(value => value < 18.5 ? "کمتر از ۱۸٫۵" : value < 25 ? "۱۸٫۵ تا ۲۵" : value < 30 ? "۲۵ تا ۳۰" : "۳۰ و بیشتر"));
        Distribution("وضعیت تأهل", Latest(QuestionConcept.MaritalStatus).Select(value => value.Replace("أ", "ا") switch { "متاهل" => "متأهل", "مجرد" => "مجرد", _ => "سایر" }));
        Distribution("نوع جثه", Latest(QuestionConcept.BodyFrame).Select(value => value.Contains("درشت") ? "درشت" : value.Contains("متوسط") ? "متوسط" : value.Contains("ظریف") || value.Contains("ریز") ? "ظریف" : "سایر"));
        Distribution("فعالیت بدنی", Latest(QuestionConcept.PhysicalActivity).Select(value => value.Contains("شدید") ? "شدید" : value.Contains("متوسط") ? "متوسط" : value.Contains("کم") ? "کم" : "سایر"));
        Distribution("نحوه آشنایی", Latest(QuestionConcept.ReferralSource).Select(value => value.Contains("اینستا") ? "اینستاگرام" : value.Contains("گوگل") || value.Contains("جستجو") ? "جستجوی اینترنتی" : value.Contains("معرف") || value.Contains("دوست") || value.Contains("آشنا") ? "معرفی دیگران" : value.Contains("سایت") ? "وب‌سایت" : "سایر"));
        Distribution("سابقه بیماری (ثبت پاسخ)", Latest(QuestionConcept.DiseaseHistory).Select(Presence));
        Distribution("مصرف دارو (ثبت پاسخ)", Latest(QuestionConcept.Medications).Select(Presence));
        Distribution("سابقه رژیم (ثبت پاسخ)", Latest(QuestionConcept.DietHistory).Select(Presence));
        Distribution("تعداد فرم به تفکیک رژیم", orders.Select(row => diets.FirstOrDefault(diet => diet.Id == row.DietId)?.Name ?? "نامشخص"));
        Distribution("تعداد رژیم ارسال‌شده برای هر فرد", recipients.Select(group => group.Count(row => row.Status == UserDietstatus.send)).Select(count => count == 0 ? "بدون رژیم" : count == 1 ? "یک رژیم" : count <= 3 ? "۲ تا ۳ رژیم" : "۴ رژیم و بیشتر"));
        return new RecipientAnalytics
        {
            Filter = filter, Diets = diets, Metrics = metrics, Distributions = distributions,
            TotalForms = orders.Count, WaitingPayment = orders.Count(row => row.Status == UserDietstatus.FillForm), WaitingDelivery = orders.Count(row => row.Status == UserDietstatus.Pay), SentForms = orders.Count(row => row.Status == UserDietstatus.send),
            TotalRecipients = recipients.Count, SentRecipients = recipients.Count(group => group.Any(row => row.Status == UserDietstatus.send)),
            Men = recipients.Count(group => group.First().Gender == Gender.man), Women = recipients.Count(group => group.First().Gender == Gender.woman),
            Warning = (!string.IsNullOrWhiteSpace(filter.From) && !from.HasValue) || (!string.IsNullOrWhiteSpace(filter.To) && !to.HasValue) ? "تاریخ نامعتبر نادیده گرفته شد." : from >= to ? "بازه تاریخ نامعتبر است." : null
        };
    }

    private static QuestionConcept? LegacyConcept(int id, QuestionConcept? concept)
    {
        // Multi-person legacy answers cannot be reliably attributed to a single recipient.
        if (id is >= 35 and <= 104 or >= 126 and <= 131) return null;
        return concept ?? (id switch
        {
            4 => QuestionConcept.ReferralSource, 5 => QuestionConcept.BirthDate, 6 or 111 => QuestionConcept.Weight,
            7 => QuestionConcept.Height, 8 => QuestionConcept.BodyFrame, 9 => QuestionConcept.MaritalStatus,
            10 => QuestionConcept.ChildrenCount, 11 => QuestionConcept.PhysicalActivity, 12 => QuestionConcept.DiseaseHistory,
            13 => QuestionConcept.Medications, 14 => QuestionConcept.DietHistory, 112 => QuestionConcept.WeightLoss,
            113 => QuestionConcept.DietAdherence, _ => (QuestionConcept?)null
        });
    }

    private static string Normalize(string? value) => new((value ?? "").Trim().Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", "").Replace('٫', '.').Select(character => char.GetNumericValue(character) is >= 0 and <= 9 && char.IsDigit(character) ? (char)('0' + (int)char.GetNumericValue(character)) : character).ToArray());
    private static double? ParseNumber(string value) => double.TryParse(value.TrimEnd('%', '٪').Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;
    private static double? Age(string value)
    {
        var parts = value.Split('/', '-', '.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return null;
        try
        {
            var birth = year >= 1900 ? new DateTime(year, month, day) : new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
            var today = DateTime.Today;
            var age = today.Year - birth.Year - (birth.Date > today.AddYears(-(today.Year - birth.Year)) ? 1 : 0);
            return age is >= 0 and <= 120 ? age : null;
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }
    private static string Presence(string value) => value is "ندارم" or "ندارد" or "خیر" or "نه" or "هیچ" or "هیچکدام" or "-" or "0" ? "عدم گزارش" : "پاسخ ثبت‌شده";
}
