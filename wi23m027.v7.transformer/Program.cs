using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Storage.Json;
using Newtonsoft.Json;
using RestSharp;
using System.Diagnostics.Metrics;
using System.Net.Http.Json;
using wi23m027.v7.shared.Models;
using wi23m027.v7.transformer.dal.Models;
using wi23m027.v7.transformer.dal.Transformer;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace wi23m027.v7.transformer
{

    public static class DateRangeSplitter
    {
        public static List<(DateTime Start, DateTime End)> SplitIntoDailyRanges(DateTime startDate, DateTime endDate)
        {
            if (startDate > endDate)
                throw new ArgumentException("Startdatum darf nicht nach dem Enddatum liegen.");

            var result = new List<(DateTime Start, DateTime End)>();
            DateTime current = startDate.Date;

            while (current <= endDate.Date)
            {
                DateTime next = current.AddDays(1).AddTicks(-1); // 23:59:59.9999999
                if (next > endDate)
                    next = endDate;

                result.Add((current, next));
                current = current.AddDays(1);
            }

            return result;
        }
    }
    internal class Program
    {
        static void FetchAuditInfo(RestClient client, DateTime dateFrom, DateTime dateTo, List<(string UserId, TransformerInputItem EnterpriseItem)> userTasks, List<string> enterpriseEntities, List<string> customEntities)
        {

            Parallel.ForEachAsync(userTasks, new ParallelOptions { MaxDegreeOfParallelism = 10 }, async (userTask, ct) =>
            {
                var (user, enterpriseItem) = userTask;

                try
                {
                    using var scopedDb = new WIDBContext(); // neuer DB-Kontext je Thread
                    var dbUser = scopedDb.DimUserSets.FirstOrDefault(f => f.UserId == user);
                    if (dbUser == null)
                    {
                        dbUser = new DimUserSet()
                        {
                            LicenseClass = enterpriseItem.LicenseClass.Label,
                            UserId = user,
                        };
                        scopedDb.DimUserSets.Add(dbUser);
                        scopedDb.SaveChanges();
                    }

                    foreach (var dateRange in DateRangeSplitter.SplitIntoDailyRanges(dateFrom, dateTo))
                    {
                        Console.WriteLine($"processing user {user} for daterange: {dateRange.Start} - {dateRange.End}");

                        var date = scopedDb.DimDateSets.FirstOrDefault(f => f.Timestamp.Date == dateRange.Start.Date);
                        if (date == null)
                        {
                            date = new DimDateSet()
                            {
                                Timestamp = dateRange.Start.Date,
                                Day = dateRange.Start.Day,
                                Month = dateRange.Start.Month,
                                Year = dateRange.Start.Year,
                            };
                            scopedDb.DimDateSets.Add(date);
                            scopedDb.SaveChanges();
                        }

                        async Task AddUsageActivity(bool enterpriseRequired)
                        {
                            var tableAction = scopedDb.DimUserActionSet.FirstOrDefault(f => f.EnterpriseLicenseRequired == enterpriseRequired)
                ?? new DimUserActionSet { EnterpriseLicenseRequired = enterpriseRequired };

                            if (tableAction.Id == 0)
                            {
                                scopedDb.DimUserActionSet.Add(tableAction);
                                scopedDb.SaveChanges();
                            }
                            var factItem = new FactUsageSet()
                            {
                                DimDate = date,
                                DimTable = tableAction,
                                DimUser = dbUser,
                            };
                            await scopedDb.FactUsageSets.AddAsync(factItem);
                            await scopedDb.SaveChangesAsync();
                        }

                        async Task<bool> ProcessRequest(QueryOperator? op, List<string> entityTypes = null)
                        {
                            var request = new RestRequest();
                            request.Method = Method.Post;
                            var filter = new AuditLogRequest()
                            {
                                From = dateRange.Start,
                                To = dateRange.End,
                                EntityTypes = entityTypes,
                                EntityQueryOperator = op == null || op.HasValue == false ? QueryOperator.IS : op.Value,
                                Count = 1,
                                UserIds = new List<string>() { user },
                                FromCache = false,
                            };
                            request.AddJsonBody(JsonConvert.SerializeObject(filter));

                            try
                            {
                                var response = await client.ExecuteAsync(request);
                                if (response.IsSuccessStatusCode)
                                {
                                    var content = JsonConvert.DeserializeObject<List<ArchiveAuditEntry>>(response.Content);
                                    if (content.Count > 0)
                                    {
                                        Console.WriteLine($"{content.Count} entries found for user {user}");
                                        return true;
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error during request: {ex.Message}");
                            }
                            return false;
                        }


                        var anyKindOfUsage = await ProcessRequest(null);
                        if (!anyKindOfUsage)
                        {
                            Console.WriteLine($"NO ACTIVITY DETECTED for user {user}");
                            continue;
                        }
                        else
                        {
                            bool successEnterprise = await ProcessRequest(null, enterpriseEntities);
                            if (successEnterprise)
                            {
                                Console.WriteLine("ENTERPRISE ACTIVITY DETECTED");
                                await AddUsageActivity(true);
                                continue;
                            }
                            else
                            {
                                bool successNonEnterprise = await ProcessRequest(QueryOperator.NOT, customEntities);
                                if (successNonEnterprise)
                                {
                                    Console.WriteLine("ENTERPRISE ACTIVITY DETECTED");
                                    await AddUsageActivity(true);
                                    continue;
                                }
                            }
                            Console.WriteLine($"TEAM ACTIVITY DETECTED for user {user}");
                            await AddUsageActivity(false);
                            continue;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Unhandled exception for user {user}: {ex.Message}");
                }
            }).GetAwaiter().GetResult();
        }

        static void PersistConfiguration(TransformerInputModel inputModel)
        {
            using (var db = new WIDBContext())
            {

                db.Database.EnsureCreated();
                if (db.ConfigurationSet.Any())
                {
                    db.ConfigurationSet.RemoveRange(db.ConfigurationSet);
                    db.SaveChanges();
                }
                db.ConfigurationSet.Add(new ConfigurationSet()
                {
                    Data = inputModel
                });
                db.SaveChanges();
            }
        }

        static void PersistLoginInformation(RestClient client, DateTime dateFrom, DateTime dateTo, List<(string UserId, TransformerInputItem EnterpriseItem)> userTasks)
        {
            using (var db = new WIDBContext())
            {
                db.FactLoginSet.RemoveRange(db.FactLoginSet);
                db.SaveChanges();
            }
            Parallel.ForEachAsync(userTasks, new ParallelOptions { MaxDegreeOfParallelism = 10 }, async (userTask, ct) =>
            {
                var (user, enterpriseItem) = userTask;

                try
                {
                    using var scopedDb = new WIDBContext(); // neuer DB-Kontext je Thread
                    var dbUser = scopedDb.DimUserSets.FirstOrDefault(f => f.UserId == user);
                    if (dbUser == null)
                    {
                        dbUser = new DimUserSet()
                        {
                            LicenseClass = enterpriseItem.LicenseClass.Label,
                            UserId = user,
                        };
                        scopedDb.DimUserSets.Add(dbUser);
                        scopedDb.SaveChanges();
                    }

                    foreach (var dateRange in DateRangeSplitter.SplitIntoDailyRanges(dateFrom, dateTo))
                    {
                        Console.WriteLine($"processing user {user} for daterange: {dateRange.Start} - {dateRange.End}");

                        var date = scopedDb.DimDateSets.FirstOrDefault(f => f.Timestamp.Date == dateRange.Start.Date);
                        if (date == null)
                        {
                            date = new DimDateSet()
                            {
                                Timestamp = dateRange.Start.Date,
                                Day = dateRange.Start.Day,
                                Month = dateRange.Start.Month,
                                Year = dateRange.Start.Year,
                            };
                            scopedDb.DimDateSets.Add(date);
                            scopedDb.SaveChanges();
                        }

                        async Task<bool> ProcessRequest()
                        {
                            var request = new RestRequest();
                            request.Method = Method.Post;
                            var filter = new AuditLogRequest()
                            {
                                From = dateRange.Start,
                                To = dateRange.End,
                                Actions = new List<AuditAction>() { AuditAction.USER_ACCESS_VIA_WEB, AuditAction.USER_ACCESS_VIA_WEB_SERVICES, AuditAction.USER_ACCESS_AUDIT_STARTED, AuditAction.USER_ACCESS_AUDIT_STOPPED },
                                Count = 1,
                                UserIds = new List<string>() { user },
                                FromCache = false,
                            };
                            request.AddJsonBody(JsonConvert.SerializeObject(filter));

                            try
                            {
                                var response = await client.ExecuteAsync(request);
                                if (response.IsSuccessStatusCode)
                                {
                                    var content = JsonConvert.DeserializeObject<List<ArchiveAuditEntry>>(response.Content);
                                    if (content.Count > 0)
                                    {
                                        Console.WriteLine($"{content.Count} logins found for user");
                                        foreach (var item in content)
                                        {
                                            var factItem = new FactLoginSet()
                                            {
                                                DimDate = date,
                                                DimUser = dbUser,
                                            };
                                            scopedDb.FactLoginSet.Add(factItem);
                                        }
                                        scopedDb.SaveChanges();
                                        return true;
                                    }
                                    else
                                    {
                                        Console.WriteLine($"no logins found for user");

                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error during request: {ex.Message}");
                            }
                            return false;
                        }

                        await ProcessRequest();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Unhandled exception for user {user}: {ex.Message}");
                }
            }).GetAwaiter().GetResult();
        }
        static void Main(string[] args)
        {
            using (var db = new WIDBContext())
            {

                db.Database.EnsureCreated();
            }

            var inputModel = new TransformerInputModel().FromFiles("_amounts.csv", "_assignments.csv", "_costs.csv", "_features.csv", "_requirements.csv", "_custom_entities.csv");

            var dateFrom = new DateTime(2025, 01, 01);
            var dateTo = new DateTime(2025, 04, 30);
            var baseUrl = "http://localhost:5000/api/AuditLogs";

            var enterpriseItems = inputModel.Items.Where(g => g.AssignedUsers != null).ToList();

            var enterpriseEntities = inputModel.Items.Where(g => g.AccessToEntities != null && g.LicenseClass.Label.ToLower().Contains("enterprise")).ToList().SelectMany(g => g.AccessToEntities).ToList();

            var customEntites = inputModel.CustomEntities.ToList();
            RestClient client = new RestClient(baseUrl);

            var userTasks = new List<(string UserId, TransformerInputItem EnterpriseItem)>();
            foreach (var enterpriseItem in enterpriseItems)
            {
                foreach (var user in enterpriseItem.AssignedUsers)
                {
                    userTasks.Add((user, enterpriseItem));
                }
            }


            Console.WriteLine("PERSISTING CONFIG INFO BEGIN");
            PersistConfiguration(inputModel);
            Console.WriteLine("PERSISTING CONFIG INFO COMPLETED");
            Console.WriteLine("PERSISTING LOGIN INFO BEGIN");
            PersistLoginInformation(client, dateFrom, dateTo, userTasks);
            Console.WriteLine("PERSISTING LOGIN INFO COMPLETED");
            Console.WriteLine("PERSISTING AUDIT INFO BEGIN");
            FetchAuditInfo(client, dateFrom, dateTo, userTasks, enterpriseEntities, customEntites);
            Console.WriteLine("PERSISTING AUDIT INFO COMPLETED");

        }
    }
}
