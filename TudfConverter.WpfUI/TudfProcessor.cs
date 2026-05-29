using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TudfConverter.WpfUI
{
    public class TudfProcessor
    {
        public FileProcessingResult ProcessFile(string inputPath, string outputDir, IProgress<int> progress, IProgress<string> status)
        {
            var result = new FileProcessingResult();
            
            try
            {
                status.Report("Reading Excel file...");
                progress.Report(10);
                
                var reader = new ExcelReaderService();
                var excelResult = reader.ReadExcelFile(inputPath);

                if (excelResult.Errors.Any())
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = string.Join("\n", excelResult.Errors);
                    return result;
                }

                if (!excelResult.Rows.Any())
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "No data found in Excel.";
                    return result;
                }

                status.Report("Validating data...");
                progress.Report(40);

                var mapper = new ExcelToCustomerRecordMapper();
                var validRecords = new List<CustomerRecord>();

                foreach (var row in excelResult.Rows)
                {
                    var record = mapper.Map(row);
            
                    bool isValid = ValidateRecord(record);
                    
                    if (isValid)
                    {
                        validRecords.Add(record);
                    }
                    else
                    {
                        result.RejectedRows++;
                    }
                }

                if (!validRecords.Any())
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "Validation failed. All records were rejected.";
                    return result;
                }

                status.Report("Generating TUDF...");
                progress.Report(70);

                var firstRecord = validRecords.First();
                var headerModel = new HeaderSegmentModel
                {
                    MemberUserId = !string.IsNullOrWhiteSpace(firstRecord.Account?.CurrentMemberCode) ? firstRecord.Account.CurrentMemberCode + "_DATASUBMISSION" : "UNKNOWN",
                    ShortName = !string.IsNullOrWhiteSpace(firstRecord.Account?.MemberShortName) ? firstRecord.Account.MemberShortName : "RAYAT",
                    ReportingCycle = "CU",
                    DateReportedAndCertified = firstRecord.Account?.DateReportedAndCertified ?? DateTime.Now,
                    MemberData = ""
                };

                var generator = new TudfGeneratorService();
                var tudfContent = generator.Generate(validRecords, headerModel);

                status.Report("Saving file...");
                progress.Report(90);

                var exporter = new FileExportService();
                string outputFileName = $"TUDF_{DateTime.Now:yyyyMMdd_HHmmss}.tudf";
                string outputPath = exporter.ExportTudfAsync(outputDir, tudfContent, outputFileName).GetAwaiter().GetResult();

                result.IsSuccess = true;
                result.GeneratedFilePath = outputPath;
                result.AcceptedRows = validRecords.Count;
                result.TotalRows = excelResult.Rows.Count;
                
                status.Report($"Successfully generated {validRecords.Count} records. ({result.RejectedRows} rejected)");
                progress.Report(100);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        private bool ValidateRecord(CustomerRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.Name?.FullName)) return false;
            if (string.IsNullOrWhiteSpace(record.Account?.AccountNumber)) return false;
            if (string.IsNullOrWhiteSpace(record.Account?.CurrentMemberCode)) return false;
            if (record.Account.DateOpenedDisbursed == default(DateTime)) return false;
            if (record.Addresses == null || !record.Addresses.Any()) return false;
       
            var addr = record.Addresses.First();
            if (string.IsNullOrWhiteSpace(addr.AddressLine1)) return false;

            return true;
        }
    }
}
