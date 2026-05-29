using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace TudfConverter.WpfUI
{
    public static class TudfFieldFormatter
    {
        public static string FormatVariableField(string tag, string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var len = value.Length.ToString("D2");
            return $"{tag}{len}{value}";
        }

        public static string FormatNumericVariableField(string tag, long? value)
        {
            if (!value.HasValue) return string.Empty;
            return FormatVariableField(tag, value.Value.ToString());
        }

        public static string FormatSignedAmountField(string tag, long amount, bool isNegative)
        {
            var amountStr = amount.ToString();
            if (isNegative) amountStr += "-";
            return FormatVariableField(tag, amountStr);
        }

        public static string FormatFixedAlpha(string? value, int length)
        {
            var v = value ?? string.Empty;
            if (v.Length > length) v = v.Substring(0, length);
            return v.PadRight(length);
        }

        public static string FormatFixedNumeric(string? value, int length)
        {
            var v = value ?? string.Empty;
            if (v.Length > length) v = v.Substring(v.Length - length);
            return v.PadLeft(length, '0');
        }

        public static string FormatDate(DateTime? date)
        {
            if (!date.HasValue) return string.Empty;
            return date.Value.ToString("ddMMyyyy");
        }

        public static string FormatVariableDateField(string tag, DateTime? date)
        {
            if (!date.HasValue) return string.Empty;
            return FormatVariableField(tag, FormatDate(date));
        }
    }

    public class TudfSegmentBuilder
    {
        private static readonly int[] CreditCardAccountTypes = { 10, 16, 31, 35 };

        public string BuildHeader(HeaderSegmentModel header)
        {
            var sb = new StringBuilder(146);
            sb.Append("TUDF");
            sb.Append("12");
            sb.Append(TudfFieldFormatter.FormatFixedAlpha(header.MemberUserId, 30));
            sb.Append(TudfFieldFormatter.FormatFixedAlpha(header.ShortName, 16));
            sb.Append(TudfFieldFormatter.FormatFixedAlpha(header.ReportingCycle, 2));
            sb.Append(header.DateReportedAndCertified.ToString("ddMMyyyy"));
            sb.Append(new string(' ', 30));
            sb.Append('A');
            sb.Append("00000");
            sb.Append(TudfFieldFormatter.FormatFixedAlpha(header.MemberData, 48));

            var result = sb.ToString();
            if (result.Length != 146)
                throw new InvalidOperationException($"HD segment length {result.Length} does not equal 146 bytes.");
            return result;
        }

        public string BuildName(NameSegmentModel name)
        {
            var sb = new StringBuilder();
            sb.Append("PN");
            sb.Append("03");
            sb.Append("N01");

            var words = (name.FullName ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var packedTags = new List<string>();
            int wordIndex = 0;
            
            while (wordIndex < words.Length && packedTags.Count < 5)
            {
                var word = words[wordIndex].Length > 25 ? words[wordIndex].Substring(0, 25) : words[wordIndex];
                var current = word;
                wordIndex++;

                while (wordIndex < words.Length)
                {
                    var nextWord = words[wordIndex];
                    if (current.Length + 1 + nextWord.Length <= 25)
                    {
                        current += " " + nextWord;
                        wordIndex++;
                    }
                    else break;
                }
                packedTags.Add(current);
            }

            for (int i = 0; i < packedTags.Count; i++)
            {
                var tag = (i + 1).ToString("D2");
                sb.Append(TudfFieldFormatter.FormatVariableField(tag, packedTags[i]));
            }

            if (name.DateOfBirth.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("07", name.DateOfBirth));
            if (name.Gender.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("08", name.Gender.Value.ToString()));

            return sb.ToString();
        }

        public string BuildIdentification(IdentificationModel id)
        {
            var sb = new StringBuilder();
            var segTag = "I" + id.SegmentIndex.ToString("D2");
            sb.Append("ID");
            sb.Append("03");
            sb.Append(segTag);

            sb.Append(TudfFieldFormatter.FormatVariableField("01", id.IdType.ToString("D2")));
            sb.Append(TudfFieldFormatter.FormatVariableField("02", id.IdNumber));

            if (id.IssueDate.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("03", id.IssueDate));
            if (id.ExpirationDate.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("04", id.ExpirationDate));

            return sb.ToString();
        }

        public string BuildTelephone(TelephoneModel phone)
        {
            var sb = new StringBuilder();
            var segTag = "T" + phone.SegmentIndex.ToString("D2");
            sb.Append("PT");
            sb.Append("03");
            sb.Append(segTag);

            sb.Append(TudfFieldFormatter.FormatVariableField("01", phone.TelephoneNumber));
            if (!string.IsNullOrEmpty(phone.TelephoneExtension)) sb.Append(TudfFieldFormatter.FormatVariableField("02", phone.TelephoneExtension));
            sb.Append(TudfFieldFormatter.FormatVariableField("03", phone.TelephoneType));

            return sb.ToString();
        }

        public string BuildEmail(EmailModel email)
        {
            var sb = new StringBuilder();
            var segTag = "C" + email.SegmentIndex.ToString("D2");
            sb.Append("EC");
            sb.Append("03");
            sb.Append(segTag);
            sb.Append(TudfFieldFormatter.FormatVariableField("01", email.EmailId));
            return sb.ToString();
        }

        public string BuildAddress(AddressModel address)
        {
            var sb = new StringBuilder();
            var segTag = "A" + address.SegmentIndex.ToString("D2");
            sb.Append("PA");
            sb.Append("03");
            sb.Append(segTag);

            sb.Append(TudfFieldFormatter.FormatVariableField("01", address.AddressLine1));
            if (!string.IsNullOrEmpty(address.AddressLine2)) sb.Append(TudfFieldFormatter.FormatVariableField("02", address.AddressLine2));
            if (!string.IsNullOrEmpty(address.AddressLine3)) sb.Append(TudfFieldFormatter.FormatVariableField("03", address.AddressLine3));
            if (!string.IsNullOrEmpty(address.AddressLine4)) sb.Append(TudfFieldFormatter.FormatVariableField("04", address.AddressLine4));
            if (!string.IsNullOrEmpty(address.AddressLine5)) sb.Append(TudfFieldFormatter.FormatVariableField("05", address.AddressLine5));
            if (!string.IsNullOrEmpty(address.StateCode)) sb.Append(TudfFieldFormatter.FormatVariableField("06", TudfFieldFormatter.FormatFixedNumeric(address.StateCode, 2)));

            if (!string.IsNullOrEmpty(address.PinCode))
            {
                var digitsOnly = new string(address.PinCode.Where(char.IsDigit).ToArray());
                if (digitsOnly.Length > 0)
                {
                    var pinFormatted = TudfFieldFormatter.FormatFixedNumeric(digitsOnly, 6);
                    sb.Append(TudfFieldFormatter.FormatVariableField("07", pinFormatted));
                }
            }

            var addrCat = address.AddressCategory.HasValue ? address.AddressCategory.Value.ToString("D2") : "04";
            sb.Append(TudfFieldFormatter.FormatVariableField("08", addrCat));

            if (address.ResidenceCode.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("09", address.ResidenceCode.Value.ToString("D2")));

            return sb.ToString();
        }

        public string BuildAccount(AccountSegmentModel account)
        {
            var sb = new StringBuilder();
            sb.Append("TL");
            sb.Append("04");
            sb.Append("T001");

            sb.Append(TudfFieldFormatter.FormatVariableField("01", account.CurrentMemberCode));
            if (!string.IsNullOrEmpty(account.MemberShortName)) sb.Append(TudfFieldFormatter.FormatVariableField("02", account.MemberShortName));
            sb.Append(TudfFieldFormatter.FormatVariableField("03", account.AccountNumber));
            sb.Append(TudfFieldFormatter.FormatVariableField("04", account.AccountType.ToString("D2")));
            sb.Append(TudfFieldFormatter.FormatVariableField("05", account.OwnershipIndicator.ToString("D2")));

            sb.Append(TudfFieldFormatter.FormatVariableDateField("06", account.DateOpenedDisbursed));
            if (account.DateOfLastPayment.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("07", account.DateOfLastPayment));
            if (account.DateClosed.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("08", account.DateClosed));

            sb.Append(TudfFieldFormatter.FormatVariableDateField("09", account.DateReportedAndCertified));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("10", account.HighCreditSanctionedAmount));

            bool isCC = CreditCardAccountTypes.Contains(account.AccountType);
            if (isCC && account.CurrentBalance == 0)
            {
                sb.Append(TudfFieldFormatter.FormatVariableField("11", "0"));
            }
            else
            {
                sb.Append(TudfFieldFormatter.FormatSignedAmountField("11", account.CurrentBalance, account.IsCurrentBalanceNegative));
            }

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("12", account.AmountOverdue));

            if (account.NumberOfDaysPastDue.HasValue)
            {
                var ndpd = account.NumberOfDaysPastDue.Value;
                if (ndpd > 999) ndpd = 999;
                sb.Append(TudfFieldFormatter.FormatVariableField("13", ndpd.ToString("D3")));
            }
            else if (account.AmountOverdue > 0 && isCC)
            {
                sb.Append(TudfFieldFormatter.FormatVariableField("13", "000"));
            }

            if (account.OldReportingMemberCode != null) sb.Append(TudfFieldFormatter.FormatVariableField("14", account.OldReportingMemberCode));
            if (account.OldMemberShortName != null) sb.Append(TudfFieldFormatter.FormatVariableField("15", account.OldMemberShortName));
            if (account.OldAccountNumber != null) sb.Append(TudfFieldFormatter.FormatVariableField("16", account.OldAccountNumber));
            if (account.OldAccountType.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("17", account.OldAccountType.Value.ToString("D2")));
            if (account.OldOwnershipIndicator.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("18", account.OldOwnershipIndicator.Value.ToString("D2")));

            if (account.SuitFiledWilfulDefault.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("19", account.SuitFiledWilfulDefault.Value.ToString("D2")));
            if (account.AssetClassification.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("20", account.AssetClassification.Value.ToString("D2")));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("21", account.ValueOfCollateral));
            if (account.TypeOfCollateral.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("22", account.TypeOfCollateral.Value.ToString("D2")));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("23", account.CreditLimit));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("24", account.CashLimit));
            if (account.RateOfInterest != null) sb.Append(TudfFieldFormatter.FormatVariableField("25", account.RateOfInterest));
            if (account.RepaymentTenure.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("26", account.RepaymentTenure.Value.ToString("D3")));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("27", account.EmiAmount));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("28", account.WrittenOffAmountTotal));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("29", account.WrittenOffAmountPrincipal));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("30", account.SettlementAmount));

            if (account.PaymentFrequency.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("31", account.PaymentFrequency.Value.ToString("D2")));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("32", account.ActualPaymentAmount));

            if (account.OccupationCode.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("33", account.OccupationCode.Value.ToString("D2")));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("34", account.Income));

            if (account.NetGrossIncomeIndicator != null) sb.Append(TudfFieldFormatter.FormatVariableField("35", account.NetGrossIncomeIndicator));
            if (account.MonthlyAnnualIncomeIndicator != null) sb.Append(TudfFieldFormatter.FormatVariableField("36", account.MonthlyAnnualIncomeIndicator));
            if (account.CreditFacilityStatus.HasValue) sb.Append(TudfFieldFormatter.FormatVariableField("37", account.CreditFacilityStatus.Value.ToString("D2")));

            return sb.ToString();
        }

        public string BuildAccountHistory(AccountHistoryModel history)
        {
            var sb = new StringBuilder();
            var segTag = "H" + history.SegmentIndex.ToString("D2");
            sb.Append("AH");
            sb.Append("03");
            sb.Append(segTag);

            sb.Append(TudfFieldFormatter.FormatVariableField("01", TudfFieldFormatter.FormatFixedAlpha(history.AssetClassificationNdpd, 3)));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("02", history.AmountOverdue));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("03", history.HighCreditSanctionedAmount));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("04", history.CreditLimit));
            sb.Append(TudfFieldFormatter.FormatNumericVariableField("05", history.CashLimit));
            sb.Append(TudfFieldFormatter.FormatSignedAmountField("06", history.CurrentBalance, history.IsCurrentBalanceNegative));

            if (history.DateOfLastPayment.HasValue) sb.Append(TudfFieldFormatter.FormatVariableDateField("07", history.DateOfLastPayment));

            sb.Append(TudfFieldFormatter.FormatNumericVariableField("08", history.ActualPaymentAmount));

            return sb.ToString();
        }

        public string BuildEndSegment()
        {
            return "ES02**";
        }
    }

    public class TudfGeneratorService
    {
        public string Generate(List<CustomerRecord> records, HeaderSegmentModel header)
        {
            var sb = new StringBuilder();
            var builder = new TudfSegmentBuilder();

            sb.Append(builder.BuildHeader(header));
            
            foreach (var record in records)
            {
                sb.Append(builder.BuildName(record.Name));
                foreach (var id in record.Identifications) sb.Append(builder.BuildIdentification(id));
                foreach (var phone in record.Telephones) sb.Append(builder.BuildTelephone(phone));
                foreach (var email in record.Emails) sb.Append(builder.BuildEmail(email));
                foreach (var address in record.Addresses) sb.Append(builder.BuildAddress(address));
                sb.Append(builder.BuildAccount(record.Account));
                foreach (var history in record.AccountHistory) sb.Append(builder.BuildAccountHistory(history));
                sb.Append(builder.BuildEndSegment());
            }

            return sb.ToString();
        }
    }
}
